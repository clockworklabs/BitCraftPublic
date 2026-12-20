using System.Collections.Generic;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddPavePanels()
            {
                foreach (var recipe in connection.Db.PavingTileDesc.Iter())
                {
                    yield return null;
                    Add("Pave", Inputs(recipe.ConsumedItemStacks).Concat(Positive(recipe.InputCargoId).Select(Cargo)),
                        label: recipe.Name, terrainOutput: (TerrainOutputType.Paving, recipe.Id),
                        recipeRequirements: Restrictions(knowledge: recipe.RequiredKnowledges).Select(knowledge => new RecipeRequirement(knowledge)));
                }
            }
        }
    }
}