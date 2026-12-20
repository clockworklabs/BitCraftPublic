using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddConvertPanels()
            {
                foreach (var recipe in connection.Db.ItemConversionRecipeDesc.Iter())
                {
                    yield return null;
                    var requirements = RecipeToolRequirement(recipe.RequiredEquipmentId, recipe.RequiredEquipmentTier);
                    if (recipe.AllowUseHands && recipe.RequiredEquipmentId != 0)
                        requirements = requirements.Append(new RecipeRequirement("Can use hands"));
                    if (recipe.LocationContext == (int)ItemConversionLocationContext.Water)
                        requirements = requirements.Append(new RecipeRequirement("Requires water", BasicIcons.Water));
                    Add("Convert", Stacks(recipe.InputItems), Stacks(new[] { recipe.OutputItem }),
                        label: recipe.Name, order: 40, recipeRequirements: requirements);
                }
            }
        }
    }
}