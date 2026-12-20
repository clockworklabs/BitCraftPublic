using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddTransformPanels()
            {
                foreach (var recipe in connection.Db.PlaceableGrowthDesc.Iter())
                {
                    yield return null;
                    var source = One(Placeable(recipe.PlaceableId));
                    var outcomes = PlaceableOutcomeIds(recipe.OutcomesV2);
                    var outputs = outcomes.Where(id => id > 0).Select(Placeable).ToArray();
                    var despawns = outputs.Length == 0;
                    var restrictions = TransformTime(recipe.Time, despawns);
                    if (!despawns && outcomes.Contains(0)) restrictions = restrictions.Append("Chance to despawn");
                    Add(despawns ? "Despawn" : "Transform", source, outputs, restrictions: restrictions,
                        note: !despawns && outcomes.Length > 1 ? "Chance to spawn" : null, order: 25);
                }

                foreach (var recipe in connection.Db.ResourceGrowthRecipeDesc.Iter())
                {
                    yield return null;
                    var grows = recipe.GrownResourceId > 0 && recipe.GrownResourceChance > 0;
                    Add(grows ? "Transform" : "Despawn", One(GrowthResource(recipe.ResourceId)),
                        grows ? One(GrowthResource(recipe.GrownResourceId)) : null,
                        restrictions: TransformTime(recipe.Time, despawns: !grows),
                        note: grows && recipe.GrownResourceChance < 1 ? "Chance to spawn" : null, order: 25);
                }
            }

            private static IEnumerable<string> TransformTime(IReadOnlyList<float> time, bool despawns)
            {
                var label = despawns ? "Despawn time" : "Time";
                if (time.Count > 1 && time[0] != time[1])
                    yield return $"{{0}}: {{1}} – {{2}}|~{label}|~{TimeFormat.Short(time[0])}|~{TimeFormat.Short(time[1])}";
                else if (time.Count > 0)
                    yield return $"{{0}}: {{1}}|~{label}|~{TimeFormat.Short(time[0])}";
                else if (despawns)
                    yield return $"{{0}}: {{1}}|~{label}|~{TimeFormat.Short(0)}";
            }
        }
    }
}