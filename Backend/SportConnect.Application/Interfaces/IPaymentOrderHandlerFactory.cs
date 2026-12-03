namespace SportConnect.Application.Interfaces;

public interface IPaymentOrderHandlerFactory
{
    IPaymentOrderHandler GetHandler(string serviceType);
    Task<IPaymentOrderHandler?> ResolveForOrderAsync(Guid referenceId, string? serviceType = null);
}
