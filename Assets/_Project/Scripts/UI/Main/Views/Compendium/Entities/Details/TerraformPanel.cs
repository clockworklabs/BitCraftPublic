using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddTerraformPanels(BuildingDesc[] buildings)
            {
                foreach (var recipe in connection.Db.TerraformRecipeDesc.Iter())
                {
                    yield return null;
                    var stations = buildings.Where(building => building.Functions.Any(function => function.Terraform)
                        || building.HasCategory(BuildingCategory.TerrraformingBase)).Select(building => Building(building.Id));
                    if (recipe.OutputItemStacks?.Count > 0)
                        Add("Terraform", stations, Rolled(recipe.OutputItemStacks), order: 45, outputHeading: "Chance to receive");
                }
            }
        }
    }
}