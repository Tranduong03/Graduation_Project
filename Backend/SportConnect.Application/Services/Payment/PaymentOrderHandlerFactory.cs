using SportConnect.Core.Constants;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Payment;

public class PaymentOrderHandlerFactory : IPaymentOrderHandlerFactory
{
    private readonly IReadOnlyList<IPaymentOrderHandler> _handlers;
    private readonly Dictionary<string, IPaymentOrderHandler> _handlersByType;

    public PaymentOrderHandlerFactory(IEnumerable<IPaymentOrderHandler> handlers)
    {
        _handlers = handlers.ToList();
        _handlersByType = new Dictionary<string, IPaymentOrderHandler>(StringComparer.OrdinalIgnoreCase);
        foreach (var handler in _handlers)
        {
            _handlersByType[handler.ServiceType] = handler;
        }
    }

    public IPaymentOrderHandler GetHandler(string serviceType)
    {
        if (!string.IsNullOrWhiteSpace(serviceType) &&
            _handlersByType.TryGetValue(serviceType, out var handler))
        {
            return handler;
        }

        throw new BadRequestException(
            $"Unsupported payment service type: {serviceType}",
            ErrorCodes.PaymentUnsupportedServiceType,
            serviceType);
    }

    public async Task<IPaymentOrderHandler?> ResolveForOrderAsync(Guid referenceId, string? serviceType = null)
    {
        if (!string.IsNullOrWhiteSpace(serviceType))
        {
            return _handlersByType.TryGetValue(serviceType, out var matchedHandler) ? matchedHandler : null;
        }

        foreach (var handler in _handlers)
        {
            if (await handler.CanHandleAsync(referenceId))
            {
                return handler;
            }
        }

        return null;
    }
}
