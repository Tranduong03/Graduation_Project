namespace SportConnect.Application.DTOs.Auth;

public sealed record ExternalUserInfo(
    string ProviderKey,
    string Email,
    string FullName,
    string AvatarUrl);
