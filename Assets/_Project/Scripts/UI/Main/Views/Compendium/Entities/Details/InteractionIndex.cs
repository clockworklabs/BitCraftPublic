using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BitCraft.Spacetime;
using SpacetimeDB;
using SpacetimeDB.BSATN;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public static IEnumerator PrepareInteractions() => InteractionIndex.Prepare();

        private sealed partial class InteractionIndex
        {
            private const double BuildBudgetMilliseconds = 2;
            private readonly Dictionary<(EntityType, int, EntityDetailTab), List<Interaction>> entries = new();
            private readonly DbConnection connection;
            private static InteractionIndex current;
            private static DbConnection watchedConnection;
            private static Action unwatch;
            private static UnityEngine.Coroutine preparation;
            private static int contentRevision;
            private int lastId;
            private HashSet<string> staticInteractions = new();

            public static event Action Changed;

            public static InteractionIndex Current
            {
                get
                {
                    var connection = SpacetimeService.conn;
                    return current?.connection == connection ? current : null;
                }
            }

            public static void Invalidate()
            {
                contentRevision++;
                if (current != null)
                {
                    current = null;
                    Changed?.Invoke();
                }
                EnsurePrepared();
            }

            public static void EnsurePrepared()
            {
                if (preparation == null && Current == null && watchedConnection != null
                    && watchedConnection == SpacetimeService.conn)
                    preparation = SharedGameObject.Instance.StartCoroutine(Build());
            }

            public static IEnumerator Prepare()
            {
                var connection = SpacetimeService.conn;
                WatchConnection(connection);
                while (Current == null && connection != null && watchedConnection == connection
                    && connection == SpacetimeService.conn)
                {
                    EnsurePrepared();
                    yield return null;
                }
            }

            private static IEnumerator Build()
            {
                try
                {
                    // Never enumerate tables inside the insert/update callback that requested a rebuild.
                    yield return null;
                    while (watchedConnection != null && watchedConnection == SpacetimeService.conn)
                    {
                        if (GameInitializer.Shared != null && GameInitializer.Shared.IsReconnecting)
                        {
                            yield return null;
                            continue;
                        }
                        var connection = watchedConnection;
                        var revision = contentRevision;
                        var index = new InteractionIndex(connection);
                        var timer = Stopwatch.StartNew();
                        using (var steps = index.RegisterPanels().GetEnumerator())
                        {
                            // Check before MoveNext: a static-data update can invalidate a live table enumerator.
                            while (revision == contentRevision && connection == SpacetimeService.conn && steps.MoveNext())
                                if (timer.Elapsed.TotalMilliseconds >= BuildBudgetMilliseconds)
                                {
                                    yield return null;
                                    timer.Restart();
                                }
                        }
                        if (revision != contentRevision || connection != SpacetimeService.conn) continue;

                        // Deduplication and station lookups are only needed during preparation.
                        index.staticInteractions = null;
                        current = index;
                        Changed?.Invoke();
                        yield break;
                    }
                }
                finally
                {
                    preparation = null;
                }
            }

            private static void WatchConnection(DbConnection connection)
            {
                if (watchedConnection == connection) return;
                unwatch?.Invoke();
                unwatch = null;
                watchedConnection = connection;
                current = null;
                contentRevision++;
                if (connection == null) return;
                SpacetimeService.OnDisconnect -= OnDisconnect;
                SpacetimeService.OnDisconnect += OnDisconnect;
                WatchContent(connection.Db);
            }

            private static void OnDisconnect(DbConnection connection, Exception error)
            {
                if (connection != watchedConnection) return;
                WatchConnection(null);
                Changed?.Invoke();
            }

            private static void Watch<T>(RemoteTableHandle<EventContext, T> table)
                where T : class, IStructuralReadWrite, new()
            {
                void OnRow(EventContext context, T row) => Invalidate();
                void OnUpdate(EventContext context, T oldRow, T newRow) => Invalidate();
                table.OnInsert += OnRow;
                table.OnDelete += OnRow;
                table.OnUpdate += OnUpdate;
                unwatch += () =>
                {
                    table.OnInsert -= OnRow;
                    table.OnDelete -= OnRow;
                    table.OnUpdate -= OnUpdate;
                };
            }

            private static void WatchContent(RemoteTables db)
            {
                // Visibility delegates read player knowledge/quest state live; only authored content rebuilds the index.
                Watch(db.AbilityCustomDesc);
                Watch(db.AbilityUnlockDesc);
                Watch(db.AchievementDesc);
                Watch(db.BiomeDesc);
                Watch(db.BuffDesc);
                Watch(db.BuildingBuffDesc);
                Watch(db.BuildingDesc);
                Watch(db.BuildingSpawnDesc);
                Watch(db.BuildingTypeDesc);
                Watch(db.CargoDesc);
                Watch(db.ChestRarityDesc);
                Watch(db.ClaimTechDesc);
                Watch(db.CollectibleDesc);
                Watch(db.CombatActionDesc);
                Watch(db.ConstructionRecipeDesc);
                Watch(db.ContributionLootDesc);
                Watch(db.CraftingRecipeDesc);
                Watch(db.DeconstructionRecipeDesc);
                Watch(db.EmpireSuppliesDesc);
                Watch(db.EmpireTerritoryDesc);
                Watch(db.EnemyAiParamsDesc);
                Watch(db.EnemyDesc);
                Watch(db.EquipmentDesc);
                Watch(db.ExtractionRecipeDesc);
                Watch(db.FoodDesc);
                Watch(db.InteriorInstanceDesc);
                Watch(db.InteriorNetworkDesc);
                Watch(db.InteriorSpawnDesc);
                Watch(db.InteriorSpawnDestroyTriggerDesc);
                Watch(db.InteriorSpawnRandomGroupDesc);
                Watch(db.ItemConversionRecipeDesc);
                Watch(db.ItemDesc);
                Watch(db.ItemListDesc);
                Watch(db.KnowledgeScrollDesc);
                Watch(db.LootChestDesc);
                Watch(db.LootTableDesc);
                Watch(db.NpcDesc);
                Watch(db.OnboardingRewardDesc);
                Watch(db.PavingTileDesc);
                Watch(db.PillarShapingDesc);
                Watch(db.PlaceableDesc);
                Watch(db.PlaceableGrowthDesc);
                Watch(db.PlaceableInteractionDesc);
                Watch(db.PlaceablePlacementDesc);
                Watch(db.PremiumItemDesc);
                Watch(db.ProspectingDesc);
                Watch(db.QuestChainDesc);
                Watch(db.QuestDropDesc);
                Watch(db.QuestStageDesc);
                Watch(db.ResourceClumpDesc);
                Watch(db.ResourceDesc);
                Watch(db.ResourceGrowthRecipeDesc);
                Watch(db.SecondaryKnowledgeDesc);
                Watch(db.SkillDesc);
                Watch(db.StageRewardsDesc);
                Watch(db.TeleportItemDesc);
                Watch(db.TerraformRecipeDesc);
                Watch(db.ToolTypeDesc);
                Watch(db.TravelerTaskDesc);
                Watch(db.TravelerTradeOrderDesc);
                Watch(db.WeaponDesc);
                Watch(db.CompendiumResourceBiomes);
            }

            private InteractionIndex(DbConnection connection)
            {
                this.connection = connection;
            }

            public IEnumerable<Interaction> Get(EntityType type, int id, EntityDetailTab tab)
            {
                return entries.TryGetValue((type, id, tab), out var interactions)
                    ? interactions.Where(row => row.Visible?.Invoke() != false).OrderBy(row => row.Order)
                    : Enumerable.Empty<Interaction>();
            }

            private void Add(string title, IEnumerable<RelatedEntity> inputs = null, IEnumerable<RelatedEntity> outputs = null,
                IEnumerable<RelatedEntity> requirements = null, IEnumerable<string> restrictions = null, string label = null,
                string note = null, Func<bool> visible = null, int order = 40, bool linkedUses = false,
                CraftingRecipeDesc craftingRecipe = null, IEnumerable<RecipeRequirement> recipeRequirements = null,
                IEnumerable<AdditionalOutput> additionalOutputs = null, (TerrainOutputType Type, int Id)? terrainOutput = null,
                string inputHeading = null, string outputHeading = null)
            {
                var row = new Interaction
                {
                    Id = ++lastId,
                    Title = title,
                    Label = label,
                    Note = note,
                    InputHeading = inputHeading,
                    OutputHeading = outputHeading,
                    Order = order,
                    OutputTab = linkedUses ? EntityDetailTab.Use : EntityDetailTab.Obtain,
                    Inputs = Valid(inputs),
                    Requirements = Valid(requirements),
                    Outputs = Valid(outputs),
                    AdditionalOutputs = additionalOutputs?.Where(output => CanOpen(output.Entity))
                        .GroupBy(output => (output.Label, output.Entity.Type, output.Entity.Id)).Select(group => group.First()).ToArray()
                        ?? Array.Empty<AdditionalOutput>(),
                    TerrainOutput = terrainOutput,
                    Restrictions = restrictions?.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToArray() ?? Array.Empty<string>(),
                    Visible = visible,
                    CraftingRecipe = craftingRecipe,
                    RecipeRequirements = recipeRequirements?.ToArray()
                };

                var keys = row.Inputs.Concat(row.Requirements).Select(entity => (Entity: entity, Tab: EntityDetailTab.Use))
                    .Concat(row.Outputs.Concat(row.AdditionalOutputs.Select(output => output.Entity))
                        .Select(entity => (Entity: entity, Tab: row.OutputTab)))
                    .Where(key => key.Entity.Type switch
                    {
                        EntityType.Collectible => CanIndexCollectionPanel(key.Entity.Id, key.Tab, title),
                        EntityType.Item => !key.Entity.AllowHiddenReference,
                        _ => true
                    })
                    .Select(key => (key.Entity.Type, key.Entity.Id, key.Tab)).Distinct().ToArray();
                if (keys.Length == 0) return;

                if (visible == null)
                {
                    string Describe(IEnumerable<RelatedEntity> entities) =>
                        string.Join(",", entities.Select(entity => $"{{0}}/{{1}}/{{2}}/{{3}}|~{(int)entity.Type}|~{entity.Id}|~{entity.Quantity.min}|~{entity.Quantity.max}"));
                    var recipeDetails = row.RecipeRequirements == null ? null
                        : string.Join("\n", row.RecipeRequirements.Select(requirement => (requirement.Icon, requirement.Label)));
                    var additionalDetails = string.Join(",", row.AdditionalOutputs.Select(output =>
                        (output.Label, output.Entity.Type, output.Entity.Id, output.Entity.Quantity.min, output.Entity.Quantity.max)));
                    var signature = (title, label, note, order, linkedUses, recipeDetails, additionalDetails, row.TerrainOutput, inputHeading, outputHeading,
                        Describe(row.Inputs), Describe(row.Requirements), Describe(row.Outputs), string.Join("\n", row.Restrictions)).ToString();
                    if (!staticInteractions.Add(signature)) return;
                }

                foreach (var key in keys)
                    Index(key, row);
            }

            private void Index((EntityType, int, EntityDetailTab) key, Interaction row)
            {
                if (!entries.TryGetValue(key, out var interactions))
                {
                    interactions = new List<Interaction>();
                    entries.Add(key, interactions);
                }
                interactions.Add(row);
            }

            private static RelatedEntity[] Valid(IEnumerable<RelatedEntity> entities) =>
                entities?.Where(CanOpen)
                    .GroupBy(entity => (entity.Type, entity.Id)).Select(group => group.First()).ToArray() ?? Array.Empty<RelatedEntity>();

            private static bool CanOpen(RelatedEntity entity)
            {
                if (!entity.IsValid) return false;
                var db = SpacetimeService.conn.Db;
                return entity.Type switch
                {
                    EntityType.Item => ItemDesc.TryGet(entity.Id, out var item)
                        && (item.CompendiumEntry || entity.AllowHiddenReference),
                    EntityType.Cargo => CargoDesc.TryGet(entity.Id, out _),
                    EntityType.Creature => db.EnemyDesc.EnemyType.Find(entity.Id) != null,
                    EntityType.Resource => ResourceDesc.TryGet(entity.Id, out var resource)
                        && (resource.CompendiumEntry || entity.AllowHiddenReference),
                    EntityType.Building => BuildingDesc.TryGet(entity.Id, out var building)
                        && (building.ShowInCompendium || entity.AllowHiddenReference
                            && db.InteriorNetworkDesc.BuildingId.Find(entity.Id) != null),
                    EntityType.Collectible => CollectibleDesc.TryGet(entity.Id, out _),
                    EntityType.Placeable => db.PlaceableDesc.Id.Find(entity.Id) != null,
                    EntityType.Biome => db.BiomeDesc.BiomeType.Find((byte)entity.Id).IsVisibleInCompendium(),
                    _ => false
                };
            }

            private static RelatedEntity Item(int id) => new(EntityType.Item, id);
            private static RelatedEntity Cargo(int id) => new(EntityType.Cargo, id);
            private static RelatedEntity Resource(int id) => new(EntityType.Resource, id);
            private static RelatedEntity GrowthResource(int id) => new(EntityType.Resource, id, allowHiddenReference: true);
            private static RelatedEntity AttractorResource(int id) => new(EntityType.Resource, id, allowHiddenReference: true);
            private static RelatedEntity Building(int id) => new(EntityType.Building, id);
            // Surface entrances remain valid locations even when omitted from the buildable structures list.
            private static RelatedEntity InteriorEntrance(int id) => new(EntityType.Building, id, allowHiddenReference: true);
            private static RelatedEntity Placeable(int id) => new(EntityType.Placeable, id);
            private static RelatedEntity Creature(int id) => new(EntityType.Creature, id);
            private static RelatedEntity Collectible(int id) => new(EntityType.Collectible, id);
            private static RelatedEntity BiomeLink(int id) => new(EntityType.Biome, id);

            private static RelatedEntity[] One(RelatedEntity entity) => new[] { entity };

            private static RelatedEntity Stack(int id, ItemType type, int quantity = 0) =>
                new(type == ItemType.Cargo ? EntityType.Cargo : EntityType.Item, id, quantity);

            private static IEnumerable<RelatedEntity> Inputs(IEnumerable<InputItemStack> stacks) =>
                stacks?.Where(stack => stack.Quantity > 0).Select(stack => Stack(stack.ItemId, stack.ItemType, stack.Quantity))
                ?? Enumerable.Empty<RelatedEntity>();

            private static IEnumerable<RelatedEntity> Stacks(IEnumerable<ItemStack> stacks) =>
                stacks?.Where(stack => stack != null && stack.Quantity > 0).Select(stack => Stack(stack.ItemId, stack.ItemType, stack.Quantity))
                ?? Enumerable.Empty<RelatedEntity>();

            private static IEnumerable<RelatedEntity> Outputs(IEnumerable<ItemStack> stacks)
            {
                foreach (var stack in Stacks(stacks))
                {
                    if (stack.Type == EntityType.Item && ItemDesc.TryGet(stack.Id, out var item) && item.ItemListId != 0)
                    {
                        foreach (var output in LootList(item.ItemListId))
                            yield return output;
                    }
                    else
                    {
                        yield return stack;
                    }
                }
            }

            private static IEnumerable<RelatedEntity> Rolled(IEnumerable<ProbabilisticItemStack> stacks) =>
                Outputs(stacks?.Where(stack => stack.Probability > 0).Select(stack => stack.ItemStack));

            private static IEnumerable<RelatedEntity> LootList(int id)
            {
                var pending = new Stack<int>();
                var visited = new HashSet<int>();
                pending.Push(id);
                while (pending.Count > 0)
                {
                    var listId = pending.Pop();
                    if (!visited.Add(listId) || !ItemListDesc.TryGet(listId, out var list)) continue;

                    foreach (var stack in list.Possibilities.Where(possibility => possibility.Probability > 0).SelectMany(possibility => possibility.Items))
                    {
                        if (stack.Quantity <= 0) continue;
                        if (stack.ItemType == ItemType.Item && ItemDesc.TryGet(stack.ItemId, out var item) && item.ItemListId > 0)
                            pending.Push(item.ItemListId);
                        else
                            yield return Stack(stack.ItemId, stack.ItemType);
                    }
                }
            }

            private IEnumerable<object> RegisterPanels()
            {
                var buildings = BuildingDesc.Enumerator.Where(building => building.ShowInCompendium).ToArray();
                var sourcesByList = new Dictionary<int, HashSet<RelatedEntity>>();
                var panels = new[]
                {
                    AddCraftPanels(buildings),
                    AddBuildPanels(),
                    AddGatherPanels(),
                    AddConvertPanels(),
                    AddDeconstructPanels(),
                    AddPlacePanels(),
                    AddPlaceableInteractionPanels(),
                    AddTransformPanels(),
                    AddPavePanels(),
                    AddPillarPanels(),
                    AddTerraformPanels(buildings),
                    AddWorldPanels(),
                    AddHuntPanels(sourcesByList),
                    AddTravelerTradePanels(),
                    AddTravelerTaskPanels(),
                    AddQuestPanels(),
                    AddQuestDropPanels(sourcesByList),
                    AddOnboardingRewardPanels(),
                    AddAchievementPanels(),
                    AddPremiumShopPanels(),
                    AddEmpireCrownPanels(),
                    AddAuthoredQuestObjectives(),
                    AddCollectionPanels(),
                    AddFoodPanels(),
                    AddDurabilityPanels(),
                    AddKnowledgeScrollPanels(),
                    AddTeleportPanels(),
                    AddEquipmentPanels(),
                    AddCombatActionPanels(),
                    AddAbilityPanels(),
                    AddEmpireSupplyPanels(),
                    AddBuildingUsePanels(),
                    AddBuildingBuffPanels(),
                    AddBuildingRestrictionsPanels(),
                };
                return panels.SelectMany(panel => panel);
            }

            private static int[] PlaceableOutcomeIds(IEnumerable<PlaceableGrowthOutcomeV2> outcomes) =>
                outcomes?.Where(outcome => outcome.Probability > 0).Select(outcome => outcome.PlaceableId).Distinct().ToArray()
                ?? Array.Empty<int>();

            private static IEnumerable<AdditionalOutput> PlaceableSpawns(IEnumerable<ExtractionSpawnedPlaceable> spawns) =>
                spawns?.Where(spawn => spawn.Chance > 0 && spawn.PlaceableId > 0)
                    .Select(spawn => new AdditionalOutput(spawn.Chance < 1 ? "Chance to spawn" : "Spawns", Placeable(spawn.PlaceableId)))
                ?? Enumerable.Empty<AdditionalOutput>();

            private static IEnumerable<int> Positive(int id) => id > 0 ? new[] { id } : Array.Empty<int>();
        }
    }
}