using BitCraft.Spacetime;

namespace BotClient.Bots.Archetypes;

public abstract class BaseBuilder(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId, int[] constructionRecipeDescIds) : BaseBot(globalConnection, regionConnection, entityId)
{
    private readonly ConstructionRecipeDesc[] _constructionRecipeDescs = GetConstructionRecipeDescs(regionConnection, constructionRecipeDescIds).ToArray();

    #region Private Methods

    private static IEnumerable<ConstructionRecipeDesc> GetConstructionRecipeDescs(DbConnection regionConnection, IEnumerable<int> constructionRecipeDescIds) => constructionRecipeDescIds
        .Select(x => regionConnection.Db.ConstructionRecipeDesc.Id.Find(x)).ToArray();

    private IEnumerable<int> GetRequiredToolItemIds(ConstructionRecipeDesc constructionRecipeDesc) => constructionRecipeDesc.ToolRequirements
        .Select(toolRequirement => regionConnection.Db.ToolDesc
                    .Iter()
                    .First(x => x.ToolType == toolRequirement.ToolType && x.Level == toolRequirement.Level)
                    .ItemId);

    private async Task BuildLoop(ProjectSiteState projectSiteState, ConstructionRecipeDesc constructionRecipeDesc)
    {
        while (true)
        {
            if (!await BotActions.EatFoodAsync(50, 30, AppSettings.Instance.FoodItemId) ||
                !await BotActions.ProjectSiteAdvanceAsync(projectSiteState, constructionRecipeDesc))
            {
                break;
            }

            //Ensure the project isn't already completed
            projectSiteState = regionConnection.Db.ProjectSiteState.EntityId.Find(projectSiteState.EntityId);
            if (projectSiteState == null)
            {
                break;
            }
        }
    }

    #endregion

    protected override async Task RunAsync()
    {
        await BotActions.IdleForRandomDurationAsync(3, 6);

        var projectSiteState = await BotActions.MoveToNearestProjectSiteAsync(constructionRecipeDescIds);
        if (projectSiteState == null)
        {
            var randomConstructionRecipeDesc = _constructionRecipeDescs[Random.Shared.Next(0, _constructionRecipeDescs.Length)];

            var buildLocation = await BotActions.MoveToNearestFreeBuildLocationAsync(randomConstructionRecipeDesc);
            if (buildLocation == default)
            {
                await BotActions.WanderAsync(0);
                return;
            }

            await BotActions.ProjectSitePlaceAsync(buildLocation, randomConstructionRecipeDesc);
            return;
        }

        var constructionRecipeDesc = regionConnection.Db.ConstructionRecipeDesc.Id.Find(projectSiteState.ConstructionRecipeId);
        var toolItemIds = GetRequiredToolItemIds(constructionRecipeDesc);

        if (!await BotActions.ProjectSiteAddMaterialsAsync(projectSiteState, constructionRecipeDesc) ||
            !await BotActions.EquipToolsAsync(toolItemIds))
        {
            return;
        }

        await BuildLoop(projectSiteState, constructionRecipeDesc);
    }
}