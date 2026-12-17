using FluentAssertions;
using Moq;
using SportConnect.Application.DTOs.Payment;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Payment;

namespace SportConnect.UnitTests.Wave2;

public class PaymentServiceTests
{
    [Fact]
    public async Task CreatePaymentUrlAsync_ValidatesOrderAndDelegatesToGatewayWithoutBookingCoupling()
    {
        var referenceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var builtRequest = new PaymentRequest(
            referenceId,
            "Booking",
            userId,
            150000m,
            $"Thanh toan dat san SportConnect booking: {referenceId}",
            "127.0.0.1");

        var handlerMock = new Mock<IPaymentOrderHandler>();
        handlerMock.SetupGet(h => h.ServiceType).Returns("Booking");
        handlerMock.Setup(h => h.ValidateAndBuildRequestAsync(referenceId, userId, "10.0.0.1"))
            .ReturnsAsync(builtRequest with { IpAddress = "10.0.0.1" });

        var handlerFactoryMock = new Mock<IPaymentOrderHandlerFactory>();
        handlerFactoryMock.Setup(f => f.GetHandler("Booking")).Returns(handlerMock.Object);

        var gatewayMock = new Mock<IPaymentGateway>();
        gatewayMock.SetupGet(g => g.ProviderName).Returns("VNPay");
        gatewayMock.Setup(g => g.CreatePaymentUrl(It.Is<PaymentRequest>(r =>
            r.ReferenceId == referenceId &&
            r.ServiceType == "Booking" &&
            r.Amount == 150000m &&
            r.IpAddress == "10.0.0.1")))
            .Returns("https://pay.vnpay.test/checkout");

        var gatewayFactoryMock = new Mock<IPaymentGatewayFactory>();
        gatewayFactoryMock.Setup(f => f.GetGateway("VNPay")).Returns(gatewayMock.Object);

        var service = new PaymentService(gatewayFactoryMock.Object, handlerFactoryMock.Object);

        var url = await service.CreatePaymentUrlAsync("VNPay", "Booking", referenceId, userId, "10.0.0.1");

        url.Should().Be("https://pay.vnpay.test/checkout");
        handlerMock.Verify(h => h.ValidateAndBuildRequestAsync(referenceId, userId, "10.0.0.1"), Times.Once);
        gatewayMock.Verify(g => g.CreatePaymentUrl(It.IsAny<PaymentRequest>()), Times.Once);
    }

    [Theory]
    [InlineData(false, true, null, "not-a-guid", "97", "Invalid signature", "fail", false)]
    [InlineData(true, false, "Invalid TmnCode", "11111111-1111-1111-1111-111111111111", "97", "Invalid TmnCode", "fail", false)]
    [InlineData(true, true, null, "not-a-guid", "01", "Order not found", "fail", false)]
    public async Task HandleCallbackAsync_ReturnsExpectedErrorCodes_BeforeOrderCompletion(
        bool isValidSig,
        bool isValidMerchant,
        string? merchantError,
        string orderId,
        string expectedRspCode,
        string expectedMessage,
        string expectedRedirect,
        bool expectHandlerLookup)
    {
        var query = new Dictionary<string, string> { ["vnp_TxnRef"] = orderId };

        var gatewayMock = new Mock<IPaymentGateway>();
        gatewayMock.Setup(g => g.ParseAndVerifyCallback(query)).Returns(new PaymentGatewayCallbackResult
        {
            Provider = "VNPay",
            IsValidSignature = isValidSig,
            IsValidMerchant = isValidMerchant,
            FailureMessage = merchantError,
            OrderId = orderId,
            Success = true,
            AmountTimes100 = 20000000L
        });

        var gatewayFactoryMock = new Mock<IPaymentGatewayFactory>();
        gatewayFactoryMock.Setup(f => f.GetGateway("VNPay")).Returns(gatewayMock.Object);

        var handlerFactoryMock = new Mock<IPaymentOrderHandlerFactory>();
        var service = new PaymentService(gatewayFactoryMock.Object, handlerFactoryMock.Object);

        var result = await service.HandleCallbackAsync("VNPay", query, allowCommit: true);

        result.RspCode.Should().Be(expectedRspCode);
        result.Message.Should().Be(expectedMessage);
        result.RedirectStatus.Should().Be(expectedRedirect);
        result.OrderId.Should().Be(orderId);
        if (!expectHandlerLookup)
        {
            handlerFactoryMock.Verify(f => f.ResolveForOrderAsync(It.IsAny<Guid>(), It.IsAny<string?>()), Times.Never);
        }
    }

    [Fact]
    public async Task HandleCallbackAsync_Returns01_WhenNoOrderHandlerClaimsReferenceId()
    {
        var referenceId = Guid.NewGuid();
        var query = new Dictionary<string, string> { ["vnp_TxnRef"] = referenceId.ToString() };

        var gatewayMock = new Mock<IPaymentGateway>();
        gatewayMock.Setup(g => g.ParseAndVerifyCallback(query)).Returns(new PaymentGatewayCallbackResult
        {
            Provider = "VNPay",
            IsValidSignature = true,
            IsValidMerchant = true,
            OrderId = referenceId.ToString(),
            Success = true,
            AmountTimes100 = 10000000L
        });

        var gatewayFactoryMock = new Mock<IPaymentGatewayFactory>();
        gatewayFactoryMock.Setup(f => f.GetGateway("VNPay")).Returns(gatewayMock.Object);

        var handlerFactoryMock = new Mock<IPaymentOrderHandlerFactory>();
        handlerFactoryMock.Setup(f => f.ResolveForOrderAsync(referenceId, null)).ReturnsAsync((IPaymentOrderHandler?)null);

        var service = new PaymentService(gatewayFactoryMock.Object, handlerFactoryMock.Object);

        var result = await service.HandleCallbackAsync("VNPay", query, allowCommit: true);

        result.RspCode.Should().Be("01");
        result.Message.Should().Be("Order not found");
        result.RedirectStatus.Should().Be("fail");
        result.OrderId.Should().Be(referenceId.ToString());
    }

    [Fact]
    public async Task HandleCallbackAsync_DelegatesCompletionToResolvedOrderHandler()
    {
        var referenceId = Guid.NewGuid();
        var query = new Dictionary<string, string> { ["vnp_TxnRef"] = referenceId.ToString() };

        var gatewayMock = new Mock<IPaymentGateway>();
        gatewayMock.Setup(g => g.ParseAndVerifyCallback(query)).Returns(new PaymentGatewayCallbackResult
        {
            Provider = "VNPay",
            ServiceType = "MatchFee",
            IsValidSignature = true,
            IsValidMerchant = true,
            OrderId = referenceId.ToString(),
            TransactionId = "TXN-888",
            Success = true,
            AmountTimes100 = 5000000L
        });

        var gatewayFactoryMock = new Mock<IPaymentGatewayFactory>();
        gatewayFactoryMock.Setup(f => f.GetGateway("VNPay")).Returns(gatewayMock.Object);

        var expectedResult = new PaymentProcessResult
        {
            RspCode = "00",
            Message = "Confirm Success",
            RedirectStatus = "success",
            OrderId = referenceId.ToString()
        };

        var handlerMock = new Mock<IPaymentOrderHandler>();
        handlerMock.Setup(h => h.CompleteOrderAsync(referenceId, 5000000L, "TXN-888", true, true))
            .ReturnsAsync(expectedResult);

        var handlerFactoryMock = new Mock<IPaymentOrderHandlerFactory>();
        handlerFactoryMock.Setup(f => f.ResolveForOrderAsync(referenceId, "MatchFee"))
            .ReturnsAsync(handlerMock.Object);

        var service = new PaymentService(gatewayFactoryMock.Object, handlerFactoryMock.Object);

        var result = await service.HandleCallbackAsync("VNPay", query, allowCommit: true);

        result.Should().BeSameAs(expectedResult);
        handlerMock.Verify(h => h.CompleteOrderAsync(referenceId, 5000000L, "TXN-888", true, true), Times.Once);
    }

    [Fact]
    public async Task HandleCallbackAsync_PrefersExplicitServiceTypeParameter_OverCallbackServiceType()
    {
        var referenceId = Guid.NewGuid();
        var query = new Dictionary<string, string> { ["vnp_TxnRef"] = referenceId.ToString() };

        var gatewayMock = new Mock<IPaymentGateway>();
        gatewayMock.Setup(g => g.ParseAndVerifyCallback(query)).Returns(new PaymentGatewayCallbackResult
        {
            Provider = "VNPay",
            ServiceType = "Booking",
            IsValidSignature = true,
            IsValidMerchant = true,
            OrderId = referenceId.ToString(),
            TransactionId = "TXN-OVERRIDE",
            Success = true,
            AmountTimes100 = 1000000L
        });

        var gatewayFactoryMock = new Mock<IPaymentGatewayFactory>();
        gatewayFactoryMock.Setup(f => f.GetGateway("VNPay")).Returns(gatewayMock.Object);

        var expected = new PaymentProcessResult { RspCode = "00", Message = "Confirm Success", RedirectStatus = "success", OrderId = referenceId.ToString() };
        var handlerMock = new Mock<IPaymentOrderHandler>();
        handlerMock.Setup(h => h.CompleteOrderAsync(referenceId, 1000000L, "TXN-OVERRIDE", true, false)).ReturnsAsync(expected);

        var handlerFactoryMock = new Mock<IPaymentOrderHandlerFactory>();
        handlerFactoryMock.Setup(f => f.ResolveForOrderAsync(referenceId, "Membership")).ReturnsAsync(handlerMock.Object);

        var service = new PaymentService(gatewayFactoryMock.Object, handlerFactoryMock.Object);

        var result = await service.HandleCallbackAsync("VNPay", query, allowCommit: false, serviceType: "Membership");

        result.Should().BeSameAs(expected);
        handlerFactoryMock.Verify(f => f.ResolveForOrderAsync(referenceId, "Membership"), Times.Once);
    }
}
