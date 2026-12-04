using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ApiServer.Config;
using Microsoft.Extensions.Options;

namespace ApiServer.Auth;

/// <summary>
/// Turns a player auth token into the SpacetimeDB identity it was issued for.
/// </summary>
public interface IAuthTokenValidator
{
    /// <summary>
    /// Returns the token's <c>hex_identity</c> claim if, and only if, the token verifies.
    /// Returns null for a missing, malformed, forged, expired or otherwise unverifiable token.
    /// </summary>
    Task<string?> GetVerifiedIdentityAsync(string? authToken, CancellationToken cancellationToken = default);
}

/// <summary>
/// Asks the SpacetimeDB host behind <see cref="AppSettings.GlobalModuleUri"/>, which mints player tokens, to verify
/// them: <c>GET /v1/identity/{identity}/verify</c> with the token as a bearer token returns 204 only if the token
/// validates and is for that identity.
/// </summary>
public sealed partial class AuthTokenValidator(
    IOptions<AppSettings> appSettings,
    IHttpClientFactory httpClientFactory,
    ILogger<AuthTokenValidator> logger) : IAuthTokenValidator
{
    public const string IdentityClaim = "hex_identity";

    public async Task<string?> GetVerifiedIdentityAsync(string? authToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(authToken))
        {
            return null;
        }

        var identity = ReadIdentityClaim(authToken);
        if (identity == null || !HexIdentityRegex().IsMatch(identity))
        {
            logger.LogInformation("Rejected auth token: malformed token or {Claim} claim", IdentityClaim);
            return null;
        }

        var uri = $"{appSettings.Value.GlobalModuleUri!.TrimEnd('/')}/v1/identity/{identity}/verify";
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);

        try
        {
            using var httpClient = httpClientFactory.CreateClient(nameof(AuthTokenValidator));
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                return identity;
            }

            if ((int)response.StatusCode >= 500)
            {
                logger.LogError("Auth token verification failed: HTTP {StatusCode}", (int)response.StatusCode);
            }
            else
            {
                logger.LogInformation("Rejected auth token: HTTP {StatusCode}", (int)response.StatusCode);
            }

            return null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Auth token verification request failed");
            return null;
        }
    }

    private static string? ReadIdentityClaim(string authToken)
    {
        var parts = authToken.Split('.');
        if (parts.Length != 3)
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(DecodeBase64Url(parts[1]));
            return doc.RootElement.ValueKind == JsonValueKind.Object &&
                   doc.RootElement.TryGetProperty(IdentityClaim, out var identity) &&
                   identity.ValueKind == JsonValueKind.String
                ? identity.GetString()
                : null;
        }
        catch (Exception e) when (e is FormatException or JsonException)
        {
            return null;
        }
    }

    private static byte[] DecodeBase64Url(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        base64 += (base64.Length % 4) switch
        {
            2 => "==",
            3 => "=",
            0 => "",
            _ => throw new FormatException(),
        };
        return Convert.FromBase64String(base64);
    }

    [GeneratedRegex("^[0-9a-fA-F]{64}$")]
    private static partial Regex HexIdentityRegex();
}
