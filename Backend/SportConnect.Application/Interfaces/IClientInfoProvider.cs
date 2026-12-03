namespace SportConnect.Application.Interfaces;

public interface IClientInfoProvider
{
    string GetIpAddress();
    string GetUserAgent();
}
