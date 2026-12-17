using System.Net.Http.Headers;
using System.Text.Json;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Application.Interfaces.External;

namespace SportConnect.Infrastructure.Services;

public class GoogleAuthProvider : IExternalAuthProvider
{
    private const string UserInfoEndpoint = "https://www.googleapis.com/oauth2/v3/userinfo";
    private readonly HttpClient _httpClient;

    public GoogleAuthProvider(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public string ProviderName => "Google";

    public async Task<ExternalUserInfo> VerifyTokenAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new BadRequestException("Invalid Google token.", ErrorCodes.AuthInvalidGoogleToken);
        }

        string content;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, UserInfoEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                throw new BadRequestException("Invalid Google token.", ErrorCodes.AuthInvalidGoogleToken);
            }

            content = await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex) when (ex is FormatException or HttpRequestException or TaskCanceledException)
        {
            throw new BadRequestException("Invalid Google token.", ErrorCodes.AuthInvalidGoogleToken);
        }

        JsonElement payload;
        try
        {
            payload = JsonSerializer.Deserialize<JsonElement>(content);
        }
        catch (JsonException)
        {
            throw new BadRequestException("Invalid Google token.", ErrorCodes.AuthInvalidGoogleToken);
        }

        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new BadRequestException("Invalid Google token.", ErrorCodes.AuthInvalidGoogleToken);
        }

        if (!payload.TryGetProperty("email_verified", out var verifiedProp) ||
            verifiedProp.ValueKind != JsonValueKind.True)
        {
            throw new BadRequestException("Invalid Google token.", ErrorCodes.AuthInvalidGoogleToken);
        }

        var email = GetOptionalString(payload, "email");
        var name = GetOptionalString(payload, "name") ?? string.Empty;
        var picture = GetOptionalString(payload, "picture") ?? string.Empty;
        var googleId = GetOptionalString(payload, "sub");

        if (string.IsNullOrWhiteSpace(googleId))
        {
            throw new BadRequestException("Invalid Google token.", ErrorCodes.AuthInvalidGoogleToken);
        }

        if (string.IsNullOrEmpty(email))
        {
            throw new BadRequestException("Google token did not contain an email.", ErrorCodes.AuthGoogleEmailMissing);
        }

        return new ExternalUserInfo(googleId, email, name, picture);
    }

    public void ApplyExternalIdentity(User user, ExternalUserInfo externalUser)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(externalUser);

        if (string.IsNullOrWhiteSpace(externalUser.ProviderKey))
        {
            throw new BadRequestException("Invalid Google token.", ErrorCodes.AuthInvalidGoogleToken);
        }

        if (!string.IsNullOrEmpty(user.GoogleId))
        {
            if (!string.Equals(user.GoogleId, externalUser.ProviderKey, StringComparison.Ordinal))
            {
                throw new BadRequestException(
                    "Tài khoản này đã được liên kết với một tài khoản Google khác.",
                    ErrorCodes.AuthGoogleAccountMismatch);
            }
            return;
        }

        user.GoogleId = externalUser.ProviderKey;
    }

    private static string? GetOptionalString(JsonElement obj, string propertyName) =>
        obj.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
}
