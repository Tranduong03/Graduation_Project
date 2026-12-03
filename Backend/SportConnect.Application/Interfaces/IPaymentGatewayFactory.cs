namespace SportConnect.Application.Interfaces;

public interface IPaymentGatewayFactory
{
    IPaymentGateway GetGateway(string provider);
}
