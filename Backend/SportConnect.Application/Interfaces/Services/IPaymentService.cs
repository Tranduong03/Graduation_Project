using SportConnect.Application.DTOs.Payment;

namespace SportConnect.Application.Interfaces.Services;

public interface IPaymentService
{
    Task<string> CreatePaymentUrlAsync(string provider, string serviceType, Guid referenceId, Guid userId, string ipAddress);
    Task<PaymentProcessResult> HandleCallbackAsync(string provider, IDictionary<string, string> queryParams, bool allowCommit, string? serviceType = null);
}
