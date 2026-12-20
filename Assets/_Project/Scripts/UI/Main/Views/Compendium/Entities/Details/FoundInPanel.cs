using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private const string FindOnMapTitle = "Find on Map";
        private const string FoundInPanelTitle = "Found in";

        private partial class InteractionPanel
        {
            [RequiresManagedContext]
            private Element RenderBiomeContents(Interaction[] rows)
            {
                var entities = new Children();
                var contents = rows.SelectMany(row => row.Outputs.Select(output => (Entity: output, Row: row)))
                    .OrderBy(entry => BiomeEntityTier(entry.Entity))
                    .ThenBy(entry => EntityName(entry.Entity));
                foreach (var entry in contents)
                    foreach (var output in CreateLinks(new[] { entry.Entity }, entry.Row.OutputTab, entry.Row.Id))
                        entities.Add(output);
                return EntityDetailPanel.Create(title: "Found here", children: Grid.Create(gap: 1, children: entities));
            }

            private static int BiomeEntityTier(RelatedEntity entity) => entity.Type switch
            {
                EntityType.Resource => ResourceDesc.Get(entity.Id)?.Tier ?? int.MaxValue,
                EntityType.Creature => SpacetimeService.conn.Db.EnemyDesc.EnemyType.Find(entity.Id)?.Tier ?? int.MaxValue,
                _ => int.MaxValue
            };

            [RequiresManagedContext]
            private Element RenderFindOnMap()
            {
                var layers = HexTerrain.Instance?.Data?.LayersData;
                var biomeId = Props.entityId;
                var mapColor = layers != null && biomeId >= 0 && biomeId < layers.Length
                    ? layers[biomeId]?.MapColor : null;

                return EntityDetailPanel.Create(title: Props.title,
                    children: HStack.Create(
                        className: new ClassName { "justify-content-center", "align-items-center" },
                        gap: 2,
                        children: new Children
                        {
                            mapColor == null ? Element.Null : Square.Create(radius: 1, color: mapColor.Evaluate(0.5f),
                                style: new Style { width = 24, height = 24 }, unaffectedByLighting: true),
                            SmallButton.Create(label: "Open world map", action: ShowWorldMap)
                        }));
            }

            private static void ShowWorldMap()
            {
                UIState.Close(ModalType.Compendium);
                CameraController.Instance.GoToMap();
            }
        }

        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddFoundInPanels(IReadOnlyDictionary<int, EnemyAiParamsDesc> herds)
            {
                var db = connection.Db;
                var worldResources = db.CompendiumResourceBiomes.Iter().ToArray();
                var wildHerds = herds.Values.Where(herd => herd.HerdsPerChunk > 0 && herd.AvgHerdSize > 0).ToArray();
                foreach (var biome in db.BiomeDesc.Iter().Where(biome => biome.IsVisibleInCompendium()))
                {
                    yield return null;
                    Add(FindOnMapTitle, outputs: One(BiomeLink(biome.BiomeType)), order: 0);
                }

                foreach (var locations in worldResources.GroupBy(location => location.ResourceId))
                {
                    yield return null;
                    var biomes = Valid(locations.Select(location => BiomeLink(location.Biome)));
                    if (biomes.Length > 0) Add(FoundInPanelTitle, biomes, One(Resource(locations.Key)), order: 0);
                }

                foreach (var locations in wildHerds.GroupBy(herd => herd.EnemyType))
                {
                    yield return null;
                    var biomes = Valid(locations.Select(herd => BiomeLink((int)herd.Biome)));
                    if (biomes.Length > 0) Add(FoundInPanelTitle, biomes, One(Creature((int)locations.Key)), order: 0);
                }
            }
        }
    }
}