using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddWorldPanels()
            {
                var db = connection.Db;
                var interiorHosts = db.InteriorNetworkDesc.Iter()
                    .SelectMany(network => network.ChildInteriorInstances.Select(id => (id, network.BuildingId)))
                    .ToLookup(entry => entry.id, entry => entry.BuildingId);
                // Track chests placed at buildings so they do not become fallback loot sources.
                var placedChests = db.BuildingSpawnDesc.Iter()
                    .Where(spawn => spawn.SpawnType == BuildingSpawnType.Chest)
                    .SelectMany(spawn => spawn.SpawnIds).ToHashSet();
                var herds = db.EnemyAiParamsDesc.Iter().ToDictionary(herd => herd.Id);

                foreach (var step in AddFoundInPanels(herds)) yield return step;
                foreach (var step in AddCreatureAttractorPanels(herds)) yield return step;

                var interiorResources = new Dictionary<int, RelatedEntity[]>();
                foreach (var step in AddFoundInsidePanels(interiorHosts, herds, interiorResources, placedChests)) yield return step;
                foreach (var step in AddUnplacedChestPanels(placedChests)) yield return step;
                foreach (var step in AddLinkedDepositPanels(interiorResources)) yield return step;
                foreach (var step in AddProspectPanels(herds)) yield return step;
            }

            private IEnumerable<RelatedEntity> ClumpResources(int id)
            {
                return id > 0 && connection.Db.ResourceClumpDesc.Id.Find(id) is { } clump
                    ? clump.ResourceId.Select(Resource) : Enumerable.Empty<RelatedEntity>();
            }
        }
    }
}