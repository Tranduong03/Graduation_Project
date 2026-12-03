using Microsoft.Extensions.Options;
using SportConnect.Application.Interfaces;
using SportConnect.Application.Options;
using SportConnect.Core.Entities;
using System;
using System.Collections.Generic;

namespace SportConnect.Infrastructure.Services;

public class VnPayService : IVnPayService
{
    private readonly VnPaySettings _settings;

    public VnPayService(IOptions<VnPaySettings> options)
    {
        _settings = options.Value;
    }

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

    public string CreatePaymentUrl(Booking booking, string ipAddress)
    {
        var tmnCode = ValidateRequiredSetting(_settings.TmnCode, "VnPaySettings:TmnCode");
        var hashSecret = ValidateRequiredSetting(_settings.HashSecret, "VnPaySettings:HashSecret");
        var baseUrl = ValidateRequiredSetting(_settings.BaseUrl, "VnPaySettings:BaseUrl");
        var returnUrl = ValidateRequiredSetting(_settings.ReturnUrl, "VnPaySettings:ReturnUrl");

        var vnpay = new VnPayLibrary();
        var amount = (long)Math.Round(booking.TotalPrice * 100, MidpointRounding.AwayFromZero);

        vnpay.AddRequestData("vnp_Version", "2.1.0");
        vnpay.AddRequestData("vnp_Command", "pay");
        vnpay.AddRequestData("vnp_TmnCode", tmnCode);
        vnpay.AddRequestData("vnp_Amount", amount.ToString());
        vnpay.AddRequestData("vnp_CreateDate", GetVietnamNow().ToString("yyyyMMddHHmmss"));
        vnpay.AddRequestData("vnp_CurrCode", "VND");
        vnpay.AddRequestData("vnp_IpAddr", ipAddress);
        vnpay.AddRequestData("vnp_Locale", "vn");
        vnpay.AddRequestData("vnp_OrderInfo", $"Thanh toan dat san SportConnect booking: {booking.Id}");
        vnpay.AddRequestData("vnp_OrderType", "other");
        vnpay.AddRequestData("vnp_ReturnUrl", returnUrl);
        vnpay.AddRequestData("vnp_TxnRef", booking.Id.ToString());

        return vnpay.CreateRequestUrl(baseUrl, hashSecret);
    }

    public VnPayPaymentResponse ExecutePayment(Dictionary<string, string> queryParameters)
    {
        var hashSecret = ValidateRequiredSetting(_settings.HashSecret, "VnPaySettings:HashSecret");
        var vnpay = new VnPayLibrary();

        foreach (var (key, value) in queryParameters)
        {
            if (!string.IsNullOrEmpty(key) && key.StartsWith("vnp_", StringComparison.OrdinalIgnoreCase))
            {
                vnpay.AddResponseData(key, value);
            }
        }

        var vnpSecureHash = queryParameters.GetValueOrDefault("vnp_SecureHash") ?? string.Empty;
        var vnpResponseCode = queryParameters.GetValueOrDefault("vnp_ResponseCode") ?? string.Empty;
        var vnpTransactionStatus = queryParameters.GetValueOrDefault("vnp_TransactionStatus") ?? string.Empty;
        var vnpTxnRef = queryParameters.GetValueOrDefault("vnp_TxnRef") ?? string.Empty;
        var vnpTransactionNo = queryParameters.GetValueOrDefault("vnp_TransactionNo") ?? string.Empty;
        var vnpOrderInfo = queryParameters.GetValueOrDefault("vnp_OrderInfo") ?? string.Empty;
        var vnpTmnCode = queryParameters.GetValueOrDefault("vnp_TmnCode") ?? string.Empty;
        long.TryParse(queryParameters.GetValueOrDefault("vnp_Amount"), out var vnpAmount);

        var checkSignature = vnpay.ValidateSignature(vnpSecureHash, hashSecret);

        if (!checkSignature)
        {
            return new VnPayPaymentResponse
            {
                Success = false,
                IsValidSignature = false,
                OrderId = vnpTxnRef,
                TmnCode = vnpTmnCode,
                Amount = vnpAmount,
                VnPayResponseCode = vnpResponseCode
            };
        }

        var isSuccess = vnpResponseCode == "00" &&
                        (string.IsNullOrEmpty(vnpTransactionStatus) || vnpTransactionStatus == "00");

        return new VnPayPaymentResponse
        {
            Success = isSuccess,
            IsValidSignature = true,
            OrderId = vnpTxnRef,
            TransactionId = vnpTransactionNo,
            OrderDescription = vnpOrderInfo,
            VnPayResponseCode = vnpResponseCode,
            TmnCode = vnpTmnCode,
            Amount = vnpAmount
        };
    }
}
