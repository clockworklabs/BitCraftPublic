using BitCraft.Spacetime;

namespace BotClient.Bots.Archetypes;

public class Crafter(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId) : BaseBot(globalConnection, regionConnection, entityId)
{
    private readonly CraftingRecipeDesc[] _craftingRecipeDescs = GetCraftingRecipeDescs(regionConnection, AppSettings.Instance.CrafterActions).ToArray();

    #region Private Methods

    private static IEnumerable<CraftingRecipeDesc> GetCraftingRecipeDescs(DbConnection regionConnection, IEnumerable<int> craftingRecipeDescIds) => craftingRecipeDescIds
        .Select(x => regionConnection.Db.CraftingRecipeDesc.Id.Find(x));

    private IEnumerable<int> GetBuildingDescIds(CraftingRecipeDesc craftingRecipeDesc)
    {
        return regionConnection.Db.BuildingDesc.Iter()
            .Where(buildingDesc => buildingDesc.Functions.Any(buildingFunction => buildingFunction.FunctionType == craftingRecipeDesc.BuildingRequirement.BuildingType &&
                                                                                  buildingFunction.Level >= craftingRecipeDesc.BuildingRequirement.Tier))
            .Select(buildingDesc => buildingDesc.Id);
    }

    private IEnumerable<int> GetRequiredToolItemIds(CraftingRecipeDesc craftingRecipeDesc) => craftingRecipeDesc.ToolRequirements
        .Select(toolRequirement => regionConnection.Db.ToolDesc
                    .Iter()
                    .First(x => x.ToolType == toolRequirement.ToolType && x.Level == toolRequirement.Level)
                    .ItemId);

    private async Task CraftLoop()
    {
        while (true)
        {
            var existingCraft = regionConnection.Db.ProgressiveActionState.OwnerEntityId.Filter(entityId).FirstOrDefault();
            if (existingCraft == null)
            {
                if (!await CraftStart())
                {
                    break;
                }

                continue;
            }

            var existingCraftingRecipeDesc = regionConnection.Db.CraftingRecipeDesc.Id.Find(existingCraft.RecipeId);
            var requiredEffort = existingCraftingRecipeDesc.ActionsRequired * existingCraft.CraftCount;

            if (existingCraft.Progress < requiredEffort)
            {
                if (!await CraftContinue(existingCraft, existingCraftingRecipeDesc))
                {
                    break;
                }

                continue;
            }

            await CraftCollect(existingCraft.BuildingEntityId);
            break;
        }
    }

    private async Task<bool> CraftStart()
    {
        var randomCraftingRecipeDesc = _craftingRecipeDescs[Random.Shared.Next(0, _craftingRecipeDescs.Length)];
        var buildingDescIds = GetBuildingDescIds(randomCraftingRecipeDesc).ToArray();

        var buildingState = await BotActions.MoveToNearestBuildingAsync(buildingDescIds, 50);
        if (buildingState == null)
        {
            await BotActions.WanderAsync(0);
            return false;
        }

        if (!await BotActions.EquipToolsAsync(GetRequiredToolItemIds(randomCraftingRecipeDesc)) ||
            !await BotActions.EatFoodAsync(50, 30, AppSettings.Instance.FoodItemId))
        {
            return false;
        }

        var craftCount = GetRandomCraftCount(randomCraftingRecipeDesc, 3, 10);
        var itemStacks = randomCraftingRecipeDesc.ConsumedItemStacks.Select(x => new ItemStack(x.ItemId, x.Quantity * craftCount, x.ItemType, null)).ToArray();
        if (!await BotActions.CheatItemsAsync(itemStacks))
        {
            return false;
        }

        return await BotActions.CraftStartAsync(buildingState, randomCraftingRecipeDesc, craftCount);
    }

    private async Task<bool> CraftContinue(ProgressiveActionState progressiveActionState, CraftingRecipeDesc craftingRecipeDesc)
    {
        if (!await BotActions.EquipToolsAsync(GetRequiredToolItemIds(craftingRecipeDesc)) ||
            !await BotActions.EatFoodAsync(50, 30, AppSettings.Instance.FoodItemId))
        {
            return false;
        }

        if (craftingRecipeDesc == null || progressiveActionState == null)
        {
            return false;
        }

        return await BotActions.CraftContinueAsync(craftingRecipeDesc, progressiveActionState);
    }

    private async Task CraftCollect(ulong buildingEntityId)
    {
        if (!await BotActions.ClearInventoryAsync(15))
        {
            return;
        }

        await BotActions.CraftCollectAllAsync(buildingEntityId);
    }

    private static int GetRandomCraftCount(CraftingRecipeDesc craftingRecipeDesc, int min, int max) => craftingRecipeDesc.ConsumedItemStacks.Any(x => x.ItemType == ItemType.Cargo) ? 1 : Random.Shared.Next(min, max + 1);

    #endregion

    protected override async Task RunAsync()
    {
        await BotActions.IdleForRandomDurationAsync(3, 6);
        await CraftLoop();
    }
}