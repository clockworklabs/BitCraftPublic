using BitCraft;
using BitCraft.Spacetime;

namespace BotClient.Bots.Archetypes;

public class CirclePaver(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId) : BaseBot(globalConnection, regionConnection, entityId)
{
    private readonly PavingTileDesc[] _pavingTileDescs = AppSettings.Instance.CirclePaverActions.Select(x => regionConnection.Db.PavingTileDesc.Id.Find(x)).ToArray();

    #region Private Methods

    private async Task PaveCircleLoop()
    {
        var center = BotActions.Pathfinder.LocalFloatCoordinates.ParentSmallTile;
        var randomRadius = Random.Shared.Next(2, 6);
        var randomPavingTileDesc = _pavingTileDescs[Random.Shared.Next(0, _pavingTileDescs.Length)];

        foreach (var smallHexTile in SmallHexTile.CoordinatesInRadius(center, randomRadius))
        {
            if (!BotActions.CanPaveOnTile(smallHexTile, randomPavingTileDesc))
            {
                continue;
            }
            
            if (!await BotActions.Pathfinder.MoveToDestination(smallHexTile, false) ||
                !await BotActions.EatFoodAsync(50, 30, AppSettings.Instance.FoodItemId))
            {
                continue;
            }

            await BotActions.PaveAsync(smallHexTile, randomPavingTileDesc);
        }
    }

    #endregion

    protected override async Task RunAsync()
    {
        await BotActions.IdleForRandomDurationAsync(3, 6);
        
        if (!await BotActions.WanderAsync(0))
        {
            return;
        }
        
        await PaveCircleLoop();
    }
}