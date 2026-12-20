using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddFoundInsidePanels(ILookup<int, int> interiorHosts, IReadOnlyDictionary<int, EnemyAiParamsDesc> herds,
                Dictionary<int, RelatedEntity[]> interiorResources, HashSet<int> placedChests)
            {
                var db = connection.Db;
                foreach (var spawn in db.InteriorSpawnDesc.Iter())
                {
                    yield return null;
                    var interior = db.InteriorInstanceDesc.Id.Find(spawn.InteriorInstanceId);
                    var hosts = interior != null
                        ? interiorHosts[interior.Id].Select(InteriorEntrance).ToArray()
                        : Array.Empty<RelatedEntity>();
                    switch (spawn.SpawnType)
                    {
                        case InteriorSpawnType.Building:
                            Add("Found inside", hosts, One(Building(spawn.BuildingId)), label: hosts.Length == 0 ? "Interior" : null, order: 5);
                            break;
                        case InteriorSpawnType.Resource:
                        case InteriorSpawnType.InteriorSpawnRandomGroup:
                            var resources = spawn.SpawnType == InteriorSpawnType.Resource
                                ? ClumpResources(spawn.ResourceClumpId)
                                : db.InteriorSpawnRandomGroupDesc.Id.Find(spawn.InteriorSpawnRandomGroupId)?.ResourceClumpIds
                                    .SelectMany(ClumpResources) ?? Enumerable.Empty<RelatedEntity>();
                            interiorResources[spawn.Id] = resources.ToArray();
                            Add("Found inside", hosts, interiorResources[spawn.Id], label: hosts.Length == 0 ? "Interior" : null, order: 5);
                            break;
                        case InteriorSpawnType.Enemy when herds.TryGetValue(spawn.TravelerRuinEntityId, out var herd):
                            Add("Found inside", hosts, One(Creature((int)herd.EnemyType)), label: hosts.Length == 0 ? "Interior" : null, order: 5);
                            break;
                        case InteriorSpawnType.Chest:
                            foreach (var chestId in spawn.LootChests)
                            {
                                yield return null;
                                placedChests.Add(chestId);
                                if (hosts.Length == 0) AddChestPanel(chestId);
                            }
                            break;
                    }
                }
            }
        }
    }
}