using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Options;
using SportConnect.Application.DTOs.Payment;
using SportConnect.Application.Options;
using SportConnect.Infrastructure.Services;

namespace SportConnect.UnitTests.Wave2;

public class VnPayPaymentGatewayTests
{
    private static IOptions<VnPaySettings> BuildOptions(string tmnCode = "TESTTMN01") =>
        Options.Create(new VnPaySettings
        {
            TmnCode = tmnCode,
            HashSecret = "TEST_SECRET_KEY_1234567890ABCDEF",
            BaseUrl = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html",
            ReturnUrl = "https://localhost:5001/api/payments/vnpay-callback",
            FrontendResultUrl = "http://localhost:5173/payment-result"
        });

    [Fact]
    public void CreatePaymentUrl_GeneratesSignedUrlFromGenericPaymentRequest()
    {
        var gateway = new VnPayPaymentGateway(BuildOptions());
        var referenceId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var request = new PaymentRequest(
            referenceId,
            "Booking",
            Guid.NewGuid(),
            150000m,
            $"Thanh toan dat san SportConnect booking: {referenceId}",
            "127.0.0.1");

        var url = gateway.CreatePaymentUrl(request);

        gateway.ProviderName.Should().Be("VNPay");
        url.Should().StartWith("https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?");
        url.Should().Contain("vnp_Amount=15000000");
        url.Should().Contain($"vnp_TxnRef={referenceId}");
        url.Should().Contain("vnp_TmnCode=TESTTMN01");

        var queryDict = new Uri(url).Query.TrimStart('?')
            .Split('&')
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => WebUtility.UrlDecode(p[0]), p => WebUtility.UrlDecode(p[1]));

        var verified = gateway.ParseAndVerifyCallback(queryDict);
        verified.IsValidSignature.Should().BeTrue();
        verified.IsValidMerchant.Should().BeTrue();
        verified.AmountTimes100.Should().Be(15000000L);
        verified.OrderId.Should().Be(referenceId.ToString());
    }

    [Fact]
    public void ParseAndVerifyCallback_DetectsTamperedSignatureAndMismatchedTmnCode()
    {
        var gateway = new VnPayPaymentGateway(BuildOptions());
        var secret = "TEST_SECRET_KEY_1234567890ABCDEF";

        var lib = new VnPayLibrary();
        lib.AddRequestData("vnp_Amount", "15000000");
        lib.AddRequestData("vnp_OrderInfo", "Test booking");
        lib.AddRequestData("vnp_ResponseCode", "00");
        lib.AddRequestData("vnp_TmnCode", "WRONGTMN");
        lib.AddRequestData("vnp_TransactionNo", "998877");
        lib.AddRequestData("vnp_TransactionStatus", "00");
        lib.AddRequestData("vnp_TxnRef", "11111111-1111-1111-1111-111111111111");

        var signedUrl = lib.CreateRequestUrl("https://dummy.local", secret);
        var dict = new Uri(signedUrl).Query.TrimStart('?')
            .Split('&')
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => WebUtility.UrlDecode(p[0]), p => WebUtility.UrlDecode(p[1]));

        var wrongTmnResult = gateway.ParseAndVerifyCallback(dict);
        wrongTmnResult.IsValidSignature.Should().BeTrue();
        wrongTmnResult.IsValidMerchant.Should().BeFalse();
        wrongTmnResult.FailureMessage.Should().Be("Invalid TmnCode");

        dict["vnp_Amount"] = "100";
        var tamperedResult = gateway.ParseAndVerifyCallback(dict);
        tamperedResult.IsValidSignature.Should().BeFalse();
    }

    [Fact]
    public void CreatePaymentUrl_ThrowsInvalidOperationException_WhenSettingIsPlaceholder()
    {
        var gateway = new VnPayPaymentGateway(Options.Create(new VnPaySettings
        {
            TmnCode = "YOUR_VNPAY_TMNCODE",
            HashSecret = "SECRET",
            BaseUrl = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html",
            ReturnUrl = "https://localhost/return"
        }));

        var request = new PaymentRequest(Guid.NewGuid(), "Booking", Guid.NewGuid(), 100000m, "Test");

        Action act = () => gateway.CreatePaymentUrl(request);
        act.Should().Throw<InvalidOperationException>().WithMessage("*VnPaySettings:TmnCode*");
    }

    [Fact]
    public void ParseAndVerifyCallback_HandlesCaseInsensitiveKeys_FailsOnNonZeroTransactionStatus_AndValidatesConfig()
    {
        var gateway = new VnPayPaymentGateway(BuildOptions());
        var lib = new VnPayLibrary();
        lib.AddRequestData("vnp_amount", "15000000");
        lib.AddRequestData("VNP_ORDERINFO", "Test booking");
        lib.AddRequestData("vnp_responsecode", "00");
        lib.AddRequestData("vnp_tmncode", "TESTTMN01");
        lib.AddRequestData("vnp_transactionno", "998877");
        lib.AddRequestData("vnp_transactionstatus", "02");
        lib.AddRequestData("Vnp_TxnRef", "11111111-1111-1111-1111-111111111111");

        var signedUrl = lib.CreateRequestUrl("https://dummy.local", "TEST_SECRET_KEY_1234567890ABCDEF");
        var original = new Uri(signedUrl).Query.TrimStart('?')
            .Split('&')
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => WebUtility.UrlDecode(p[0]), p => WebUtility.UrlDecode(p[1]));

        var oddCaseDict = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_amount"] = original["vnp_amount"],
            ["VNP_ORDERINFO"] = original["VNP_ORDERINFO"],
            ["vnp_responsecode"] = original["vnp_responsecode"],
            ["vnp_tmncode"] = original["vnp_tmncode"],
            ["vnp_transactionno"] = original["vnp_transactionno"],
            ["vnp_transactionstatus"] = original["vnp_transactionstatus"],
            ["Vnp_TxnRef"] = original["Vnp_TxnRef"],
            ["vnp_securehash"] = original["vnp_SecureHash"]
        };

        var result = gateway.ParseAndVerifyCallback(oddCaseDict);
        result.IsValidSignature.Should().BeTrue();
        result.IsValidMerchant.Should().BeTrue();
        result.Success.Should().BeFalse();
        result.OrderId.Should().Be("11111111-1111-1111-1111-111111111111");
        result.AmountTimes100.Should().Be(15000000L);

        var urlWithEmptyIp = gateway.CreatePaymentUrl(new PaymentRequest(
            Guid.NewGuid(), "Booking", Guid.NewGuid(), 100000m, "Test", ""));
        urlWithEmptyIp.Should().Contain("vnp_IpAddr=127.0.0.1");

        var badConfigGateway = new VnPayPaymentGateway(Options.Create(new VnPaySettings
        {
            TmnCode = "YOUR_VNPAY_TMNCODE",
            HashSecret = "YOUR_VNPAY_HASHSECRET"
        }));
        Action parseBadConfig = () => badConfigGateway.ParseAndVerifyCallback(oddCaseDict);
        parseBadConfig.Should().Throw<InvalidOperationException>().WithMessage("*VnPaySettings:TmnCode*");
    }
}
