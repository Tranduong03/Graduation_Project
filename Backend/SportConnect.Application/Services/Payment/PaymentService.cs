using SportConnect.Application.DTOs.Payment;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Payment;

public class PaymentService : IPaymentService
{
    private readonly IPaymentGatewayFactory _gatewayFactory;
    private readonly IPaymentOrderHandlerFactory _orderHandlerFactory;

    public PaymentService(
        IPaymentGatewayFactory gatewayFactory,
        IPaymentOrderHandlerFactory orderHandlerFactory)
    {
        _gatewayFactory = gatewayFactory;
        _orderHandlerFactory = orderHandlerFactory;
    }

    public async Task<string> CreatePaymentUrlAsync(
        string provider,
        string serviceType,
        Guid referenceId,
        Guid userId,
        string ipAddress)
    {
        var handler = _orderHandlerFactory.GetHandler(serviceType);
        var request = await handler.ValidateAndBuildRequestAsync(referenceId, userId, ipAddress);
        var gateway = _gatewayFactory.GetGateway(provider);
        return gateway.CreatePaymentUrl(request);
    }

    public async Task<PaymentProcessResult> HandleCallbackAsync(
        string provider,
        IDictionary<string, string> queryParams,
        bool allowCommit,
        string? serviceType = null)
    {
        ArgumentNullException.ThrowIfNull(queryParams);

        var gateway = _gatewayFactory.GetGateway(provider);
        var callback = gateway.ParseAndVerifyCallback(queryParams);
        var orderIdText = callback.OrderId ?? string.Empty;

        if (!callback.IsValidSignature)
        {
            return FailResult("97", "Invalid signature", orderIdText);
        }

        if (!callback.IsValidMerchant)
        {
            return FailResult("97", callback.FailureMessage ?? "Invalid merchant", orderIdText);
        }

        if (!Guid.TryParse(orderIdText, out var referenceId))
        {
            return FailResult("01", "Order not found", orderIdText);
        }

        var resolvedServiceType = !string.IsNullOrWhiteSpace(serviceType)
            ? serviceType
            : callback.ServiceType;

        var handler = await _orderHandlerFactory.ResolveForOrderAsync(referenceId, resolvedServiceType);
        if (handler == null)
        {
            return FailResult("01", "Order not found", referenceId.ToString());
        }

        return await handler.CompleteOrderAsync(
            referenceId,
            callback.AmountTimes100,
            callback.TransactionId,
            callback.Success,
            allowCommit);
    }

    private static PaymentProcessResult FailResult(string rspCode, string message, string orderId) =>
        new()
        {
            RspCode = rspCode,
            Message = message,
            RedirectStatus = "fail",
            OrderId = orderId
        };
}
