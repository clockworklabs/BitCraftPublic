using BitCraft.Spacetime;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BitCraft;

public class Discovery : MonoBehaviour
{
    [SerializeField]
    private string _ShineVFX = "ResourceShine";

    private static ulong PlayerEntityId => Player.LocalEntityId;

    // Passive discovery

    private ulong[] _cachedResourcesEntityIds = null;
    private int _cachedResourceIdx = 0;
    private const float _cachedPctPerFrame = 0.1f;

    private static bool HasEntry(List<KnowledgeEntry> entries, int id)
    {
        if (entries == null)
        {
            return false;
        }

        for (var i = 0; i < entries.Count; i++)
        {
            if (entries[i].Id == id) return true;
        }
        return false;
    }

    private static bool HasAcquiredEntry(List<KnowledgeEntry> entries, int id)
    {
        if (entries == null)
        {
            return false;
        }

        for (var i = 0; i < entries.Count; i++)
        {
            if (entries[i].Id == id && entries[i].State == KnowledgeState.Acquired) return true;
        }
        return false;
    }

    private static bool HasAcquiredEntry(List<KnowledgeEntityEntry> entries, ulong entityId)
    {
        if (entries == null)
        {
            return false;
        }

        for (var i = 0; i < entries.Count; i++)
        {
            if (entries[i].EntityId == entityId && entries[i].State == KnowledgeState.Acquired) return true;
        }
        return false;
    }

    // Items

    public static bool AcquiredClaim(ulong entityId) => entityId > 0 && PlayerEntityId > 0 && HasAcquiredEntry(KnowledgeClaimState.Get(PlayerEntityId)?.Entries, entityId);

    public static bool AcquiredAchievement(int id) => id > 0 && PlayerEntityId > 0 && HasAcquiredEntry(KnowledgeAchievementState.Get(PlayerEntityId)?.Entries, id);

    public static bool AcquiredLore(int id) => id > 0 && PlayerEntityId > 0 && HasAcquiredEntry(KnowledgeLoreState.Get(PlayerEntityId)?.Entries, id);

    public static bool AcquiredSecondaryKnowledge(int id) => id > 0 && PlayerEntityId > 0 && HasAcquiredEntry(KnowledgeSecondaryState.Get(PlayerEntityId)?.Entries, id);

    public static bool DiscoveredItem(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeItemState.Get(PlayerEntityId)?.Entries, id);
    public static bool AcquiredItem(int id) => id > 0 && PlayerEntityId > 0 && HasAcquiredEntry(KnowledgeItemState.Get(PlayerEntityId)?.Entries, id);

    public static bool DiscoveredCargo(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeCargoState.Get(PlayerEntityId)?.Entries, id);
    public static bool AcquiredCargo(int id) => id > 0 && PlayerEntityId > 0 && HasAcquiredEntry(KnowledgeCargoState.Get(PlayerEntityId)?.Entries, id);

    public static bool DiscoveredBuilding(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeBuildingState.Get(PlayerEntityId)?.Entries, id);
    public static bool AcquiredBuilding(int id) => id > 0 && PlayerEntityId > 0 && HasAcquiredEntry(KnowledgeBuildingState.Get(PlayerEntityId)?.Entries, id);

    public static bool DiscoveredEnemy(EnemyType id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeEnemyState.Get(PlayerEntityId)?.Entries, (int)id);
    public static bool AcquiredEnemy(int id) => id > 0 && PlayerEntityId > 0 && HasAcquiredEntry(KnowledgeEnemyState.Get(PlayerEntityId)?.Entries, id);

    public static bool DiscoveredLore(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeLoreState.Get(PlayerEntityId)?.Entries, id);

    public static bool DiscoveredNpc(NpcType id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeNpcState.Get(PlayerEntityId)?.Entries, (int)id);

    public static bool DiscoveredResource(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeResourceState.Get(PlayerEntityId)?.Entries, id);
    public static bool AcquiredResource(int id) => id > 0 && PlayerEntityId > 0 && HasAcquiredEntry(KnowledgeResourceState.Get(PlayerEntityId)?.Entries, id);

    public static bool DiscoveredDeployable(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeDeployableState.Get(PlayerEntityId)?.Entries, id);

    public static bool DiscoveredConstruction(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeConstructionState.Get(PlayerEntityId)?.Entries, id);
    public static bool DiscoveredResourcePlacement(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(SpacetimeService.conn?.Db.KnowledgeResourcePlacementState.EntityId.Find(PlayerEntityId)?.Entries, id);
    public static bool DiscoveredCrafting(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeCraftState.Get(PlayerEntityId)?.Entries, id);
    public static bool DiscoveredExtraction(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgeExtractState.Get(PlayerEntityId)?.Entries, id);
    public static bool DiscoveredPaving(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgePavingState.Get(PlayerEntityId)?.Entries, id);
    public static bool DiscoveredPillarShaping(int id) => id > 0 && PlayerEntityId > 0 && HasEntry(KnowledgePillarShapingState.Get(PlayerEntityId)?.Entries, id);
    public static bool DiscoveredAnyPaving() => KnowledgePavingState.Get(PlayerEntityId)?.Entries.Count > 0;

    public static bool AcquiredNpc(int id) => id > 0 && HasAcquiredEntry(KnowledgeNpcState.Get(PlayerEntityId)?.Entries, id);

    public static void NewlyAcquired(IList<KnowledgeEntry> oldState, IList<KnowledgeEntry> newState, ref List<int> acquired)
    {
        acquired.Clear();
        for (var i = 0; i < newState.Count; ++i)
        {
            if (i >= oldState.Count)
            {
                if ((KnowledgeState)newState[i].State == KnowledgeState.Acquired)
                {
                    acquired.Add(newState[i].Id);
                }
                continue;
            }

            if ((KnowledgeState)oldState[i].State == KnowledgeState.Discovered &&
                (KnowledgeState)newState[i].State == KnowledgeState.Acquired)
            {
                acquired.Add(newState[i].Id);
            }
        }
    }

    public static void NewlyDiscovered(IList<KnowledgeEntry> oldState, IList<KnowledgeEntry> newState, ref List<int> discovered)
    {
        discovered.Clear();
        for (var i = 0; i < newState.Count; ++i)
        {
            if (i >= oldState.Count)
            {
                if ((KnowledgeState)newState[i].State == KnowledgeState.Discovered)
                {
                    discovered.Add(newState[i].Id);
                }
                continue;
            }

            if ((KnowledgeState)oldState[i].State == KnowledgeState.Unknown &&
                (KnowledgeState)newState[i].State == KnowledgeState.Discovered)
            {
                discovered.Add(newState[i].Id);
            }
        }
    }

    private class GlowInfo
    {
        public int distance;
        public SmallHexTile location;
        public GameObject glow;
        public GameObject target;
    }
    private Dictionary<int, GlowInfo> _closestDiscoveredResources = new Dictionary<int, GlowInfo>();
    private SmallHexTile _lastStandingTile;
    private int EntityRadiusSmallTiles;

    private static Discovery Instance { get; set; }

    private void Awake()
    {
        Instance = this;
        this.enabled = false;

        UserPrefs.EntityRadius.ValueChanged += EntityRadius_OnValueChanged;
    }

    private void EntityRadius_OnValueChanged(int newValue) => EntityRadiusSmallTiles = newValue * 3;

    private void OnDestroy()
    {
        if (SpacetimeService.conn != null)
        {
            SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate -= OnResourceKnowledgeUpdated;
        }

        UserPrefs.EntityRadius.ValueChanged -= EntityRadius_OnValueChanged;
    }

    public static void Init()
    {
        SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate += Instance.OnResourceKnowledgeUpdated;
        Instance.UpdateGlowDictionary(KnowledgeResourceState.Get(Player.LocalEntityId));
        Instance.enabled = true;
    }

    private void OnResourceKnowledgeUpdated(EventContext dbEvent, KnowledgeResourceState oldValue, KnowledgeResourceState newValue)
    {
        if (oldValue.EntityId == Player.LocalEntityId)
        {
            UpdateGlowDictionary(newValue);
        }
    }

    public static void ForceUpdate()
    {
        Instance?.UpdateGlowDictionary(KnowledgeResourceState.Get(Player.LocalEntityId));
    }

    private void Update()
    {
        return;

        // Hide during tutorial
        // if (!Player.Local.State.HasCrafted())
        // {
        //     return;
        // }

        var vem = MainSceneController.Shared?.VisibleEntityManager;
        if (vem.DiscoverableEntities.Count == 0)
        {
            return;
        }

        // Take a snapshot of the instantiated resources and parse them in 10 frames.
        if (_cachedResourcesEntityIds == null || _cachedResourceIdx >= _cachedResourcesEntityIds.Length)
        {
            vem.DiscoverableEntities = vem.DiscoverableEntities.Where(e => CanDiscoverEntity(e, true)).ToHashSet();
            _cachedResourcesEntityIds = vem.DiscoverableEntities.ToArray();
            _cachedResourceIdx = 0;
        }

        ValidateResourcesAreAlive();

        var discoveredEntities = new List<ulong>();
        int last = Mathf.Min(_cachedResourceIdx + Mathf.CeilToInt(_cachedResourcesEntityIds.Length * _cachedPctPerFrame), _cachedResourcesEntityIds.Length);

        for (; _cachedResourceIdx < last; _cachedResourceIdx++)
        {
            var entityId = _cachedResourcesEntityIds[_cachedResourceIdx];
            if (CanDiscoverEntity(entityId))
            {
                discoveredEntities.Add(entityId);
            }
        }
        if (discoveredEntities.Count > 0)
        {
            RequestDiscovery(discoveredEntities);
        }

        if (_lastStandingTile != Player.Local.SmallHexTileCoordinates)
        {
            _lastStandingTile = Player.Local.SmallHexTileCoordinates;
            RecalculateGlowDictionary();
        }
    }

    public static void RequestDiscovery(ulong entityId)
    {
        RequestDiscovery(new List<ulong> { entityId });
    }

    public static void RequestDiscovery(List<ulong> entityIds)
    {
        if (entityIds.Count() > 0)
        {
            RequestManager.Shared.DiscoverEntities(entityIds);
        }
    }

    public static void RequestKnowledgeAcquisition(ulong entityId)
    {
        RequestKnowledgeAcquisition(new List<ulong> { entityId });
    }

    public static void RequestKnowledgeAcquisition(List<ulong> entityIds)
    {
        RequestManager.Shared.AcquireKnowledgeFromEntities(entityIds);
    }

    // This needs to reciprocate server's AcquireKnowldgeFromEntities
    public static bool CanAcquireKnowledgeAboutEntity(ulong entityId)
    {
        int discoveryRange = ParametersDesc.Values.DiscoveryRange;

        var playerCoordinates = GameState.CoordinatesFloat(PlayerEntityId).ParentSmallTile;

        if (LocationState.TryGet(entityId, out LocationState loc))
        {
            if (loc.SmallHexTileCoordinates.DistanceTo(playerCoordinates) > discoveryRange)
            {
                return false;
            }
        }

        if (MobileEntityState.TryGet(entityId, out MobileEntityState mobileLoc))
        {
            if (mobileLoc.Location.DistanceTo(playerCoordinates) > discoveryRange)
            {
                return false;
            }
        }

        if (NpcState.TryGet(entityId, out var npc))
        {
            return !AcquiredNpc((int)npc.NpcType);
        }
        return false;
    }

    // This needs to reciprocate server's DiscoverEntities
    public static bool CanDiscoverEntity(ulong entityId, bool ignoreRange = false)
    {
        int discoveryRange = ParametersDesc.Values.DiscoveryRange;
        var playerCoordinates = GameState.CoordinatesFloat(PlayerEntityId).ParentSmallTile;

        if (!ignoreRange)
        {
            if (LocationState.TryGet(entityId, out LocationState loc))
            {
                if (loc.SmallHexTileCoordinates.DistanceTo(playerCoordinates) > discoveryRange)
                {
                    return false;
                }
            }

            if (MobileEntityState.TryGet(entityId, out MobileEntityState mobileLoc))
            {
                if (mobileLoc.Location.DistanceTo(playerCoordinates) > discoveryRange)
                {
                    return false;
                }
            }
        }

        if (BuildingState.TryGet(entityId, out var building))
        {
            // Can't discover ruins as buildings
            if (BuildingDesc.Get(building.BuildingDescriptionId).IsRuins)
            {
                return false;
            }
            return !DiscoveredBuilding(building.BuildingDescriptionId);
        }

        if (EnemyState.TryGet(entityId, out var enemy))
        {
            return !DiscoveredEnemy(enemy.EnemyType);
        }

        if (NpcState.TryGet(entityId, out var npc))
        {
            return !DiscoveredNpc(npc.NpcType);
        }

        if (ResourceState.TryGet(entityId, out var resource))
        {
            return !DiscoveredResource(resource.ResourceId);
        }

        if (DeployableStateV2.TryGet(entityId, out var deployable))
        {
            return !DiscoveredDeployable(deployable.DeployableDescriptionId);
        }

        if (TradeOrderState.TryGet(entityId, out var tradeOrder))
        {
            var buildingEntityId = tradeOrder.ShopEntityId;
            if (GameState.Coordinates(buildingEntityId).DistanceTo(playerCoordinates) > discoveryRange * 3) // increase range for npc interaction. You can interact far from the building center.
            {
                return false;
            }
            return DiscoverTradeOrderContents(tradeOrder);
        }
        // Loot chests and dropped inventories have the same entityId as the inventory
        if (InventoryState.TryGet(entityId, out var inventory))
        {
            var ownerEntityId = inventory.OwnerEntityId;
            if (!ignoreRange)
            {
                if (LocationState.TryGet(ownerEntityId, out var loc))
                {
                    if (loc.SmallHexTileCoordinates.DistanceTo(playerCoordinates) > discoveryRange)
                    {
                        return false;
                    }
                }
                if (MobileEntityState.TryGet(ownerEntityId, out var mobileLoc))
                {
                    if (mobileLoc.Location.DistanceTo(playerCoordinates) > discoveryRange)
                    {
                        return false;
                    }
                }
            }
            return DiscoverInventoryContents(inventory);
        }
        if (TradeSessionState.TryGet(entityId, out var trade))
        {
            foreach (var pocket in trade.AcceptorOffer)
            {
                if (pocket.Contents != null && pocket.Contents.ItemId != 0 && !DiscoveredItem(pocket.Contents.ItemId))
                {
                    return true;
                }
            }
            foreach (var pocket in trade.InitiatorOffer)
            {
                if (pocket.Contents != null && pocket.Contents.ItemId != 0 && !DiscoveredItem(pocket.Contents.ItemId))
                {
                    return true;
                }
            }
        }
        if (ProjectSiteState.TryGet(entityId, out var projectSite))
        {
            if (projectSite.ConstructionRecipeId != 0)
            {
                return !DiscoveredConstruction(projectSite.ConstructionRecipeId);
            }
            return !DiscoveredResourcePlacement(projectSite.ResourcePlacementRecipeId);
        }

        if (ProgressiveActionState.TryGet(entityId, out var progressiveAction))
        {
            var recipe = CraftingRecipeDesc.Get(progressiveAction.RecipeId);
            if (recipe != null)
            {
                if (recipe.CraftedCargo != null)
                {
                    return !DiscoveredCargo(recipe.CraftedCargoId);
                }
                else
                {
                    return !DiscoveredItem(recipe.CraftedItemId);
                }
            }
        }

        return false;
    }

    private static bool DiscoverTradeOrderContents(TradeOrderState tradeOrder)
    {
        foreach (ItemStack i in tradeOrder.OfferedItemStacks)
        {
            if (i.ItemType == ItemType.Item)
            {
                if (!DiscoveredItem(i.ItemId))
                {
                    return true;
                }
            }
            else
            {
                if (!DiscoveredCargo(i.ItemId))
                {
                    return true;
                }
            }
        }
        foreach (ItemStack i in tradeOrder.RequiredItemStacks)
        {
            if (i.ItemType == ItemType.Item)
            {
                if (!DiscoveredItem(i.ItemId))
                {
                    return true;
                }
            }
            else
            {
                if (!DiscoveredCargo(i.ItemId))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool DiscoverInventoryContents(InventoryState inventory)
    {
        for (int i = 0; i < inventory.Pockets.Count; i++)
        {
            var pocket = inventory.Pockets[i];
            if (pocket.Contents != null)
            {
                if (inventory.IsPocketCargo(i))
                {
                    if (!DiscoveredCargo(pocket.Contents.ItemId))
                    {
                        return true;
                    }
                }
                else
                {
                    if (!DiscoveredItem(pocket.Contents.ItemId))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private void UpdateGlowDictionary(KnowledgeResourceState knowledge)
    {
        // TODO this and below

        // foreach (var entry in knowledge.Entries)
        // {
        //     if ((KnowledgeEntryState)entry.State == KnowledgeEntryState.Discovered)
        //     {
        //         if (!_closestDiscoveredResources.ContainsKey(entry.Id) && Resource.Get(entry.Id).Discoverable)
        //         {
        //             var glowInfo = new GlowInfo();
        //             glowInfo.glow = EffectsManager.Shared.Get(_ShineVFX);
        //             glowInfo.glow.SetActive(false);
        //             glowInfo.glow.name = "ResourceShine";
        //             glowInfo.distance = -1;
        //             glowInfo.locationHash = 0;
        //             glowInfo.target = null;
        //             _closestDiscoveredResources[entry.Id] = glowInfo;
        //         }
        //     }
        //     else
        //     {
        //         if (_closestDiscoveredResources.TryGetValue(entry.Id, out var glowInfo))
        //         {
        //             EffectsManager.Shared.Return(_ShineVFX, glowInfo.glow);
        //             _closestDiscoveredResources.Remove(entry.Id);
        //         }
        //     }
        // }
    }

    public static void ForceRefresh()
    {
        // foreach (var resource in Instance._closestDiscoveredResources)
        // {
        //     EffectsManager.Shared.Return(Instance._ShineVFX, resource.Value.glow);
        // }
        // Instance._closestDiscoveredResources.Clear();
        ForceUpdate();
    }

    private void ValidateResourcesAreAlive()
    {
        foreach (var (_, res) in _closestDiscoveredResources)
        {
            if (!MainSceneController.Shared.VisibleEntityManager.Resources.ContainsKey(res.location))
            {
                RecalculateGlowDictionary();
                break;
            }
        }
    }

    private void RecalculateGlowDictionary()
    {
        foreach (var resId in _closestDiscoveredResources.Keys)
        {
            _closestDiscoveredResources[resId].location = default;
        }

        var vem = MainSceneController.Shared.VisibleEntityManager;
        var playerCoord = Player.Local.SmallHexTileCoordinates;
        var playerState = Player.Local.State;
        var playerSkills = playerState.GetAllSkills();
        var playerKnowledge = KnowledgeResourceState.Get(PlayerEntityId).Entries;
        var acquireable = playerKnowledge.Where((a) => (KnowledgeState)a.State == KnowledgeState.Discovered) //Only process resources that are discovered but not acquired
            .Where((a) => //Filter out resources that won't yield anything
            {
                var recipe = ExtractionRecipeDesc.GetRecipeFromResource(a.Id);
                if (recipe != null && (recipe.AllowUseHands || RecipeUtils.MeetsToolRequirement(recipe.ToolRequirements[0], playerState)))
                {
                    var playerSkillLevel = playerSkills[recipe.LevelRequirements[0].SkillId];
                    var expectedYield = YieldCalculator.GetYield(playerSkillLevel, recipe.LevelRequirements[0].Level);
                    return expectedYield >= 1f;
                }
                return false;
            })
            .Select((a) => a.Id)
            .ToHashSet();

        foreach (var (coord, feature) in vem.Resources)
        {
            if (ResourceState.TryGet(feature.EntityId, out var resource))
            {
                if (!acquireable.Contains(resource.ResourceId))
                {
                    continue;
                }
                var resourceId = ResourceState.Get(feature.EntityId).ResourceId;
                if (_closestDiscoveredResources.TryGetValue(resourceId, out var glowEntry))
                {
                    var distance = coord.DistanceTo(playerCoord);
                    if (distance < EntityRadiusSmallTiles && (distance < glowEntry.distance || glowEntry.location == default))
                    {
                        glowEntry.distance = distance;
                        glowEntry.location = coord;
                        glowEntry.target = feature.Model;
                        glowEntry.glow.SetActive(true);
                        glowEntry.glow.transform.position = glowEntry.target.transform.position;
                        glowEntry.glow.transform.localRotation = Quaternion.identity;
                    }
                }
            }
        }
    }

}
