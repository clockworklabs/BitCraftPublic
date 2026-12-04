using System.Data;
using ApiServer.Config;
using ApiServer.Services.Persistence;
using BitCraft.Global;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ApiServer.Services;

public class PremiumPurchaseService(
    IOptions<AppSettings> appSettings,
    ILogger<PremiumPurchaseService> logger,
    HttpClient httpClient,
    GlobalModuleService globalModuleService,
    NpgsqlDataSource dataSource,
    AccountIdentifierRepository accountIdentifierRepository,
    AccountItemBalancesRepository accountItemBalancesRepository,
    AccountItemDescriptionsRepository accountItemDescriptionsRepository,
    StagedPremiumPurchasesRepository stagedPremiumPurchasesRepository) : BackgroundService
{
    private readonly ReducerAwaiter<ulong> _adminMarkPremiumPurchaseProcessedAwaiter = new(logger);
    private DateTime? _lastSentAlertTimestamp;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        //Skip the initial subscription Insert events
        globalModuleService.SubscriptionApplied += GlobalModuleService_OnSubscriptionApplied;

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            await ProcessStagedPremiumPurchases();
        }
    }

    private async void GlobalModuleService_OnSubscriptionApplied()
    {
        try
        {
            globalModuleService.Connection.Db.PremiumItemDesc.OnInsert += PremiumItemDesc_OnInsert;
            globalModuleService.Connection.Db.PremiumItemDesc.OnUpdate += PremiumItemDesc_OnUpdate;
            globalModuleService.Connection.Db.PremiumPurchaseState.OnInsert += PremiumPurchaseState_OnInsert;
            globalModuleService.Connection.Reducers.OnAdminMarkPremiumPurchaseProcessed += (ctx, id) => _adminMarkPremiumPurchaseProcessedAwaiter.OnEvent(id, ctx.IsSuccessful(logger));

            await EnsureAccountItemDescriptionsForPremiumItems();
            await ProcessStagedPremiumPurchases();
            foreach (var row in globalModuleService.Connection.Db.PremiumPurchaseState.Iter().Where(x => !x.Processed))
            {
                await ProcessPremiumPurchase(row, true);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Error during initial subscription");
        }
    }

    private async Task EnsureAccountItemDescriptionsForPremiumItems()
    {
        await using var conn = await dataSource.OpenConnectionAsync();
        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            var nextAccountItemDescriptionId = (await accountItemDescriptionsRepository.GetMaxId(transaction) ?? 0) + 1;

            foreach (var premiumPurchaseDesc in globalModuleService.Connection.Db.PremiumItemDesc.Iter().OrderBy(x => x.Id))
            {
                foreach (var collectibleDescId in premiumPurchaseDesc.CollectibleIds)
                {
                    if (await InsertAccountItemDescriptionForPremiumItem(premiumPurchaseDesc, collectibleDescId, transaction, nextAccountItemDescriptionId))
                    {
                        nextAccountItemDescriptionId++;
                    }
                }
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async void PremiumItemDesc_OnInsert(EventContext context, PremiumItemDesc row)
    {
        try
        {
            await EnsureAccountItemDescriptionsForPremiumItem(row);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to ensure account_item_descriptions for PremiumItemDesc {PremiumItemDescId}", row.Id);
        }
    }
    
    private async void PremiumItemDesc_OnUpdate(EventContext context, PremiumItemDesc oldRow, PremiumItemDesc newRow)
    {
        try
        {
            await EnsureAccountItemDescriptionsForPremiumItem(newRow);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to ensure account_item_descriptions for updated PremiumItemDesc {PremiumItemDescId}", newRow.Id);
        }
    }

    private async Task EnsureAccountItemDescriptionsForPremiumItem(PremiumItemDesc row)
    {
        await using var conn = await dataSource.OpenConnectionAsync();
        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            var nextAccountItemDescriptionId = (await accountItemDescriptionsRepository.GetMaxId(transaction) ?? 0) + 1;

            foreach (var collectibleDescId in row.CollectibleIds)
            {
                if (await InsertAccountItemDescriptionForPremiumItem(row, collectibleDescId, transaction, nextAccountItemDescriptionId))
                {
                    nextAccountItemDescriptionId++;
                }
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<bool> InsertAccountItemDescriptionForPremiumItem(PremiumItemDesc premiumItemDesc, int collectibleDescId, IDbTransaction transaction, int nextAccountItemDescriptionId)
    {
        var collectibleDesc = globalModuleService.Connection.Db.CollectibleDesc.Id.Find(collectibleDescId);
        if (collectibleDesc == null)
        {
            logger.LogError("Failed to insert account_item_descriptions row because CollectibleDesc {CollectibleDescId} was not found", collectibleDescId);
            return false;
        }

        var inserted = await accountItemDescriptionsRepository.InsertIfMissingAsync(nextAccountItemDescriptionId, collectibleDescId, collectibleDesc.Name, "In-Game Collectible", "Collectible", transaction);
        if (inserted)
        {
            logger.LogInformation("Inserted account_item_descriptions row with id {Id} for collectible {CollectibleDescId} from PremiumItemDesc {PremiumItemDescId}", nextAccountItemDescriptionId, collectibleDescId, premiumItemDesc.Id);
        }

        return inserted;
    }

    private async Task ProcessStagedPremiumPurchases()
    {
        foreach (var entityId in await stagedPremiumPurchasesRepository.GetAll())
        {
            var premiumPurchaseState = globalModuleService.Connection.Db.PremiumPurchaseState.EntityId.Find(entityId);
            if (premiumPurchaseState == null)
            {
                logger.LogError("Failed to get PremiumPurchaseState for EntityId {EntityId}", entityId);
                continue;
            }

            if (premiumPurchaseState.Processed)
            {
                await ProcessStagedPremiumPurchase(premiumPurchaseState);
                continue;
            }

            await ProcessPremiumPurchase(premiumPurchaseState, false);
        }
    }

    private async void PremiumPurchaseState_OnInsert(EventContext context, PremiumPurchaseState row)
    {
        try
        {
            if (!row.Processed)
            {
                await ProcessPremiumPurchase(row, true);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to process Premium Purchase for EntityId {EntityId}", row.EntityId);
        }
    }

    private async Task ProcessPremiumPurchase(PremiumPurchaseState row, bool stageRow)
    {
        if (stageRow)
        {
            await stagedPremiumPurchasesRepository.InsertAsync(row.EntityId);
        }

        if (row.CollectibleDescIds != null)
        {
            foreach (var collectibleDescId in row.CollectibleDescIds)
            {
                var itemId = await accountItemDescriptionsRepository.GetItemId(collectibleDescId);
                if (!itemId.HasValue)
                {
                    logger.LogError("Failed to process Premium Purchase for CollectibleDescId {CollectibleDescId}", collectibleDescId);
                    await SendMissingAccountItemDescriptionAlert(row.EntityId, collectibleDescId);
                    return;
                }
            }
        }

        globalModuleService.Connection.Reducers.AdminMarkPremiumPurchaseProcessed(row.EntityId);
        if (await _adminMarkPremiumPurchaseProcessedAwaiter.AwaitAsync(row.EntityId))
        {
            await ProcessStagedPremiumPurchase(row);
        }
    }

    private async Task ProcessStagedPremiumPurchase(PremiumPurchaseState row)
    {
        await using var conn = await dataSource.OpenConnectionAsync();
        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            var hubAccountId = await accountIdentifierRepository.GetHubAccountId(row.Identity.ToString().ToLower(), transaction);
            if (!hubAccountId.HasValue)
            {
                logger.LogError("Failed to process Premium Purchase for Identity {Identity}", row.Identity.ToString());
                return;
            }

            if (row.CollectibleDescIds != null)
            {
                foreach (var collectibleDescId in row.CollectibleDescIds)
                {
                    var itemId = await accountItemDescriptionsRepository.GetItemId(collectibleDescId, transaction);
                    if (!itemId.HasValue)
                    {
                        logger.LogError("Failed to process Premium Purchase for CollectibleDescId {CollectibleDescId}", collectibleDescId);
                        await SendMissingAccountItemDescriptionAlert(row.EntityId, collectibleDescId);
                        return;
                    }

                    await accountItemBalancesRepository.IncrementBalanceAsync(hubAccountId.Value, itemId.Value, (int)row.Quantity, transaction);
                }
            }

            await accountItemBalancesRepository.DecrementBalanceAsync(hubAccountId.Value, appSettings.Value.HexiteShardsItemId, (int)row.Price, transaction);
            await stagedPremiumPurchasesRepository.DeleteAsync(row.EntityId, transaction);
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task SendMissingAccountItemDescriptionAlert(ulong premiumPurchaseEntityId, int collectibleDescId)
    {
        if (string.IsNullOrEmpty(appSettings.Value.DiscordAlertWebhook) || (_lastSentAlertTimestamp.HasValue && DateTime.Now - _lastSentAlertTimestamp.Value < TimeSpan.FromMinutes(10)))
        {
            return;
        }

        _lastSentAlertTimestamp = DateTime.Now;

        var payload = new
        {
            username = $"API Server Webhook - {appSettings.Value.GlobalModuleUri}",
            content = $"<@&771093749673099304> Failed to process premium purchase {premiumPurchaseEntityId}, unable to find collectible {collectibleDescId} in account_item_descriptions table",
            allowed_mentions = new { roles = new[] { "771093749673099304" } }
        };

        await httpClient.PostAsJsonAsync(appSettings.Value.DiscordAlertWebhook, payload);
    }
}
