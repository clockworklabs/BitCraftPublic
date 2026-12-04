using BitCraft.Spacetime;

namespace BotClient.Bots.Archetypes;

public class Wanderer(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId) : BaseBot(globalConnection, regionConnection, entityId)
{
    #region Private Methods

    private async Task WanderLoop()
    {
        var wanderCount = 0;
        var maxWanderCount = Random.Shared.Next(2, 6);

        Logger.Verbose(entityId, $"Going to wander {maxWanderCount} times");

        while (wanderCount < maxWanderCount)
        {
            if (!await BotActions.EatFoodAsync(50, 30, AppSettings.Instance.FoodItemId) ||
                !await BotActions.WanderAsync(33))
            {
                break;
            }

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