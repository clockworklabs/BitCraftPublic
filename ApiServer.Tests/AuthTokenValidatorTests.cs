using System.Net;
using ApiServer.Auth;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ApiServer.Tests;

public class AuthTokenValidatorTests
{
    private readonly TestTokens _tokens = new();

    [Fact]
    public async Task VerifiedToken_ReturnsIdentity()
    {
        var token = _tokens.Create();

        Assert.Equal(TestTokens.Identity, await _tokens.CreateValidator().GetVerifiedIdentityAsync(token));

        var request = Assert.Single(_tokens.Spacetime.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"{TestTokens.Host}/v1/identity/{TestTokens.Identity}/verify", request.RequestUri!.ToString());
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        Assert.Equal(token, request.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task TrailingSlashInHostUri_IsHandled()
    {
        var settings = TestTokens.Settings();
        settings.GlobalModuleUri = TestTokens.Host + "/";

        Assert.Equal(TestTokens.Identity, await _tokens.CreateValidator(settings).GetVerifiedIdentityAsync(_tokens.Create()));
        Assert.Equal($"{TestTokens.Host}/v1/identity/{TestTokens.Identity}/verify", Assert.Single(_tokens.Spacetime.Requests).RequestUri!.ToString());
    }

    [Fact]
    public async Task TokenTheHostRejects_IsRejected()
    {
        Assert.Null(await _tokens.CreateValidator().GetVerifiedIdentityAsync(TestTokens.Mint()));
        Assert.Single(_tokens.Spacetime.Requests);
    }

    [Fact]
    public async Task TamperedIdentity_IsRejected()
    {
        var token = TestTokens.WithPayloadClaim(_tokens.Create(), "hex_identity", TestTokens.OtherIdentity);

        Assert.Null(await _tokens.CreateValidator().GetVerifiedIdentityAsync(token));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task AnyResponseButNoContent_IsRejected(HttpStatusCode status)
    {
        var validator = new AuthTokenValidator(
            Options.Create(TestTokens.Settings()),
            new FakeHttpClientFactory(new FakeHttpHandler(_ => new HttpResponseMessage(status))),
            NullLogger<AuthTokenValidator>.Instance);

        Assert.Null(await validator.GetVerifiedIdentityAsync(TestTokens.Mint()));
    }

    [Fact]
    public async Task HostUnreachable_IsRejected()
    {
        var validator = new AuthTokenValidator(
            Options.Create(TestTokens.Settings()),
            new FakeHttpClientFactory(new FakeHttpHandler(_ => throw new HttpRequestException("connection refused"))),
            NullLogger<AuthTokenValidator>.Instance);

        Assert.Null(await validator.GetVerifiedIdentityAsync(TestTokens.Mint()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-jwt")]
    [InlineData("a.b")]
    [InlineData("a.b.c")]
    [InlineData("eyJhbGciOiJFUzI1NiJ9.!!!.signature")]
    [InlineData("a.b.c.d.e.f")]
    public async Task MalformedToken_IsRejectedWithoutAsking(string? token)
    {
        Assert.Null(await _tokens.CreateValidator().GetVerifiedIdentityAsync(token));
        Assert.Empty(_tokens.Spacetime.Requests);
    }

    [Theory]
    [InlineData("""{"sub":"x"}""")]
    [InlineData("""{"hex_identity":"not-hex"}""")]
    [InlineData("""{"hex_identity":"c200"}""")]
    [InlineData("""{"hex_identity":"c200a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e/../../x"}""")]
    [InlineData("""{"hex_identity":42}""")]
    [InlineData("""[]""")]
    public async Task MissingOrMalformedIdentityClaim_IsRejectedWithoutAsking(string payload)
    {
        Assert.Null(await _tokens.CreateValidator().GetVerifiedIdentityAsync(TestTokens.MintRaw(payload)));
        Assert.Empty(_tokens.Spacetime.Requests);
    }
}
