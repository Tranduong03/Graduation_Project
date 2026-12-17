namespace SportConnect.Application.Interfaces.External;

public interface IPaymentGatewayFactory
{
    IPaymentGateway GetGateway(string provider);
}
