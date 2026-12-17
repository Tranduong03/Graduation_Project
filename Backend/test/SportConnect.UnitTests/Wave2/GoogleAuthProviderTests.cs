using System.Net;
using System.Text;
using FluentAssertions;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Services;

namespace SportConnect.UnitTests.Wave2;

public class GoogleAuthProviderTests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
        public List<string?> ObservedBearerTokens { get; } = new();
        public HttpRequestMessage? LastRequest { get; private set; }

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            ObservedBearerTokens.Add(request.Headers.Authorization?.Parameter);
            return Task.FromResult(_responder(request));
        }
    }

    [Fact]
    public async Task VerifyTokenAsync_ParsesGoogleUserInfo_SendsIsolatedBearerTokens_AndHandlesOptionalFields()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"sub":"g-123","email":"user@gmail.com","email_verified":true,"name":"Test User","picture":"https://img/a.png"}""",
                Encoding.UTF8,
                "application/json")
        });
        using var httpClient = new HttpClient(handler);
        var provider = new GoogleAuthProvider(httpClient);

        var info1 = await provider.VerifyTokenAsync("token-one");
        var info2 = await provider.VerifyTokenAsync("token-two");

        provider.ProviderName.Should().Be("Google");
        info1.ProviderKey.Should().Be("g-123");
        info1.Email.Should().Be("user@gmail.com");
        info1.FullName.Should().Be("Test User");
        info1.AvatarUrl.Should().Be("https://img/a.png");

        info2.Email.Should().Be("user@gmail.com");
        handler.ObservedBearerTokens.Should().Equal("token-one", "token-two");
        handler.LastRequest!.RequestUri!.ToString().Should().Be("https://www.googleapis.com/oauth2/v3/userinfo");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{}""", "AUTH_INVALID_GOOGLE_TOKEN")]
    [InlineData(HttpStatusCode.OK, "<html>502 Bad Gateway</html>", "AUTH_INVALID_GOOGLE_TOKEN")]
    [InlineData(HttpStatusCode.OK, "[]", "AUTH_INVALID_GOOGLE_TOKEN")]
    [InlineData(HttpStatusCode.OK, "null", "AUTH_INVALID_GOOGLE_TOKEN")]
    [InlineData(HttpStatusCode.OK, """{"email":123,"sub":true}""", "AUTH_INVALID_GOOGLE_TOKEN")]
    [InlineData(HttpStatusCode.OK, """{"sub":"g-1","email":"u@gmail.com","email_verified":false}""", "AUTH_INVALID_GOOGLE_TOKEN")]
    [InlineData(HttpStatusCode.OK, """{"sub":"g-1","email":"u@gmail.com"}""", "AUTH_INVALID_GOOGLE_TOKEN")]
    [InlineData(HttpStatusCode.OK, """{"sub":"","email":"u@gmail.com","email_verified":true}""", "AUTH_INVALID_GOOGLE_TOKEN")]
    [InlineData(HttpStatusCode.OK, """{"sub":"g-999","name":"No Email","email_verified":true}""", "AUTH_GOOGLE_EMAIL_MISSING")]
    public async Task VerifyTokenAsync_ThrowsExpectedBadRequest_OnMalformedUnverifiedOrMissingPayload(
        HttpStatusCode statusCode,
        string body,
        string expectedErrorCode)
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
        using var client = new HttpClient(handler);
        var provider = new GoogleAuthProvider(client);

        var ex = await Assert.ThrowsAsync<BadRequestException>(() => provider.VerifyTokenAsync("tok"));
        ex.ErrorCode.Should().Be(expectedErrorCode);
    }

    [Fact]
    public async Task VerifyTokenAsync_HandlesBlankInvalidHeaderAndNetworkExceptions_AndLinksGoogleIdOnce()
    {
        using var client1 = new HttpClient(new StubHttpMessageHandler(_ => throw new HttpRequestException("Network down")));
        var provider1 = new GoogleAuthProvider(client1);

        (await Assert.ThrowsAsync<BadRequestException>(() => provider1.VerifyTokenAsync("  "))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidGoogleToken);
        (await Assert.ThrowsAsync<BadRequestException>(() => provider1.VerifyTokenAsync("bad\r\ntoken"))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidGoogleToken);
        (await Assert.ThrowsAsync<BadRequestException>(() => provider1.VerifyTokenAsync("valid-token"))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidGoogleToken);

        using var client2 = new HttpClient(new StubHttpMessageHandler(_ => throw new TaskCanceledException("Timeout")));
        var provider2 = new GoogleAuthProvider(client2);
        (await Assert.ThrowsAsync<BadRequestException>(() => provider2.VerifyTokenAsync("timeout-token"))).ErrorCode.Should().Be(ErrorCodes.AuthInvalidGoogleToken);

        var user = new User { Email = "u@gmail.com", GoogleId = null };
        provider2.ApplyExternalIdentity(user, new ExternalUserInfo("sub-1", "u@gmail.com", "U", ""));
        user.GoogleId.Should().Be("sub-1");

        // Rejects mismatched GoogleId when already linked
        var mismatchEx = Assert.Throws<BadRequestException>(() =>
            provider2.ApplyExternalIdentity(user, new ExternalUserInfo("sub-2", "u@gmail.com", "U", "")));
        mismatchEx.ErrorCode.Should().Be(ErrorCodes.AuthGoogleAccountMismatch);
        user.GoogleId.Should().Be("sub-1");
    }
}
