using ApiServer.Services.Persistence;
using BitCraft.Global;

namespace ApiServer.Services;

public class GrantHubItemsService(GlobalModuleService globalModuleService, AccountItemBalancesRepository accountItemBalancesRepository, ILogger<GlobalModuleService> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        //Skip the initial subscription Insert events
        globalModuleService.SubscriptionApplied += () =>
        {
            globalModuleService.Connection.Db.SignedInPlayerState.OnInsert += SignedInPlayerState_OnInsert;
        };

        return Task.CompletedTask;
    }

    private async void SignedInPlayerState_OnInsert(EventContext context, SignedInPlayerState row)
    {
        try
        {
            var userState = globalModuleService.Connection.Db.UserState.EntityId.Find(row.EntityId);
            if (userState == null)
            {
                logger.LogError("Failed to get UserState for EntityId {EntityId}", row.EntityId);
                return;
            }

            foreach (var (hubItemType, itemId, balance) in await accountItemBalancesRepository.GetSyncableBalancesAsync(userState.Identity.ToString().ToLower()))
            {
                globalModuleService.Connection.Reducers.AdminUpdateGrantedHubItemState(userState.Identity, Enum.Parse<HubItemType>(hubItemType), itemId, (uint)Math.Clamp(balance, 0, int.MaxValue));
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to grant hub items for EntityId {EntityId}", row.EntityId);
        }
    }
}