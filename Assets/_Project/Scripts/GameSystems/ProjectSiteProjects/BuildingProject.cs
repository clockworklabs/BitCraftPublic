using BitCraft.Spacetime;
using System.Collections.Generic;
using BitCraft.StaticData;

public class BuildingProject : IProject
{
    public BuildingProject(int constructionRecipeId)
    {
        Recipe = SpacetimeService.conn.Db.ConstructionRecipeDesc.Id.Find(constructionRecipeId);
    }

    public ConstructionRecipeDesc Recipe { get; private set; }
    public int ActionsRequired => Recipe.ActionsRequired;
    public float TimeRequirement => Recipe.TimeRequirement;
    public string AnimationStart => RecipePerformance.GetWithDefault(Recipe.RecipePerformanceId).animationSet.StartAnimation;
    public List<InputItemStack> ConsumedCargoStacks => Recipe.ConsumedCargoStacks;
    public List<InputItemStack> ConsumedItemStacks => Recipe.ConsumedItemStacks;
    public List<ToolRequirement> ToolRequirements => Recipe.ToolRequirements;
    public string Name => Recipe.Name;
    public int OutputId => Recipe.BuildingDescriptionId;
    public int ToolMeshIndex => Recipe.ToolMeshIndex;
    public int SkillId => Recipe.ExperiencePerProgress.Count > 0 ? Recipe.ExperiencePerProgress[0].SkillId : 0;

    public List<FootprintTile> Footprints => BuildingDesc.Get(OutputId).Footprint;
    public void GetRishValues(out string description, out string iconAssetName, out string structureName, out int tierNumber)
    {
        var building = Recipe.Building;
        structureName = building.Name;
        description = building.Description;
        iconAssetName = building.IconAssetName;
        tierNumber = building.Level;
    }

}