using SportConnect.Core.Constants;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.Infrastructure.Services;

public class PaymentGatewayFactory : IPaymentGatewayFactory
{
    private readonly Dictionary<string, IPaymentGateway> _gateways;

    public PaymentGatewayFactory(IEnumerable<IPaymentGateway> gateways)
    {
        _gateways = new Dictionary<string, IPaymentGateway>(StringComparer.OrdinalIgnoreCase);
        foreach (var gateway in gateways)
        {
            _gateways[gateway.ProviderName] = gateway;
        }
    }

    public IPaymentGateway GetGateway(string provider)
    {
        if (!string.IsNullOrWhiteSpace(provider) &&
            _gateways.TryGetValue(provider, out var gateway))
        {
            return gateway;
        }

        throw new BadRequestException(
            $"Unsupported payment provider: {provider}",
            ErrorCodes.PaymentUnsupportedProvider,
            provider);
    }
}
