using System.Collections.Generic;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddFoodPanels()
            {
                var db = connection.Db;
                foreach (var food in db.FoodDesc.Iter())
                {
                    yield return null;
                    Add(food.AutoConsume ? "Automatically consume" : "Eat", One(Item(food.ItemId)), Outputs(food.OutputItemStacks),
                        restrictions: food.ConsumableWhileInCombat ? null : new[] { "Outside combat" }, order: 40);
                }
            }
        }
    }
}