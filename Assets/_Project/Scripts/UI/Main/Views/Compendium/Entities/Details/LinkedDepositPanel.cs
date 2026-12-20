using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddLinkedDepositPanels(IReadOnlyDictionary<int, RelatedEntity[]> interiorResources)
            {
                var db = connection.Db;
                foreach (var trigger in db.InteriorSpawnDestroyTriggerDesc.Iter())
                {
                    yield return null;
                    var triggers = trigger.TriggerInteriorSpawnIds.Where(interiorResources.ContainsKey).SelectMany(id => interiorResources[id]);
                    var removed = trigger.DestroyedInteriorSpawnIds.Where(interiorResources.ContainsKey).SelectMany(id => interiorResources[id]);
                    Add("Destroy linked deposits", triggers, removed, linkedUses: true,
                        restrictions: trigger.RequireAllTriggers ? new[] { "Destroy all linked deposits to trigger" } : null, order: 65);
                }
            }
        }
    }
}