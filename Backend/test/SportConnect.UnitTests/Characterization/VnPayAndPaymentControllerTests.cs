using System.Net;
using System.Security.Claims;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using SportConnect.API.Controllers;
using SportConnect.Application.Interfaces;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Services;

namespace SportConnect.UnitTests.Characterization;

public class VnPayAndPaymentControllerTests
{
    private static IConfiguration BuildVnPayConfig(bool allowReturnConfirm = false)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["VnPaySettings:TmnCode"] = "TESTTMN01",
                ["VnPaySettings:HashSecret"] = "TEST_SECRET_KEY_1234567890ABCDEF",
                ["VnPaySettings:BaseUrl"] = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html",
                ["VnPaySettings:ReturnUrl"] = "https://localhost:5001/api/payment/vnpay-callback",
                ["VnPaySettings:FrontendResultUrl"] = "http://localhost:5173/payment-result",
                ["VnPaySettings:AllowReturnUrlConfirm"] = allowReturnConfirm.ToString()
            })
            .Build();
    }

    private static ClaimsPrincipal CreateUserPrincipal(Guid userId) =>
        new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }, "Test"));

    private static string SerializeOkResult(IActionResult? actionResult)
    {
        var ok = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        return JsonSerializer.Serialize(ok.Value);
    }

    [Fact]
    public void VnPayService_CreatePaymentUrl_FormatsAmountTimes100AndProducesVerifiableSignature()
    {
        var config = BuildVnPayConfig();
        var service = new VnPayService(config);
        var booking = new Booking
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            TotalPrice = 150000m
        };

        var url = service.CreatePaymentUrl(booking, "127.0.0.1");

        url.Should().StartWith("https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?");
        url.Should().Contain("vnp_Amount=15000000");
        url.Should().Contain($"vnp_TxnRef={booking.Id}");
        url.Should().Contain("vnp_TmnCode=TESTTMN01");

        var queryDict = new Uri(url).Query.TrimStart('?')
            .Split('&')
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => WebUtility.UrlDecode(p[0]), p => WebUtility.UrlDecode(p[1]));
        var verified = service.ExecutePayment(queryDict);
        verified.IsValidSignature.Should().BeTrue();
        verified.Amount.Should().Be(15000000);
        verified.OrderId.Should().Be(booking.Id.ToString());
    }

    [Fact]
    public void VnPayService_ExecutePayment_ValidatesHmacSha512SignatureAndResponseCodes()
    {
        var config = BuildVnPayConfig();
        var secret = config["VnPaySettings:HashSecret"]!;
        var service = new VnPayService(config);

        var lib = new VnPayLibrary();
        lib.AddRequestData("vnp_Amount", "15000000");
        lib.AddRequestData("vnp_OrderInfo", "Test booking");
        lib.AddRequestData("vnp_ResponseCode", "00");
        lib.AddRequestData("vnp_TmnCode", "TESTTMN01");
        lib.AddRequestData("vnp_TransactionNo", "998877");
        lib.AddRequestData("vnp_TransactionStatus", "00");
        lib.AddRequestData("vnp_TxnRef", "11111111-1111-1111-1111-111111111111");

        var signedUrl = lib.CreateRequestUrl("https://dummy.local", secret);
        var dict = new Uri(signedUrl).Query.TrimStart('?')
            .Split('&')
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => WebUtility.UrlDecode(p[0]), p => WebUtility.UrlDecode(p[1]));

        var validResult = service.ExecutePayment(dict);
        validResult.IsValidSignature.Should().BeTrue();
        validResult.Success.Should().BeTrue();
        validResult.Amount.Should().Be(15000000);
        validResult.TransactionId.Should().Be("998877");

        dict["vnp_Amount"] = "100";
        var tamperedResult = service.ExecutePayment(dict);
        tamperedResult.IsValidSignature.Should().BeFalse();
        tamperedResult.Success.Should().BeFalse();
    }

    [Fact]
    public async Task PaymentController_CreateVnPayUrl_HandlesNotFoundForbidBadRequestAndSuccess()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var pendingId = Guid.NewGuid();
        var confirmedId = Guid.NewGuid();
        var missingId = Guid.NewGuid();

        var bookingRepo = new Mock<IGenericRepository<Booking>>();
        bookingRepo.Setup(r => r.GetByIdAsync(pendingId)).ReturnsAsync(new Booking { Id = pendingId, BookerId = ownerId, Status = "PENDING", TotalPrice = 100000m });
        bookingRepo.Setup(r => r.GetByIdAsync(confirmedId)).ReturnsAsync(new Booking { Id = confirmedId, BookerId = ownerId, Status = "CONFIRMED", TotalPrice = 100000m });
        bookingRepo.Setup(r => r.GetByIdAsync(missingId)).ReturnsAsync((Booking?)null);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.Repository<Booking>()).Returns(bookingRepo.Object);

        var vnPay = new Mock<IVnPayService>();
        vnPay.Setup(v => v.CreatePaymentUrl(It.IsAny<Booking>(), It.IsAny<string>())).Returns("https://vnpay.test/pay");

        var controller = new PaymentController(vnPay.Object, uow.Object, BuildVnPayConfig(), Mock.Of<IWebHostEnvironment>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = CreateUserPrincipal(otherUserId) } }
        };

        (await controller.CreateVnPayUrl(pendingId)).Should().BeOfType<ForbidResult>();

        controller.ControllerContext.HttpContext.User = CreateUserPrincipal(ownerId);
        (await controller.CreateVnPayUrl(missingId)).Should().BeOfType<NotFoundObjectResult>();
        (await controller.CreateVnPayUrl(confirmedId)).Should().BeOfType<BadRequestObjectResult>();

        var okJson = SerializeOkResult(await controller.CreateVnPayUrl(pendingId));
        okJson.Should().Contain("https://vnpay.test/pay");
    }

    [Theory]
    [InlineData(false, "TESTTMN01", "PENDING", 20000000L, true, "97", "Invalid signature")]
    [InlineData(true, "WRONGTMN", "PENDING", 20000000L, true, "97", "Invalid TmnCode")]
    [InlineData(true, "TESTTMN01", "PENDING", 100L, true, "04", "Invalid amount")]
    [InlineData(true, "TESTTMN01", "CONFIRMED", 20000000L, true, "02", "Order already confirmed")]
    [InlineData(true, "TESTTMN01", "CANCELLED", 20000000L, true, "02", "Order status invalid")]
    [InlineData(true, "TESTTMN01", "PENDING", 20000000L, false, "00", "Confirm Success")]
    public async Task PaymentController_VnPayIpn_ReturnsExpectedRspCodeForAllEdgeCases(
        bool validSig,
        string tmnCode,
        string initialStatus,
        long amount,
        bool paymentSuccess,
        string expectedRspCode,
        string expectedMsg)
    {
        var bookingId = Guid.NewGuid();
        var booking = new Booking { Id = bookingId, BookerId = Guid.NewGuid(), Status = initialStatus, TotalPrice = 200000m };

        var bookingRepo = new Mock<IGenericRepository<Booking>>();
        bookingRepo.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(booking);

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.Repository<Booking>()).Returns(bookingRepo.Object);

        var vnPay = new Mock<IVnPayService>();
        vnPay.Setup(v => v.ExecutePayment(It.IsAny<Dictionary<string, string>>()))
            .Returns(new VnPayPaymentResponse
            {
                Success = paymentSuccess,
                IsValidSignature = validSig,
                OrderId = bookingId.ToString(),
                TmnCode = tmnCode,
                Amount = amount,
                TransactionId = "TXN123",
                VnPayResponseCode = paymentSuccess ? "00" : "24"
            });

        var controller = new PaymentController(vnPay.Object, uow.Object, BuildVnPayConfig(), Mock.Of<IWebHostEnvironment>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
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

        var vnPay = new Mock<IVnPayService>();
        vnPay.Setup(v => v.ExecutePayment(It.IsAny<Dictionary<string, string>>()))
            .Returns(new VnPayPaymentResponse
            {
                Success = true,
                IsValidSignature = true,
                OrderId = orderIdText,
                TmnCode = "TESTTMN01",
                Amount = 20000000
            });

        var controller = new PaymentController(vnPay.Object, uow.Object, BuildVnPayConfig(), Mock.Of<IWebHostEnvironment>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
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

        var vnPay = new Mock<IVnPayService>();
        vnPay.Setup(v => v.ExecutePayment(It.IsAny<Dictionary<string, string>>()))
            .Returns(new VnPayPaymentResponse
            {
                Success = true,
                IsValidSignature = true,
                OrderId = bookingId.ToString(),
                TmnCode = "TESTTMN01",
                Amount = 20000000,
                TransactionId = "TXN999",
                VnPayResponseCode = "00"
            });

        var controller = new PaymentController(vnPay.Object, uow.Object, BuildVnPayConfig(), Mock.Of<IWebHostEnvironment>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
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

        var vnPay = new Mock<IVnPayService>();
        vnPay.Setup(v => v.ExecutePayment(It.IsAny<Dictionary<string, string>>()))
            .Returns(new VnPayPaymentResponse
            {
                Success = true,
                IsValidSignature = true,
                OrderId = bookingId.ToString(),
                TmnCode = "TESTTMN01",
                Amount = 20000000,
                TransactionId = "TXN999",
                VnPayResponseCode = "00"
            });

        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns(envName);

        var controller = new PaymentController(vnPay.Object, uow.Object, BuildVnPayConfig(allowReturnConfirm), env.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var redirect = (await controller.VnPayCallback()).Should().BeOfType<RedirectResult>().Subject;
        redirect.Url.Should().Be($"http://localhost:5173/payment-result?status={expectedStatusParam}&bookingId={bookingId}");
        booking.Status.Should().Be(expectedBookingStatus);
        uow.Verify(u => u.CompleteAsync(), Times.Exactly(expectedCompleteCalls));
    }
}
