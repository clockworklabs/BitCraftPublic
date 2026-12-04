using BitCraft.Spacetime;
using System.Collections.Generic;
using BitCraft.StaticData;

public class ResourceProject : IProject
{
    public ResourceProject(int constructionRecipeId)
    {
        Recipe = SpacetimeService.conn.Db.ResourcePlacementRecipeDesc.Id.Find(constructionRecipeId);
    }

    public ResourcePlacementRecipeDesc Recipe { get; private set; }
    public int ActionsRequired => Recipe.ActionsRequired;
    public float TimeRequirement => Recipe.TimeRequirement;
    public string AnimationStart => RecipePerformance.GetWithDefault(Recipe.RecipePerformanceId).animationSet.StartAnimation;
    public List<InputItemStack> ConsumedCargoStacks => Recipe.ConsumedCargoStacks;
    public List<InputItemStack> ConsumedItemStacks => Recipe.ConsumedItemStacks;
    public List<ToolRequirement> ToolRequirements => Recipe.ToolRequirements;
    public string Name => Recipe.Name;
    public int OutputId => Recipe.ResourceDescriptionId;
    public int ToolMeshIndex => Recipe.ToolMeshIndex;
    public int SkillId => Recipe.ExperiencePerProgress.Count > 0 ? Recipe.ExperiencePerProgress[0].SkillId : 0;

    public List<FootprintTile> Footprints => ResourceDesc.Get(OutputId).Footprint;
    public void GetRishValues(out string description, out string iconAssetName, out string structureName, out int tierNumber)
    {
        var resource = Recipe.Resource;
        structureName = resource.Name;
        description = "";
        iconAssetName = resource.IconAssetName;
        tierNumber = resource.Tier;
    }
}