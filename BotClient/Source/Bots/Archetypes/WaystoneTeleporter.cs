using BitCraft.Spacetime;

namespace BotClient.Bots.Archetypes;

public class WaystoneTeleporter(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId) : BaseBot(globalConnection, regionConnection, entityId)
{
    private const int RuinedWaystoneBuildingDescId = 359099015;

    private static readonly int[] BuildingDescIds = { RuinedWaystoneBuildingDescId };

    #region Private Methods

    private async Task<BuildingState> MoveToNearestWaystoneLoop()
    {
        while (true)
        {
            if (!await BotActions.EatFoodAsync(50, 30, AppSettings.Instance.FoodItemId))
            {
                break;
            }

            var buildingState = await BotActions.MoveToNearestBuildingAsync(BuildingDescIds, 50);
            if (buildingState != null)
            {
                return buildingState;
            }

            await BotActions.WanderAsync(0);
        }

        return null;
    }

    private async Task<bool> TeleportToRandomWaystoneAsync(BuildingState origin)
    {
        var destinations = await regionConnection.Db.BuildingState.RemoteQuery($"WHERE building_description_id = {RuinedWaystoneBuildingDescId} AND entity_id != {origin.EntityId}");
        if (destinations.Length == 0)
        {
            return false ;
        }

        var destination = destinations[Random.Shared.Next(0, destinations.Length)];
        return await BotActions.WaystoneTeleportAsync(origin, destination);
    }

    #endregion

    protected override async Task RunAsync()
    {
        await BotActions.IdleForRandomDurationAsync(30, 60);

        var origin = await MoveToNearestWaystoneLoop();
        if (origin == null || !await TeleportToRandomWaystoneAsync(origin))
        {
            return;
        }
        
        //Disconnect the bot, let reconnect take care of connecting to the new region
        StopUpdateLoop();
    }
}