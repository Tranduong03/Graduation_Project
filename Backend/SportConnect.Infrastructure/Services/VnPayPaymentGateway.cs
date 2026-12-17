using Microsoft.Extensions.Options;
using SportConnect.Application.DTOs.Payment;
using SportConnect.Application.Options;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.Infrastructure.Services;

public class VnPayPaymentGateway : IPaymentGateway
{
    private readonly VnPaySettings _settings;

    public VnPayPaymentGateway(IOptions<VnPaySettings> options)
    {
        _settings = options.Value;
    }

    public string ProviderName => "VNPay";

    private static string ValidateRequiredSetting(string? value, string key)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("GETSECRETKEYHERE", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Missing or unconfigured VNPay setting: {key}");
        }

        return value;
    }

    private static DateTime GetVietnamNow()
    {
        try
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"));
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));
            }
            catch (TimeZoneNotFoundException)
            {
                return DateTime.UtcNow.AddHours(7);
            }
        }
    }

    public string CreatePaymentUrl(PaymentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var tmnCode = ValidateRequiredSetting(_settings.TmnCode, "VnPaySettings:TmnCode");
        var hashSecret = ValidateRequiredSetting(_settings.HashSecret, "VnPaySettings:HashSecret");
        var baseUrl = ValidateRequiredSetting(_settings.BaseUrl, "VnPaySettings:BaseUrl");
        var returnUrl = ValidateRequiredSetting(_settings.ReturnUrl, "VnPaySettings:ReturnUrl");

        var vnpay = new VnPayLibrary();
        var amount = (long)Math.Round(request.Amount * 100, MidpointRounding.AwayFromZero);

        vnpay.AddRequestData("vnp_Version", "2.1.0");
        vnpay.AddRequestData("vnp_Command", "pay");
        vnpay.AddRequestData("vnp_TmnCode", tmnCode);
        vnpay.AddRequestData("vnp_Amount", amount.ToString());
        vnpay.AddRequestData("vnp_CreateDate", GetVietnamNow().ToString("yyyyMMddHHmmss"));
        vnpay.AddRequestData("vnp_CurrCode", "VND");
        vnpay.AddRequestData("vnp_IpAddr", string.IsNullOrWhiteSpace(request.IpAddress) ? "127.0.0.1" : request.IpAddress);
        vnpay.AddRequestData("vnp_Locale", "vn");
        vnpay.AddRequestData("vnp_OrderInfo", request.OrderDescription);
        vnpay.AddRequestData("vnp_OrderType", "other");
        vnpay.AddRequestData("vnp_ReturnUrl", returnUrl);
        vnpay.AddRequestData("vnp_TxnRef", request.ReferenceId.ToString());

        return vnpay.CreateRequestUrl(baseUrl, hashSecret);
    }

    public PaymentGatewayCallbackResult ParseAndVerifyCallback(IDictionary<string, string> queryParams)
    {
        ArgumentNullException.ThrowIfNull(queryParams);

        var expectedTmnCode = ValidateRequiredSetting(_settings.TmnCode, "VnPaySettings:TmnCode");
        var hashSecret = ValidateRequiredSetting(_settings.HashSecret, "VnPaySettings:HashSecret");
        var normalizedQuery = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var vnpay = new VnPayLibrary();

        foreach (var (key, value) in queryParams)
        {
            if (string.IsNullOrEmpty(key))
            {
                continue;
            }

            normalizedQuery[key] = value;
            if (key.StartsWith("vnp_", StringComparison.OrdinalIgnoreCase))
            {
                vnpay.AddResponseData(key, value);
            }
        }

        var vnpSecureHash = normalizedQuery.TryGetValue("vnp_SecureHash", out var hash) ? hash : string.Empty;
        var vnpResponseCode = normalizedQuery.TryGetValue("vnp_ResponseCode", out var rsp) ? rsp : string.Empty;
        var vnpTransactionStatus = normalizedQuery.TryGetValue("vnp_TransactionStatus", out var status) ? status : string.Empty;
        var vnpTxnRef = normalizedQuery.TryGetValue("vnp_TxnRef", out var txnRef) ? txnRef : string.Empty;
        var vnpTransactionNo = normalizedQuery.TryGetValue("vnp_TransactionNo", out var txnNo) ? txnNo : string.Empty;
        var vnpOrderInfo = normalizedQuery.TryGetValue("vnp_OrderInfo", out var info) ? info : string.Empty;
        var vnpTmnCode = normalizedQuery.TryGetValue("vnp_TmnCode", out var tmn) ? tmn : string.Empty;
        long.TryParse(normalizedQuery.TryGetValue("vnp_Amount", out var rawAmount) ? rawAmount : null, out var vnpAmount);

        if (!vnpay.ValidateSignature(vnpSecureHash, hashSecret))
        {
            return new PaymentGatewayCallbackResult
            {
                Provider = ProviderName,
                Success = false,
                IsValidSignature = false,
                FailureMessage = "Invalid signature",
                OrderId = vnpTxnRef,
                MerchantCode = vnpTmnCode,
                AmountTimes100 = vnpAmount,
                ResponseCode = vnpResponseCode,
                OrderDescription = vnpOrderInfo
            };
        }

        if (!string.Equals(vnpTmnCode, expectedTmnCode, StringComparison.Ordinal))
        {
            return new PaymentGatewayCallbackResult
            {
                Provider = ProviderName,
                Success = false,
                IsValidSignature = true,
                IsValidMerchant = false,
                FailureMessage = "Invalid TmnCode",
                OrderId = vnpTxnRef,
                MerchantCode = vnpTmnCode,
                AmountTimes100 = vnpAmount,
                ResponseCode = vnpResponseCode,
                OrderDescription = vnpOrderInfo
            };
        }

        var isSuccess = vnpResponseCode == "00" &&
                        (string.IsNullOrEmpty(vnpTransactionStatus) || vnpTransactionStatus == "00");

        return new PaymentGatewayCallbackResult
        {
            Provider = ProviderName,
            Success = isSuccess,
            IsValidSignature = true,
            IsValidMerchant = true,
            OrderId = vnpTxnRef,
            TransactionId = vnpTransactionNo,
            OrderDescription = vnpOrderInfo,
            ResponseCode = vnpResponseCode,
            MerchantCode = vnpTmnCode,
            AmountTimes100 = vnpAmount
        };
    }
}
