using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ApiServer.Auth;
using ApiServer.Config;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ApiServer.Tests;

/// <summary>
/// Mints tokens shaped like the ones SpacetimeDB's <c>POST /v1/identity</c> returns, and fakes that host's
/// <c>GET /v1/identity/{identity}/verify</c>: 204 for a token it issued for that identity, 400 for a token it issued
/// for another identity, 401 otherwise.
/// </summary>
public sealed class TestTokens
{
    public const string Identity = "c200a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e";
    public const string OtherIdentity = "c200ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff";
    public const string Host = "http://spacetime.test";

    private readonly Dictionary<string, string> _issued = new();

    public FakeHttpHandler Spacetime { get; }

    public TestTokens()
    {
        Spacetime = new FakeHttpHandler(Verify);
    }

    /// <summary>A token this host issued.</summary>
    public string Create(string identity = Identity)
    {
        var token = Mint(identity);
        _issued[token] = identity;
        return token;
    }

    /// <summary>A well formed token this host did not issue.</summary>
    public static string Mint(string? identity = Identity) =>
        MintRaw(identity == null ? """{"sub":"x","iss":"localhost"}""" : $$"""{"hex_identity":"{{identity}}","sub":"{{Guid.NewGuid()}}","iss":"localhost","aud":["spacetimedb"],"iat":1773517216}""");

    public static string MintRaw(string payloadJson) =>
        $"{Base64Url("""{"typ":"JWT","alg":"ES256"}""")}.{Base64Url(payloadJson)}.{Base64Url(Guid.NewGuid().ToString())}";

    /// <summary>Rewrites the payload of a token, keeping the original header and signature.</summary>
    public static string WithPayloadClaim(string token, string claim, string value)
    {
        var parts = token.Split('.');
        var payload = JsonNode.Parse(Convert.FromBase64String(PadBase64(parts[1])))!.AsObject();
        payload[claim] = value;
        parts[1] = Base64Url(payload.ToJsonString());
        return string.Join('.', parts);
    }

    /// <summary>An unsigned token (<c>alg: none</c>) carrying the given identity.</summary>
    public static string Unsigned(string identity)
    {
        var header = Base64Url(JsonSerializer.Serialize(new { alg = "none", typ = "JWT" }));
        var payload = Base64Url(JsonSerializer.Serialize(new { hex_identity = identity, iss = "localhost", sub = "x", iat = 0 }));
        return $"{header}.{payload}.";
    }

    public AuthTokenValidator CreateValidator(AppSettings? settings = null) =>
        new(Options.Create(settings ?? Settings()), new FakeHttpClientFactory(Spacetime), NullLogger<AuthTokenValidator>.Instance);

    public static AppSettings Settings() => new()
    {
        GlobalModuleUri = Host,
        GlobalModuleName = "bitcraft-global",
        SenderEmailAddress = "no-reply@example.com",
    };

    private HttpResponseMessage Verify(HttpRequestMessage request)
    {
        var segments = request.RequestUri!.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (request.Method != HttpMethod.Get || segments is not ["v1", "identity", _, "verify"])
        {
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        var auth = request.Headers.Authorization;
        if (auth?.Scheme != "Bearer" || auth.Parameter == null || !_issued.TryGetValue(auth.Parameter, out var identity))
        {
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }

        return new HttpResponseMessage(identity == segments[2] ? HttpStatusCode.NoContent : HttpStatusCode.BadRequest);
    }

    private static string Base64Url(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string PadBase64(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        return base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
    }
}

public sealed class FakeHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = new();
    public List<string> Bodies { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        Bodies.Add(request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
        return respond(request);
    }
}

public sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
}
