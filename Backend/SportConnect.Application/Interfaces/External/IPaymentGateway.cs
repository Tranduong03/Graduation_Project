using SportConnect.Application.DTOs.Payment;

namespace SportConnect.Application.Interfaces.External;

public interface IPaymentGateway
{
    string ProviderName { get; }
    string CreatePaymentUrl(PaymentRequest request);
    PaymentGatewayCallbackResult ParseAndVerifyCallback(IDictionary<string, string> queryParams);
}
