using BitCraft;
using BitCraft.Spacetime;

namespace BotClient.Bots.Archetypes;

public class TownWanderer(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId) : BaseBot(globalConnection, regionConnection, entityId)
{
    //private SmallHexTile TownCenter = new SmallHexTile(new OffsetCoordinates(336, 336, 1)); //7x7 world
    private SmallHexTile TownCenter = new SmallHexTile(new OffsetCoordinates(960, 960, 1)); //20x20 world
    private int WanderRadius = 30;

    #region Private Methods

    private async Task WanderLoop()
    {
        var wanderCount = 0;
        var maxWanderCount = Random.Shared.Next(2, 6);

        while (true)
        {
            await BotActions.EatFoodAsync(50, 30, AppSettings.Instance.FoodItemId);
            await BotActions.WanderAroundDestinationAsync(TownCenter, WanderRadius, 33);
            await BotActions.IdleForRandomDurationAsync(3, 6);

            wanderCount++;
        }
    }

    #endregion

    protected override async Task RunAsync()
    {
        await BotActions.IdleForRandomDurationAsync(3, 6);
        await WanderLoop();
    }
}