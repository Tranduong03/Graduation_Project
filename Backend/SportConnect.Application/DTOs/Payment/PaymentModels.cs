namespace SportConnect.Application.DTOs.Payment;

public sealed record PaymentRequest(
    Guid ReferenceId,
    string ServiceType,
    Guid UserId,
    decimal Amount,
    string OrderDescription,
    string IpAddress = "127.0.0.1");

public sealed class PaymentGatewayCallbackResult
{
    public bool Success { get; set; }
    public bool IsValidSignature { get; set; }
    public bool IsValidMerchant { get; set; } = true;
    public string? FailureMessage { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string? ServiceType { get; set; }
    public string OrderId { get; set; } = string.Empty;
    public string TransactionId { get; set; } = string.Empty;
    public string OrderDescription { get; set; } = string.Empty;
    public string ResponseCode { get; set; } = string.Empty;
    public string MerchantCode { get; set; } = string.Empty;
    public long AmountTimes100 { get; set; }
}

public sealed class PaymentProcessResult
{
    public string RspCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string RedirectStatus { get; set; } = "fail";
    public string OrderId { get; set; } = string.Empty;
}
