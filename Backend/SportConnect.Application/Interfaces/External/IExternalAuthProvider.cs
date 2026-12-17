using SportConnect.Application.DTOs.Auth;
using SportConnect.Core.Entities;

namespace SportConnect.Application.Interfaces.External;

public interface IExternalAuthProvider
{
    string ProviderName { get; }
    Task<ExternalUserInfo> VerifyTokenAsync(string token);
    void ApplyExternalIdentity(User user, ExternalUserInfo externalUser);
}
