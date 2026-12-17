using SportConnect.Application.DTOs.Payment;

namespace SportConnect.Application.Interfaces.Services;

public interface IPaymentOrderHandler
{
    string ServiceType { get; }
    Task<bool> CanHandleAsync(Guid referenceId);
    Task<PaymentRequest> ValidateAndBuildRequestAsync(Guid referenceId, Guid userId, string ipAddress);
    Task<PaymentProcessResult> CompleteOrderAsync(Guid referenceId, long paidAmountTimes100, string transactionId, bool isSuccess, bool allowCommit);
}
