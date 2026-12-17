namespace SportConnect.Application.Interfaces.Services;

public interface IPaymentOrderHandlerFactory
{
    IPaymentOrderHandler GetHandler(string serviceType);
    Task<IPaymentOrderHandler?> ResolveForOrderAsync(Guid referenceId, string? serviceType = null);
}
