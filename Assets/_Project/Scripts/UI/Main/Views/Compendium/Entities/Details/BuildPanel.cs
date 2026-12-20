using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddBuildPanels()
            {
                foreach (var recipe in ConstructionRecipeDesc.Enumerator)
                {
                    yield return null;
                    var requirements = ProjectRequirements(recipe.LevelRequirements, recipe.RequiredKnowledges,
                        recipe.RequiredClaimTechIds.Count, recipe.RequiredInteriorTier, recipe.RequiredPavingTier);
                    if (recipe.ConsumedShards > 0)
                        requirements = requirements.Append(new RecipeRequirement($"{{0}} Hexite Shards|~{recipe.ConsumedShards}", BasicIcons.HexiteShard));
                    requirements = requirements.Append(new RecipeRequirement(
                        $"Build effort: {{0}}|~{(recipe.InstantlyBuilt ? 0 : recipe.ActionsRequired)}", BasicIcons.Damage));
                    Add("Build", Inputs(recipe.ConsumedItemStacks).Concat(Inputs(recipe.ConsumedCargoStacks)),
                        One(Building(recipe.BuildingDescriptionId)),
                        visible: () => recipe.IsVisibleInCompendium(), order: 20, recipeRequirements: requirements);
                }
            }
        }
    }
}