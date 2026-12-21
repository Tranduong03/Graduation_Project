using System.Net;
using System.Security.Claims;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;
using SportConnect.API.Controllers;
using SportConnect.Application.DTOs.Payment;
using SportConnect.Application.Options;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Services;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Payment;

namespace SportConnect.UnitTests.Characterization;

public class VnPayAndPaymentControllerTests
{
    private static IOptions<VnPaySettings> BuildVnPayOptions(bool allowReturnConfirm = false, string frontendResultUrl = "http://localhost:5173/payment-result") =>
        Options.Create(new VnPaySettings
        {
            TmnCode = "TESTTMN01",
            HashSecret = "TEST_SECRET_KEY_1234567890ABCDEF",
            BaseUrl = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html",
            ReturnUrl = "https://localhost:5001/api/payments/vnpay-callback",
            FrontendResultUrl = frontendResultUrl,
            AllowReturnUrlConfirm = allowReturnConfirm
        });

    private static PaymentService BuildRealPaymentService(
        IUnitOfWork uow,
        IOptions<VnPaySettings>? vnPayOptions = null)
    {
        var gateways = new IPaymentGateway[] { new VnPayPaymentGateway(vnPayOptions ?? BuildVnPayOptions()) };
        var handlers = new IPaymentOrderHandler[] { new BookingPaymentOrderHandler(uow) };
        return new PaymentService(new PaymentGatewayFactory(gateways), new PaymentOrderHandlerFactory(handlers));
    }

    private static Dictionary<string, string> BuildSignedVnPayQuery(
        Guid bookingId,
        long amountTimes100,
        string tmnCode = "TESTTMN01",
        string responseCode = "00",
        string transactionStatus = "00",
        string transactionNo = "TXN999",
        bool tamperAmount = false)
    {
        var lib = new VnPayLibrary();
        lib.AddRequestData("vnp_Amount", amountTimes100.ToString());
        lib.AddRequestData("vnp_OrderInfo", $"Thanh toan dat san SportConnect booking: {bookingId}");
        lib.AddRequestData("vnp_ResponseCode", responseCode);
        lib.AddRequestData("vnp_TmnCode", tmnCode);
        lib.AddRequestData("vnp_TransactionNo", transactionNo);
        lib.AddRequestData("vnp_TransactionStatus", transactionStatus);
        lib.AddRequestData("vnp_TxnRef", bookingId.ToString());

        var signedUrl = lib.CreateRequestUrl("https://dummy.local", "TEST_SECRET_KEY_1234567890ABCDEF");
        var dict = new Uri(signedUrl).Query.TrimStart('?')
            .Split('&')
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => WebUtility.UrlDecode(p[0]), p => WebUtility.UrlDecode(p[1]));

        if (tamperAmount)
        {
            dict["vnp_Amount"] = "100";
        }

        return dict;
    }

    private static ClaimsPrincipal CreateUserPrincipal(Guid userId) =>
        new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }, "Test"));

    private static string SerializeOkResult(IActionResult? actionResult)
    {
        var ok = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        return JsonSerializer.Serialize(ok.Value);
    }

    [Fact]
    public async Task VnPayPipeline_CreatePaymentUrl_FormatsAmountTimes100AndProducesVerifiableSignature()
    {
        var bookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var ownerId = Guid.NewGuid();
        var booking = new Booking { Id = bookingId, BookerId = ownerId, Status = "PENDING", TotalPrice = 150000m };

        var repo = new Mock<IGenericRepository<Booking>>();
        repo.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(booking);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.Repository<Booking>()).Returns(repo.Object);

        var options = BuildVnPayOptions();
        var service = BuildRealPaymentService(uow.Object, options);

        var url = await service.CreatePaymentUrlAsync("VNPay", "Booking", bookingId, ownerId, "127.0.0.1");

        url.Should().StartWith("https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?");
        url.Should().Contain("vnp_Amount=15000000");
        url.Should().Contain($"vnp_TxnRef={booking.Id}");
        url.Should().Contain("vnp_TmnCode=TESTTMN01");

        var queryDict = new Uri(url).Query.TrimStart('?')
            .Split('&')
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => WebUtility.UrlDecode(p[0]), p => WebUtility.UrlDecode(p[1]));

        var verified = new VnPayPaymentGateway(options).ParseAndVerifyCallback(queryDict);
        verified.IsValidSignature.Should().BeTrue();
        verified.IsValidMerchant.Should().BeTrue();
        verified.AmountTimes100.Should().Be(15000000);
        verified.OrderId.Should().Be(booking.Id.ToString());
    }

    [Fact]
    public async Task PaymentController_CreateVnPayUrl_DelegatesToIPaymentServiceAndEnforcesUserClaim()
    {
        var userId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var paymentService = new Mock<IPaymentService>();
        paymentService
            .Setup(p => p.CreatePaymentUrlAsync("VNPay", "Booking", bookingId, userId, It.IsAny<string>()))
            .ReturnsAsync("https://vnpay.test/pay");

        var controller = new PaymentController(paymentService.Object, BuildVnPayOptions(), Mock.Of<IWebHostEnvironment>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        (await controller.CreateVnPayUrl(bookingId)).Should().BeOfType<UnauthorizedResult>();

        controller.ControllerContext.HttpContext.User = CreateUserPrincipal(userId);
        var okJson = SerializeOkResult(await controller.CreateVnPayUrl(bookingId));
        okJson.Should().Contain("https://vnpay.test/pay");

        paymentService.Setup(p => p.CreatePaymentUrlAsync("VNPay", "Booking", bookingId, userId, It.IsAny<string>()))
            .ThrowsAsync(new ForbiddenException("Bạn không có quyền thanh toán đơn này."));
        await Assert.ThrowsAsync<ForbiddenException>(() => controller.CreateVnPayUrl(bookingId));
    }

    [Theory]
    [InlineData(true, "TESTTMN01", "PENDING", 20000000L, "00", "97", "Invalid signature")]
    [InlineData(false, "WRONGTMN", "PENDING", 20000000L, "00", "97", "Invalid TmnCode")]
    [InlineData(false, "TESTTMN01", "PENDING", 100L, "00", "04", "Invalid amount")]
    [InlineData(false, "TESTTMN01", "CONFIRMED", 20000000L, "00", "02", "Order already confirmed")]
    [InlineData(false, "TESTTMN01", "CANCELLED", 20000000L, "00", "02", "Order status invalid")]
    [InlineData(false, "TESTTMN01", "PENDING", 20000000L, "24", "00", "Confirm Success")]
    public async Task PaymentController_VnPayIpn_ReturnsExpectedRspCodeForAllEdgeCases(
        bool tamperAmount,
        string tmnCode,
        string initialStatus,
        long amountTimes100,
        string responseCode,
        string expectedRspCode,
        string expectedMsg)
    {
        var bookingId = Guid.NewGuid();
        var booking = new Booking { Id = bookingId, BookerId = Guid.NewGuid(), Status = initialStatus, TotalPrice = 200000m };

        var bookingRepo = new Mock<IGenericRepository<Booking>>();
        bookingRepo.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(booking);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.Repository<Booking>()).Returns(bookingRepo.Object);

        var paymentService = BuildRealPaymentService(uow.Object);
        var queryDict = BuildSignedVnPayQuery(bookingId, amountTimes100, tmnCode, responseCode, responseCode, "TXN123", tamperAmount);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.QueryString = QueryString.Create(queryDict!);

        var controller = new PaymentController(paymentService, BuildVnPayOptions(), Mock.Of<IWebHostEnvironment>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        var json = SerializeOkResult(await controller.VnPayIpn());
        json.Should().Contain($"\"RspCode\":\"{expectedRspCode}\"");
        json.Should().Contain($"\"Message\":\"{expectedMsg}\"");
        booking.Status.Should().Be(initialStatus);
        uow.Verify(u => u.CompleteAsync(), Times.Never);
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("22222222-2222-2222-2222-222222222222")]
    public async Task PaymentController_VnPayIpn_Returns01_WhenOrderIdInvalidOrMissing(string orderIdText)
    {
        var bookingRepo = new Mock<IGenericRepository<Booking>>();
        bookingRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Booking?)null);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.Repository<Booking>()).Returns(bookingRepo.Object);

        var paymentService = BuildRealPaymentService(uow.Object);
        var lib = new VnPayLibrary();
        lib.AddRequestData("vnp_Amount", "20000000");
        lib.AddRequestData("vnp_ResponseCode", "00");
        lib.AddRequestData("vnp_TmnCode", "TESTTMN01");
        lib.AddRequestData("vnp_TxnRef", orderIdText);
        var signedUrl = lib.CreateRequestUrl("https://dummy.local", "TEST_SECRET_KEY_1234567890ABCDEF");

        var httpContext = new DefaultHttpContext();
        httpContext.Request.QueryString = new QueryString(new Uri(signedUrl).Query);

        var controller = new PaymentController(paymentService, BuildVnPayOptions(), Mock.Of<IWebHostEnvironment>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        var json = SerializeOkResult(await controller.VnPayIpn());
        json.Should().Contain("\"RspCode\":\"01\"");
    }

    [Fact]
    public async Task PaymentController_VnPayIpn_ConfirmsPendingBookingOnValidSuccess()
    {
        var bookingId = Guid.NewGuid();
        var booking = new Booking { Id = bookingId, BookerId = Guid.NewGuid(), Status = "PENDING", TotalPrice = 200000m };

        var bookingRepo = new Mock<IGenericRepository<Booking>>();
        bookingRepo.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(booking);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.Repository<Booking>()).Returns(bookingRepo.Object);
        uow.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var paymentService = BuildRealPaymentService(uow.Object);
        var queryDict = BuildSignedVnPayQuery(bookingId, 20000000L, "TESTTMN01", "00", "00", "TXN999");

        var httpContext = new DefaultHttpContext();
        httpContext.Request.QueryString = QueryString.Create(queryDict!);

        var controller = new PaymentController(paymentService, BuildVnPayOptions(), Mock.Of<IWebHostEnvironment>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        var json = SerializeOkResult(await controller.VnPayIpn());
        json.Should().Contain("\"RspCode\":\"00\"");
        booking.Status.Should().Be("CONFIRMED");
        booking.ReceiptUrl.Should().Be("TXN999");
        bookingRepo.Verify(r => r.Update(booking), Times.Once);
        uow.Verify(u => u.CompleteAsync(), Times.Once);
    }

    [Theory]
    [InlineData("Production", false, "pending", "PENDING", 0)]
    [InlineData("Development", false, "success", "CONFIRMED", 1)]
    [InlineData("Production", true, "success", "CONFIRMED", 1)]
    public async Task PaymentController_VnPayCallback_RespectsEnvironmentAndAllowReturnUrlConfirmFlag(
        string envName,
        bool allowReturnConfirm,
        string expectedStatusParam,
        string expectedBookingStatus,
        int expectedCompleteCalls)
    {
        var bookingId = Guid.NewGuid();
        var booking = new Booking { Id = bookingId, BookerId = Guid.NewGuid(), Status = "PENDING", TotalPrice = 200000m };

        var bookingRepo = new Mock<IGenericRepository<Booking>>();
        bookingRepo.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(booking);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.Repository<Booking>()).Returns(bookingRepo.Object);
        uow.Setup(u => u.CompleteAsync()).ReturnsAsync(1);

        var options = BuildVnPayOptions(allowReturnConfirm);
        var paymentService = BuildRealPaymentService(uow.Object, options);
        var queryDict = BuildSignedVnPayQuery(bookingId, 20000000L, "TESTTMN01", "00", "00", "TXN999");

        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns(envName);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.QueryString = QueryString.Create(queryDict!);

        var controller = new PaymentController(paymentService, options, env.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        var redirect = (await controller.VnPayCallback()).Should().BeOfType<RedirectResult>().Subject;
        redirect.Url.Should().Be($"http://localhost:5173/payment-result?status={expectedStatusParam}&bookingId={bookingId}");
        booking.Status.Should().Be(expectedBookingStatus);
        uow.Verify(u => u.CompleteAsync(), Times.Exactly(expectedCompleteCalls));
    }

    [Theory]
    [InlineData("")]
    [InlineData("YOUR_FRONTEND_PAYMENT_RESULT_URL")]
    public async Task PaymentController_VnPayCallback_FailsBeforeCallingPaymentService_WhenFrontendUrlIsMissingOrPlaceholder(string invalidUrl)
    {
        var paymentService = new Mock<IPaymentService>();
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Development");

        var controller = new PaymentController(
            paymentService.Object,
            BuildVnPayOptions(allowReturnConfirm: false, frontendResultUrl: invalidUrl),
            env.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => controller.VnPayCallback());
        paymentService.Verify(
            p => p.HandleCallbackAsync(It.IsAny<string>(), It.IsAny<IDictionary<string, string>>(), It.IsAny<bool>(), It.IsAny<string?>()),
            Times.Never);
    }

    [Fact]
    public async Task PaymentController_CreateVnPayUrl_NormalizesLoopbackIp_And_VnPayCallback_RedirectsFailWhenDeclined()
    {
        var userId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var paymentService = new Mock<IPaymentService>();
        paymentService
            .Setup(p => p.CreatePaymentUrlAsync("VNPay", "Booking", bookingId, userId, "127.0.0.1"))
            .ReturnsAsync("https://vnpay.test/loopback");
        paymentService
            .Setup(p => p.HandleCallbackAsync("VNPay", It.IsAny<IDictionary<string, string>>(), false, null))
            .ReturnsAsync(new PaymentProcessResult { RspCode = "00", Message = "Confirm Success", RedirectStatus = "fail", OrderId = bookingId.ToString() });

        var httpContext = new DefaultHttpContext { User = CreateUserPrincipal(userId) };
        httpContext.Connection.RemoteIpAddress = IPAddress.IPv6Loopback;
        httpContext.Request.QueryString = new QueryString("?vnp_ResponseCode=24");

        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns("Production");

        var controller = new PaymentController(paymentService.Object, BuildVnPayOptions(), env.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        var okJson = SerializeOkResult(await controller.CreateVnPayUrl(bookingId));
        okJson.Should().Contain("https://vnpay.test/loopback");
        paymentService.Verify(p => p.CreatePaymentUrlAsync("VNPay", "Booking", bookingId, userId, "127.0.0.1"), Times.Once);

        var redirect = (await controller.VnPayCallback()).Should().BeOfType<RedirectResult>().Subject;
        redirect.Url.Should().Be($"http://localhost:5173/payment-result?status=fail&bookingId={bookingId}");
    }
}
