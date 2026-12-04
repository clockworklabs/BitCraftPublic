using ApiServer.Auth;
using ApiServer.Config;
using ApiServer.Services.Persistence;
using Microsoft.Extensions.Options;
using SpacetimeDB;

namespace ApiServer.Services;

public class HexiteExchangeService(
    IOptions<AppSettings> appSettings,
    GlobalModuleService globalModuleService,
    AccountIdentifierRepository accountIdentifierRepository,
    SteamMicrotransactionsRepository steamMicrotransactionsRepository,
    SteamService steamService,
    AccountItemBalancesRepository accountItemBalancesRepository,
    IAuthTokenValidator authTokenValidator)
{
    public async Task<IResult> ItemPurchaseStart(string authToken, int itemId, string language)
    {
        if (!appSettings.Value.EnablePostgres || !appSettings.Value.EnableSteamMicrotransactions)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (string.IsNullOrWhiteSpace(authToken))
        {
            return Results.BadRequest($"The '{nameof(authToken)}' parameter cannot be empty");
        }

        if (string.IsNullOrWhiteSpace(language))
        {
            return Results.BadRequest($"The '{nameof(language)}' parameter cannot be empty");
        }

        var identity = await authTokenValidator.GetVerifiedIdentityAsync(authToken);
        if (string.IsNullOrEmpty(identity))
        {
            return Results.BadRequest("Invalid authToken");
        }

        var steamId = await accountIdentifierRepository.GetSteamIdAsync(identity);
        if (!steamId.HasValue)
        {
            return Results.BadRequest("Invalid authToken");
        }

        var hexiteExchangeEntry = globalModuleService.Connection.Db.HexiteExchangeEntryDesc.Id.Find(itemId);
        if (hexiteExchangeEntry == null)
        {
            return Results.BadRequest("Invalid itemId");
        }

        var currency = await steamService.GetUserCurrency(steamId.Value);
        if (string.IsNullOrEmpty(currency))
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var orderId = await steamMicrotransactionsRepository.InsertAsync(steamId.Value, hexiteExchangeEntry.Id);
        var transactionId = await steamService.InitMicrotransaction(
            orderId,
            steamId.Value,
            1,
            language,
            currency,
            (uint)hexiteExchangeEntry.Id,
            1,
            (long)(hexiteExchangeEntry.Price * 100),
            $"{hexiteExchangeEntry.ShardAmount} {hexiteExchangeEntry.Name}");

        if (!transactionId.HasValue)
        {
            await steamMicrotransactionsRepository.UpdateAsync(orderId, MicrotransactionStatus.InitializeError);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        await steamMicrotransactionsRepository.UpdateAsync(orderId, transactionId.Value, MicrotransactionStatus.Initialized);

        return Results.Ok();
    }

    public async Task<IResult> ItemPurchaseFinish(ulong orderId, bool hasAuthorized)
    {
        if (!appSettings.Value.EnablePostgres || !appSettings.Value.EnableSteamMicrotransactions)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var status = await steamMicrotransactionsRepository.GetStatusAsync(orderId);
        if (status is not MicrotransactionStatus.Initialized)
        {
            return Results.BadRequest("Invalid orderId");
        }

        if (!hasAuthorized)
        {
            await steamMicrotransactionsRepository.UpdateAsync(orderId, MicrotransactionStatus.Cancelled);
            return Results.Ok();
        }

        if (!await steamService.FinalizeMicrotransaction(orderId))
        {
            await steamMicrotransactionsRepository.UpdateAsync(orderId, MicrotransactionStatus.FinalizeError);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var (steamId, itemId) = await steamMicrotransactionsRepository.GetSteamIdAndItemIdAsync(orderId);
        if (steamId == 0 || itemId == 0)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var hexiteExchangeEntry = globalModuleService.Connection.Db.HexiteExchangeEntryDesc.Id.Find(itemId);
        if (hexiteExchangeEntry == null)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var (hubAccountId, identity, _) = await accountIdentifierRepository.GetHubAccountIdAndIdentityAndAuthToken(steamId);
        if (!hubAccountId.HasValue || string.IsNullOrEmpty(identity))
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var newBalance = await accountItemBalancesRepository.IncrementBalanceAsync(hubAccountId.Value, appSettings.Value.HexiteShardsItemId, (int)hexiteExchangeEntry.ShardAmount);
        newBalance = Math.Max(0, newBalance);
        await steamMicrotransactionsRepository.UpdateAsync(orderId, MicrotransactionStatus.Finalized);
        globalModuleService.Connection.Reducers.AdminUpdateGrantedHubItemState(Identity.FromHexString(identity), BitCraft.Global.HubItemType.HexiteShards, 0, (uint)newBalance);

        return Results.Ok();
    }
}