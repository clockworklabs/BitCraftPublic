using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddDeconstructPanels()
            {
                foreach (var recipe in connection.Db.DeconstructionRecipeDesc.Iter())
                {
                    yield return null;
                    if (!BuildingDesc.TryGet(recipe.ConsumedBuilding, out var building) || building.NotDeconstructible) continue;
                    Add("Deconstruct", One(Building(recipe.ConsumedBuilding)),
                        Outputs(recipe.OutputItemStacks).Concat(Positive(recipe.OutputCargoId).Select(Cargo)),
                        restrictions: Restrictions(recipe.LevelRequirements, recipe.ToolRequirements), order: 80);
                }
            }
        }
    }
}