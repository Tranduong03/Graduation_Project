using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Services;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Payment;

namespace SportConnect.UnitTests.Wave2;

public class PaymentFactoryTests
{
    [Fact]
    public void PaymentGatewayFactory_ResolvesCaseInsensitively_AndThrowsBadRequestOnUnsupportedProvider()
    {
        var vnPayGateway = new Mock<IPaymentGateway>();
        vnPayGateway.SetupGet(g => g.ProviderName).Returns("VNPay");
        var momoGateway = new Mock<IPaymentGateway>();
        momoGateway.SetupGet(g => g.ProviderName).Returns("MoMo");

        var factory = new PaymentGatewayFactory(new[] { vnPayGateway.Object, momoGateway.Object });

        factory.GetGateway("vnpay").Should().BeSameAs(vnPayGateway.Object);
        factory.GetGateway("MOMO").Should().BeSameAs(momoGateway.Object);

        var ex = Assert.Throws<BadRequestException>(() => factory.GetGateway("ZaloPay"));
        ex.ErrorCode.Should().Be(ErrorCodes.PaymentUnsupportedProvider);
        ex.MessageArgs.Should().Contain("ZaloPay");

        Assert.Throws<BadRequestException>(() => factory.GetGateway(" "));
    }

    [Fact]
    public async Task PaymentOrderHandlerFactory_ResolvesByTypeOrCanHandleAsync_AndReturnsNullWhenUnknownOnCallback()
    {
        var bookingId = Guid.NewGuid();
        var matchFeeId = Guid.NewGuid();
        var unknownId = Guid.NewGuid();

        var bookingHandler = new Mock<IPaymentOrderHandler>();
        bookingHandler.SetupGet(h => h.ServiceType).Returns("Booking");
        bookingHandler.Setup(h => h.CanHandleAsync(bookingId)).ReturnsAsync(true);
        bookingHandler.Setup(h => h.CanHandleAsync(It.Is<Guid>(id => id != bookingId))).ReturnsAsync(false);

        var matchHandler = new Mock<IPaymentOrderHandler>();
        matchHandler.SetupGet(h => h.ServiceType).Returns("MatchFee");
        matchHandler.Setup(h => h.CanHandleAsync(matchFeeId)).ReturnsAsync(true);
        matchHandler.Setup(h => h.CanHandleAsync(It.Is<Guid>(id => id != matchFeeId))).ReturnsAsync(false);

        var factory = new PaymentOrderHandlerFactory(new[] { bookingHandler.Object, matchHandler.Object });

        factory.GetHandler("booking").Should().BeSameAs(bookingHandler.Object);
        factory.GetHandler("MATCHFEE").Should().BeSameAs(matchHandler.Object);

        var unsupported = Assert.Throws<BadRequestException>(() => factory.GetHandler("Unknown"));
        unsupported.ErrorCode.Should().Be(ErrorCodes.PaymentUnsupportedServiceType);

        (await factory.ResolveForOrderAsync(bookingId)).Should().BeSameAs(bookingHandler.Object);
        (await factory.ResolveForOrderAsync(matchFeeId)).Should().BeSameAs(matchHandler.Object);
        (await factory.ResolveForOrderAsync(unknownId)).Should().BeNull();
        (await factory.ResolveForOrderAsync(bookingId, "UnknownCallbackType")).Should().BeNull();
    }

    [Fact]
    public void ServiceCollection_ResolvesFullPaymentPipelineAsConfiguredInProgram()
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => Mock.Of<IUnitOfWork>());
        services.Configure<VnPaySettings>(opt =>
        {
            opt.TmnCode = "TESTTMN";
            opt.HashSecret = "SECRET";
            opt.BaseUrl = "https://pay.test";
            opt.ReturnUrl = "https://app.test/callback";
            opt.FrontendResultUrl = "https://fe.test/result";
        });
        services.AddScoped<IPaymentGateway, VnPayPaymentGateway>();
        services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();
        services.AddScoped<IPaymentOrderHandler, BookingPaymentOrderHandler>();
        services.AddScoped<IPaymentOrderHandlerFactory, PaymentOrderHandlerFactory>();
        services.AddScoped<IPaymentService, PaymentService>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();
        paymentService.Should().BeOfType<PaymentService>();
        scope.ServiceProvider.GetRequiredService<IPaymentGatewayFactory>().GetGateway("VNPay")
            .Should().BeOfType<VnPayPaymentGateway>();
        scope.ServiceProvider.GetRequiredService<IPaymentOrderHandlerFactory>().GetHandler("Booking")
            .Should().BeOfType<BookingPaymentOrderHandler>();
    }
}
