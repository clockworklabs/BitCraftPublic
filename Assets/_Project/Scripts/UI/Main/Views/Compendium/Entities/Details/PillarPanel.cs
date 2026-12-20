using System.Collections.Generic;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddPillarPanels()
            {
                foreach (var recipe in connection.Db.PillarShapingDesc.Iter())
                {
                    yield return null;
                    Add("Pillar", Inputs(recipe.ConsumedItemStacks).Concat(Positive(recipe.InputCargoId).Select(Cargo)),
                        label: recipe.Name, terrainOutput: (TerrainOutputType.Pillar, recipe.Id),
                        recipeRequirements: Restrictions(knowledge: recipe.RequiredKnowledges).Select(knowledge => new RecipeRequirement(knowledge)));
                }
            }
        }
    }
}