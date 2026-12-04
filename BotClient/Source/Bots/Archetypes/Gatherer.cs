using BitCraft.Spacetime;

namespace BotClient.Bots.Archetypes;

public class Gatherer(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId) : BaseBot(globalConnection, regionConnection, entityId)
{
    #region Private Methods

    private IEnumerable<int> GetRequiredToolItemIds(ExtractionRecipeDesc extractionRecipeDesc) => extractionRecipeDesc.ToolRequirements
        .Select(toolRequirement => regionConnection.Db.ToolDesc
                    .Iter()
                    .First(x => x.ToolType == toolRequirement.ToolType && x.Level == toolRequirement.Level)
                    .ItemId);

    private async Task ExtractLoop(ResourceState resourceState, ExtractionRecipeDesc extractionRecipeDesc, IEnumerable<int> toolItemIds)
    {
        while (resourceState != null)
        {
            if (!await BotActions.EquipToolsAsync(toolItemIds) ||
                !await BotActions.EatFoodAsync(50, 30, AppSettings.Instance.FoodItemId) ||
                !await BotActions.ExtractAsync(resourceState, extractionRecipeDesc))
            {
                break;
            }
            
            resourceState = regionConnection.Db.ResourceState.EntityId.Find(resourceState.EntityId);
        }
    }

    #endregion

    protected override async Task RunAsync()
    {
        await BotActions.IdleForRandomDurationAsync(3, 6);
        
        var resourceState = await BotActions.MoveToNearestResourceAsync(AppSettings.Instance.GathererActions);
        if (resourceState == null)
        {
            await BotActions.WanderAsync(0);
            return;
        }

        var extractionRecipeDesc = regionConnection.Db.ExtractionRecipeDesc.ResourceId.Filter(resourceState.ResourceId).First();
        var requiredToolItemIds = GetRequiredToolItemIds(extractionRecipeDesc).ToArray();

        await ExtractLoop(resourceState, extractionRecipeDesc, requiredToolItemIds);
        await BotActions.ClearInventoryAsync(20);
    }
}