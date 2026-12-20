using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddGatherPanels()
            {
                foreach (var recipe in ExtractionRecipeDesc.Enumerator.Where(recipe => recipe.ResourceId > 0))
                {
                    yield return null;
                    var inputs = One(Resource(recipe.ResourceId)).Concat(Inputs(recipe.ConsumedItemStacks));
                    var requirements = SkillAndToolRequirements(recipe.LevelRequirements, recipe.ToolRequirements.FirstOrDefault(), recipe.AllowUseHands)
                        .Concat(Restrictions(knowledge: recipe.RequiredKnowledges).Select(knowledge => new RecipeRequirement(knowledge)));
                    var label = ResourceDesc.TryGet(recipe.ResourceId, out var resource)
                        ? $"{{0}} {{1}}|~{recipe.VerbPhrase}|~{resource.Name}".Trim() : recipe.VerbPhrase;
                    Add("Gather", inputs, Rolled(recipe.ExtractedItemStacks), label: label,
                        visible: () => recipe.IsVisibleInCompendium(), order: 15, recipeRequirements: requirements,
                        additionalOutputs: PlaceableSpawns(recipe.SpawnedPlaceables).Concat(ResourceDepletionOutputs(resource)),
                        inputHeading: "Source and materials", outputHeading: "Chance to receive");
                }
            }

            private static IEnumerable<AdditionalOutput> ResourceDepletionOutputs(ResourceDesc resource)
            {
                if (resource == null || resource.IgnoreDamage) yield break;

                foreach (var loot in Outputs(resource.OnDestroyYield.Where(stack => stack.ItemType == ItemType.Item)))
                    yield return new AdditionalOutput("Loot on depletion", loot);

                if (resource.OnDestroyYieldResourceId > 0 && resource.OnDestroyYieldResourceChance > 0)
                    yield return new AdditionalOutput(resource.OnDestroyYieldResourceChance < 1
                        ? "Chance to spawn on depletion" : "Spawns on depletion", Resource(resource.OnDestroyYieldResourceId));
            }
        }
    }
}