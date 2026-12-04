using System.Net;
using ApiServer.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ApiServer.Tests;

/// <summary>
/// Each endpoint that takes a player auth token must reject one that does not verify, before it looks anything up
/// or acts on the identity. Dependencies the endpoint must not reach are passed as null, so reaching them fails the test.
/// </summary>
public class CallSiteTests
{
    private readonly TestTokens _tokens = new();

    public static TheoryData<string> UnverifiedTokens()
    {
        var tokens = new TestTokens();
        return new TheoryData<string>
        {
            TestTokens.WithPayloadClaim(tokens.Create(), "hex_identity", TestTokens.OtherIdentity),
            TestTokens.Mint(TestTokens.OtherIdentity),
            TestTokens.Unsigned(TestTokens.OtherIdentity),
            "not-a-jwt",
        };
    }

    [Theory]
    [MemberData(nameof(UnverifiedTokens))]
    public async Task StatusCanSignIn_RejectsUnverifiedToken(string token)
    {
        var service = new StatusService(globalModuleService: null!, _tokens.CreateValidator());

        var result = await service.CanSignIn(token, "WindowsPlayer", 1);

        Assert.Equal(StatusCodes.Status401Unauthorized, StatusCode(result));
    }

    [Theory]
    [MemberData(nameof(UnverifiedTokens))]
    public async Task Impersonate_RejectsUnverifiedToken(string token)
    {
        var settings = TestTokens.Settings();
        settings.EnablePostgres = true;
        var service = new AuthenticationService(
            Options.Create(settings),
            NullLogger<AuthenticationService>.Instance,
            spacetimeService: null!,
            globalModuleService: null!,
            _tokens.CreateValidator(settings));

        var result = await service.Impersonate(token, "player@example.com");

        Assert.Equal(StatusCodes.Status401Unauthorized, StatusCode(result));
    }

    [Theory]
    [MemberData(nameof(UnverifiedTokens))]
    public async Task HexitePurchaseStart_RejectsUnverifiedToken(string token)
    {
        var settings = TestTokens.Settings();
        settings.EnablePostgres = true;
        settings.EnableSteamMicrotransactions = true;
        var service = new HexiteExchangeService(
            Options.Create(settings),
            globalModuleService: null!,
            accountIdentifierRepository: null!,
            steamMicrotransactionsRepository: null!,
            steamService: null!,
            accountItemBalancesRepository: null!,
            _tokens.CreateValidator(settings));

        var result = await service.ItemPurchaseStart(token, itemId: 1, language: "english");

        Assert.Equal(StatusCodes.Status400BadRequest, StatusCode(result));
    }

    [Theory]
    [MemberData(nameof(UnverifiedTokens))]
    public async Task SupportPortal_RejectsUnverifiedToken_WithoutCallingHelpshift(string token)
    {
        var (service, handler) = CreateSupportPortal();

        var result = await service.GetUrl(token);

        Assert.Equal(StatusCodes.Status401Unauthorized, StatusCode(result));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task SupportPortal_SignsInTheVerifiedIdentity()
    {
        var (service, handler) = CreateSupportPortal();

        var result = await service.GetUrl(_tokens.Create());

        Assert.Equal(StatusCodes.Status200OK, StatusCode(result));
        Assert.Contains($"uid={TestTokens.Identity}", Assert.Single(handler.Bodies));
    }

    [Fact]
    public async Task SupportPortal_StillServesAnonymousRequests()
    {
        var (service, handler) = CreateSupportPortal();

        var result = await service.GetUrl(null);

        Assert.Equal(StatusCodes.Status200OK, StatusCode(result));
        Assert.DoesNotContain("uid=", Assert.Single(handler.Bodies));
    }

    private (SupportPortalService, FakeHttpHandler) CreateSupportPortal()
    {
        var settings = TestTokens.Settings();
        settings.HelpshiftDomain = "https://helpshift.test";
        settings.HelpshiftApiKey = "test-api-key";
        settings.HelpshiftAppId = "4";
        settings.HelpshiftIdentityVerificationSecret = "test-secret";
        var handler = new FakeHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"url\":\"https://helpshift.test/portal\"}"),
        });
        var service = new SupportPortalService(
            Options.Create(settings),
            new HttpClient(handler),
            NullLogger<SupportPortalService>.Instance,
            _tokens.CreateValidator(settings));
        return (service, handler);
    }

    private static int? StatusCode(IResult result) => result switch
    {
        IStatusCodeHttpResult withStatus => withStatus.StatusCode,
        _ => null,
    };
}
