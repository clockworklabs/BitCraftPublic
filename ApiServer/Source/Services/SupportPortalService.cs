using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ApiServer.Auth;
using ApiServer.Config;
using ApiServer.Services.Persistence;
using Microsoft.Extensions.Options;

namespace ApiServer.Services;

public class SupportPortalService(
    IOptions<AppSettings> appSettings,
    HttpClient httpClient,
    ILogger<SupportPortalService> logger,
    IAuthTokenValidator authTokenValidator,
    AccountIdentifierRepository? accountIdentifierRepository = null)
{
    public async Task<IResult> GetUrl(string? authToken)
    {
        if (string.IsNullOrWhiteSpace(appSettings.Value.HelpshiftDomain) ||
            string.IsNullOrWhiteSpace(appSettings.Value.HelpshiftApiKey) ||
            string.IsNullOrWhiteSpace(appSettings.Value.HelpshiftAppId) ||
            string.IsNullOrWhiteSpace(appSettings.Value.HelpshiftIdentityVerificationSecret))
        {
            logger.LogError("Helpshift configuration is missing");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        string? email = null;
        string? userId = null;
        if (!string.IsNullOrWhiteSpace(authToken))
        {
            userId = await authTokenValidator.GetVerifiedIdentityAsync(authToken);
            if (string.IsNullOrEmpty(userId))
            {
                // Anonymous requests are fine, but a token that does not verify must not be signed into Helpshift.
                return Results.StatusCode(StatusCodes.Status401Unauthorized);
            }

            if (appSettings.Value.EnablePostgres && accountIdentifierRepository != null)
            {
                email = await accountIdentifierRepository.GetEmailByAuthTokenAsync(authToken);
            }
        }

        var form = new Dictionary<string, string>
        {
            { "app_id", appSettings.Value.HelpshiftAppId! }
        };
        if (!string.IsNullOrWhiteSpace(email) || !string.IsNullOrWhiteSpace(userId))
        {
            if (!string.IsNullOrWhiteSpace(email)) { form["email"] = email; }
            if (!string.IsNullOrWhiteSpace(userId)) { form["uid"] = userId; }

            var msg = BuildIdentityMessageForSigning(userId, email);
            form["user_auth_token"] = GenerateUserAuthToken(msg, appSettings.Value.HelpshiftIdentityVerificationSecret!);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, BuildQrCodeUrl(appSettings.Value.HelpshiftDomain!))
        {
            Content = new FormUrlEncodedContent(form)
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        // Helpshift docs expose API key auth; add both common variants for compatibility.
        var basicAuthToken = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{appSettings.Value.HelpshiftApiKey}:"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicAuthToken);
        request.Headers.Add("x-api-key", appSettings.Value.HelpshiftApiKey);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to call Helpshift QR code endpoint");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var errorResponse = await response.Content.ReadAsStringAsync();
                logger.LogError("Helpshift QR code request failed with status {StatusCode}. Response: {Response}", (int)response.StatusCode, errorResponse);
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            var content = await response.Content.ReadAsStringAsync();
            HelpshiftQrCodeResponse? responseBody;
            try
            {
                responseBody = JsonSerializer.Deserialize<HelpshiftQrCodeResponse>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to deserialize Helpshift response");
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            if (string.IsNullOrWhiteSpace(responseBody?.Url))
            {
                logger.LogError("Helpshift response does not contain url. Response: {Response}", content);
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            return Results.Ok(responseBody.Url);
        }
    }

    private static string BuildIdentityMessageForSigning(string? userId, string? email)
    {
        if (string.IsNullOrWhiteSpace(userId) && string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        return $"{userId ?? string.Empty}{email ?? string.Empty}";
    }

    private static string GenerateUserAuthToken(string messageToSign, string secretKey)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
        return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(messageToSign)));
    }

    private static string BuildQrCodeUrl(string domain)
    {
        var cleanedValue = domain.Trim().TrimEnd('/');

        if (cleanedValue.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            cleanedValue.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return $"{cleanedValue}/console/qrcode";
        }

        if (cleanedValue.Contains('/'))
        {
            return $"https://{cleanedValue}/console/qrcode";
        }

        return $"https://api.helpshift.com/v1/{cleanedValue}/console/qrcode";
    }

    private sealed class HelpshiftQrCodeResponse
    {
        public string? Url { get; set; }
    }
}
