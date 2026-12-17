namespace SportConnect.Application.Interfaces.External;

public interface IClientInfoProvider
{
    string GetIpAddress();
    string GetUserAgent();
}
