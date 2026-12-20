using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddCreatureAttractorPanels(IReadOnlyDictionary<int, EnemyAiParamsDesc> herds)
            {
                var db = connection.Db;
                foreach (var resource in ResourceDesc.Enumerator)
                {
                    yield return null;
                    AddHerdSource(One(AttractorResource(resource.Id)), resource.EnemyParamsId);
                }

                foreach (var placeable in db.PlaceableDesc.Iter())
                {
                    yield return null;
                    AddHerdSource(One(Placeable(placeable.Id)), placeable.EnemyParamsId);
                }

                void AddHerdSource(RelatedEntity[] source, IEnumerable<int> ids)
                {
                    if (ids == null || !source.Any(CanOpen)) return;
                    var creatures = ids.Where(herds.ContainsKey).Select(id => Creature((int)herds[id].EnemyType)).ToArray();
                    if (creatures.Length > 0)
                        Add("Attracts creatures", source, creatures, order: 25);
                }
            }
        }
    }
}