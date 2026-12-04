using System.Text.Json;
using ApiServer.Config;
using ApiServer.ApiResponses;
using Microsoft.Extensions.Options;

namespace ApiServer.Services;

public class SteamService(IOptions<AppSettings> appSettings, HttpClient httpClient, ILogger<SteamService> logger)
{
    private const string SteamApiUrl = "https://api.steampowered.com";
    private const string AuthTicketIdentity = "BitCraftApiServer";
    private string MicrotransactionsUrl => appSettings.Value.EnableRealSteamPayments ? $"{SteamApiUrl}/ISteamMicroTxn" : $"{SteamApiUrl}/ISteamMicroTxnSandbox";

    public async Task<ulong?> ValidateAuthTicket(string authTicket)
    {
        var response = await httpClient.TryGetAsync($"{SteamApiUrl}/ISteamUserAuth/AuthenticateUserTicket/v1/?key={appSettings.Value.SteamApiKey}&appid={appSettings.Value.SteamAppId}&ticket={authTicket}&identity={AuthTicketIdentity}", logger);
        if (response == null || !response.IsSuccessStatusCode)
        {
            return null;
        }

        var json = await response.Content.ReadAsStringAsync();
        var responseData = JsonSerializer.Deserialize<AuthenticateUserTicketResponse>(json);
        if (responseData == null)
        {
            return null;
        }

        if (responseData.response.error != null)
        {
            logger.LogError("Failed to validate authTicket errorCode: {ErrorCode} error: {ErrorDesc}", responseData.response.error.errorcode, responseData.response.error.errordesc);
            return null;
        }

        if (!ulong.TryParse(responseData.response.@params?.steamid, out var steamId))
        {
            return null;
        }

        return steamId;
    }

    public async Task<bool> HasAppOwnership(ulong steamId)
    {
        var response = await httpClient.TryGetAsync($"{SteamApiUrl}/ISteamUser/CheckAppOwnership/v4/?key={appSettings.Value.SteamApiKey}&steamid={steamId}&appid={appSettings.Value.SteamAppId}", logger);
        if (response == null || !response.IsSuccessStatusCode)
        {
            return false;
        }

        var json = await response.Content.ReadAsStringAsync();
        var responseData = JsonSerializer.Deserialize<CheckAppOwnershipResponse>(json);
        if (responseData == null)
        {
            return false;
        }

        if (responseData.error != null)
        {
            logger.LogError("Failed to validate authTicket errorCode: {ErrorCode} error: {ErrorDesc}", responseData.error.errorcode, responseData.error.errordesc);
            return false;
        }

        if (responseData.appownership == null || !responseData.appownership.ownsapp)
        {
            return false;
        }

        return !appSettings.Value.RequirePermanentAppOwnership || responseData.appownership.permanent;
    }

    public async Task<string?> GetUserCurrency(ulong steamId)
    {
        var response = await httpClient.TryGetAsync($"{MicrotransactionsUrl}/GetUserInfo/v2/?key={appSettings.Value.SteamApiKey}&appid={appSettings.Value.SteamAppId}&steamid={steamId}", logger);
        if (response == null || !response.IsSuccessStatusCode)
        {
            return null;
        }

        var json = await response.Content.ReadAsStringAsync();
        var responseData = JsonSerializer.Deserialize<GetUserInfoResponse>(json);
        if (responseData == null)
        {
            return null;
        }

        if (responseData.response.error != null)
        {
            logger.LogError("Failed to get user info for steamId: {SteamId} errorCode: {ErrorCode} error: {ErrorDesc}", steamId, responseData.response.error.errorcode, responseData.response.error.errordesc);
            return null;
        }

        return responseData.response.@params?.currency;
    }

    public async Task<ulong?> InitMicrotransaction(ulong orderId, ulong steamId, uint itemCount, string language, string currency, uint itemId, short quantity, long amount, string description)
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "key", appSettings.Value.SteamApiKey! },
            { "orderid", orderId.ToString() },
            { "steamid", steamId.ToString() },
            { "appid", appSettings.Value.SteamAppId.ToString() },
            { "itemcount", itemCount.ToString() },
            { "language", language },
            { "currency", "USD" },
            { "itemid[0]", itemId.ToString() },
            { "qty[0]", quantity.ToString() },
            { "amount[0]", amount.ToString() },
            { "description[0]", description },
        });

        var response = await httpClient.TryPostAsync($"{MicrotransactionsUrl}/InitTxn/v3/", form, logger);
        if (response == null || !response.IsSuccessStatusCode)
        {
            return null;
        }

        var json = await response.Content.ReadAsStringAsync();
        var responseData = JsonSerializer.Deserialize<InitTxnResponse>(json);
        if (responseData == null)
        {
            return null;
        }

        if (responseData.response.error != null)
        {
            logger.LogError("Failed to initialize microtransaction with orderId: {OrderId} errorCode: {ErrorCode} error: {ErrorDesc}", orderId, responseData.response.error.errorcode, responseData.response.error.errordesc);
            return null;
        }

        if (!ulong.TryParse(responseData.response.@params?.transid, out var transactionId))
        {
            return null;
        }

        return transactionId;
    }

    public async Task<bool> FinalizeMicrotransaction(ulong orderId)
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "key", appSettings.Value.SteamApiKey! },
            { "orderid", orderId.ToString() },
            { "appid", appSettings.Value.SteamAppId.ToString() }
        });

        var response = await httpClient.TryPostAsync($"{MicrotransactionsUrl}/FinalizeTxn/v2/", form, logger);
        if (response == null || !response.IsSuccessStatusCode)
        {
            return false;
        }

        var json = await response.Content.ReadAsStringAsync();
        var responseData = JsonSerializer.Deserialize<FinalizeTxnResponse>(json);
        if (responseData == null)
        {
            return false;
        }

        if (responseData.response.error != null)
        {
            logger.LogError("Failed to finalize microtransaction with orderId: {OrderId} errorCode: {ErrorCode} error: {ErrorDesc}", orderId, responseData.response.error.errorcode, responseData.response.error.errordesc);
            return false;
        }

        return true;
    }
}