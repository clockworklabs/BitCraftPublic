using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddPlaceableInteractionPanels()
            {
                foreach (var recipe in connection.Db.PlaceableInteractionDesc.Iter())
                {
                    yield return null;
                    var input = One(Placeable(recipe.PlaceableId)).Concat(Inputs(recipe.ConsumedItemStacks));
                    var requirements = SkillAndToolRequirements(recipe.LevelRequirements, recipe.ToolRequirements.FirstOrDefault(), recipe.AllowUseHands)
                        .Concat(Restrictions(knowledge: recipe.RequiredKnowledges).Select(knowledge => new RecipeRequirement(knowledge)));
                    var outcomes = PlaceableOutcomeIds(recipe.OnDestroyOutcomes);
                    var spawnLabel = outcomes.Length > 1 ? "Chance to spawn on destruction" : "Becomes";
                    var onDestruction = Outputs(recipe.OnDestroyYield).Select(output => new AdditionalOutput("Loot on destruction", output))
                        .Concat(outcomes.Where(id => id > 0).Select(id => new AdditionalOutput(spawnLabel, Placeable(id))));
                    Add("Placeable Interaction", input, Outputs(recipe.OutputItemStacks), label: recipe.VerbPhrase,
                        visible: () => recipe.IsVisibleInCompendium(), order: 35, recipeRequirements: requirements,
                        additionalOutputs: onDestruction, inputHeading: "Source and materials");
                }
            }
        }
    }
}