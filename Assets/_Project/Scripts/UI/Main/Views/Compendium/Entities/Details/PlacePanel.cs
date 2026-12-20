using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private const string PlacePanelTitle = "Place";

        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddPlacePanels()
            {
                foreach (var recipe in connection.Db.PlaceablePlacementDesc.Iter())
                {
                    yield return null;
                    var requirements = SkillAndToolRequirements(recipe.LevelRequirements, recipe.ToolRequirements.FirstOrDefault())
                        .Concat(Restrictions(knowledge: recipe.RequiredKnowledges)
                            .Concat(PlacementRestrictions(recipe.RequiredInteriorTier, recipe.RequiredPavingTier, recipe.RequiredClaimTier))
                            .Select(restriction => new RecipeRequirement(restriction)));
                    if (recipe.PlaceOnWater && !recipe.PlaceOnLand)
                        requirements = requirements.Append(new RecipeRequirement("Requires water", BasicIcons.Water));
                    if (recipe.PlaceOnLand && !recipe.PlaceOnWater)
                        requirements = requirements.Append(new RecipeRequirement("Requires land"));

                    var linkedRequirements = recipe.RequiredBiomes.Select(biome => BiomeLink((int)biome));
                    if (recipe.MaxDistanceToBuildings > 0 && recipe.Buildings.Count > 0)
                    {
                        requirements = requirements.Append(new RecipeRequirement("Must be placed near one of the required buildings", BasicIcons.House));
                        linkedRequirements = linkedRequirements.Concat(recipe.Buildings.Select(Building));
                    }
                    Add(PlacePanelTitle, Stacks(new[] { recipe.InputItem }), One(Placeable(recipe.PlacedPlaceableId)),
                        linkedRequirements, visible: () => recipe.IsVisibleInCompendium(), order: 20, recipeRequirements: requirements);
                }
            }
        }
    }
}