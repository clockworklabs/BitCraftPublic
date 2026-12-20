using BitCraft.GameSystems.AssetManagement;
using System;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using BitCraft.VFX;
using BitCraft;
using SpacetimeDB;

public class VisibleEntityManager : MonoBehaviour
{
    //!!! ADDING NEW ENTITIES !!!
    //Add a new list in LargeTileEntities. Pick capacity that will work for most tiles, don't pick MAXIMUM number of entities - resizing lists isn't too bad, but large lists add up to memory bloat
    //In LargeTileEntities.Reset clear that list and RESET ITS CAPACITY - LargeTileEntities are reused and could bloat memory
    //Write Spawn and Despawn methods
    //Add your entity to OnEntityInsertedInternal. Pay attention to whether or not this entity can be discoverable
    //Add your entity to OnEntityUpdated. For entities that don't animate (like buildings) you can remove and re-spawn them. For players and others that need animations you need to be careful not to despawn them, but to still update their tile
    //Delete your entity in OnEntityDeleted. Note that GameState tables no longer contain this entity, so you need to use data from LargeTileEntities
    //Delete your entities in DisappearTile.
    //If your entity needs to be updated based on an outside event use GameClient table subscriptions - DO NOT use handlers. See BuildingsTable_OnInsert for an example of how construction sites get converted to buildings

    public class LargeTileEntities
    {
#if UNITY_EDITOR //Useful for debugging
        private static int _id = 0;
        public int Id = _id++;
#endif

        public List<ulong> Resources = new List<ulong>(6);
        public List<ulong> Buildings = new List<ulong>(2);
        public List<ulong> Enemies = new List<ulong>(1);
        public List<ulong> Npcs = new List<ulong>(1);
        public List<ulong> Cargos = new List<ulong>(2);
        public List<ulong> DroppedInventories = new List<ulong>(1);
        public List<ulong> Players = new List<ulong>(2);
        public List<ulong> LootChests = new List<ulong>(1);
        public List<ulong> Placeables = new List<ulong>(1);
        public List<ulong> ProjectSites = new List<ulong>(1);
        public List<ulong> Deployables = new List<ulong>(1);

        public void Reset()
        {
            Resources.Clear();
            Buildings.Clear();
            Enemies.Clear();
            Npcs.Clear();
            Cargos.Clear();
            DroppedInventories.Clear();
            Players.Clear();
            LootChests.Clear();
            Placeables.Clear();
            ProjectSites.Clear();
            Deployables.Clear();

            //This prevents memory bloat
            Buildings.Capacity = 2;
            Enemies.Capacity = 1;
            Npcs.Capacity = 1;
            Cargos.Capacity = 2;
            DroppedInventories.Capacity = 1;
            Players.Capacity = 2;
            LootChests.Capacity = 1;
            Placeables.Capacity = 1;
            ProjectSites.Capacity = 1;
            Deployables.Capacity = 1;
        }
    }

    private Dictionary<LargeHexTile, LargeTileEntities> EntitiesMap;
    private LargeTileEntities DistantVisibleEntities;
    private LargeHexTile PlayerCoord;
    private Stack<LargeTileEntities> Pool = new Stack<LargeTileEntities>(256);
    int LastEntityRadius;
    int EntityRadius;
    int DiscoveryRange;
    private readonly HashSet<ulong> PendingPlayerSpawnIds = new HashSet<ulong>();

    public delegate void OnCenterTileChangedDelegate(LargeHexTile previousCenter, LargeHexTile newCenter);

    public static event OnCenterTileChangedDelegate OnCenterTileChanged;

    //Note: Some of these collections (ex. Resources) use coordinate hashes. Normally those would be longs, however since we don't load enough chunks hashes are stored as ints
    //This is a bit of a hack for performance, so don't assume you can convert those hashes into coordinates
    public static event Action<float> OnSpawnResources;

    public static event Action<BuildingState> OnBuildingSpawned;

    public static event Action<BuildingState> OnBuildingDespawning;

    public static event Action<Player> OnPlayerSpawned;

    public static event Action<Player> OnPlayerDespawning;

    public static event Action<EnemyEntity> OnEnemySpawned;

    public static event Action<EnemyEntity> OnEnemyDespawned;

    public static event Action<NpcEntity> OnNPCSpawned;

    public static event Action<Feature> OnTimedResourceSpawned;

    public static event Action<Feature> OnTimedResourceDespawned;


    public Dictionary<ulong /* entity id */, IOutline> AllOutlines { get; } = new Dictionary<ulong, IOutline>();

    public Dictionary<ulong /*entity id */, DeployableEntity> Deployables { get; } =
        new Dictionary<ulong, DeployableEntity>();

    public Dictionary<ulong /*entity id */, Feature> Buildings { get; } = new Dictionary<ulong, Feature>();

    public Dictionary<ulong /*entity id */, EnemyEntity> Enemies { get; } = new Dictionary<ulong, EnemyEntity>();

    public Dictionary<ulong /* entity id */, NpcEntity> Npcs { get; } = new Dictionary<ulong, NpcEntity>();

    private HashSet<ulong /* enemy id */> _enemySpawning = new HashSet<ulong>();

    private HashSet<ulong /* npc id */> _npcSpawning = new HashSet<ulong>();

    private HashSet<ulong /* entity id */> _cargosSpawning = new HashSet<ulong>();

    private HashSet<ulong /* deployable id */> _deployablesSpawning = new HashSet<ulong>();

    private HashSet<ulong /* placeable id */> _placeablesSpawning = new HashSet<ulong>();
    private HashSet<ulong /* building entity id */> _buildingsSpawning = new HashSet<ulong>();


    private HashSet<ulong /* entity id */> _droppedInventorySpawning = new HashSet<ulong>();
    public Dictionary<ulong /* entity id */, DroppedInventoryEntity> DroppedInventories { get; } = new Dictionary<ulong, DroppedInventoryEntity>();

    public Dictionary<ulong /*entity id*/, Player> Players { get; } = new Dictionary<ulong, Player>();

    public Dictionary<SmallHexTile, Feature> Resources { get; } = new Dictionary<SmallHexTile, Feature>();
    public Dictionary<ulong /*entity id*/, Feature> ResourcesByEntityId { get; } = new Dictionary<ulong, Feature>();

    public Dictionary<ulong /*entity id */, Feature> LootChests { get; } = new Dictionary<ulong, Feature>();

    public Dictionary<ulong /*entity id */, Feature> Placeables { get; } = new Dictionary<ulong, Feature>();

    public HashSet<ulong /* entity id */> ProjectSites { get; } = new HashSet<ulong>();

    // Used for performance testing
    private HashSet<int> HiddenResources { get; } = new HashSet<int>();
    private bool HasHiddenResources;

#if UNITY_EDITOR
    [SerializeField]
    public bool showResourceFootprints = false;
#endif

    private IEnumerator _resourceSpawnCoroutine;

    private readonly List<ResourceState> _resourceSpawnQueue = new List<ResourceState>(256);

    public static int ResourceSpawnInvokeSteps = 10;

    private const int UPDATE_VISIBLE_RESOURCES_JOB_SIZE = 9 * 32 * 32 * 9;


    public HashSet<ulong /* entity id */> DiscoverableEntities { get; set; } = new HashSet<ulong>();
    public List<SmallHexTile> DelayedDiscoverableResources { get; set; } = new List<SmallHexTile>();

    //This is an optimization. Most player moves are from a tile to its neighbor.
    //As such we can cache relative offset of tiles that need to appear and disappear based on move direction
    //We don't TECHNICALLY need two arrays as they both store the same data with an offset of 3 indices, but it makes the code more readable and doesn't need that much RAM
    private static LargeHexTile[][] NeighborDiffAppearTiles = new LargeHexTile[6][];
    private static LargeHexTile[][] NeighborDiffDisappearTiles = new LargeHexTile[6][];

    private List<Action> _delayedDelegates = new(); // Currently used to raise vfx events one frame later to resolve execution order problems with playing spawn vfx.

    private void Update()
    {
        for (int i = _delayedDelegates.Count - 1; i >= 0; i--)
        {
            _delayedDelegates[i]?.Invoke();
            _delayedDelegates.RemoveAt(i);
        }
    }

    public VisibleEntityManager()
    {
        EntitiesMap = new Dictionary<LargeHexTile, LargeTileEntities>(256);
        DistantVisibleEntities = new LargeTileEntities();
        for (int i = 0; i < 256; i++)
        {
            Pool.Push(new LargeTileEntities());
        }
    }

    public void EarlyInit()
    {
        UserPrefs.EntityRadius.ValueChanged -= EntityRadius_OnValueChanged;
        FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
        WorldspaceTooltipInput.OnActiveChanged -= WorldspaceTooltipInput_OnActiveChanged;
        UserPrefs.EntityRadius.ValueChanged += EntityRadius_OnValueChanged;
        FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
        WorldspaceTooltipInput.OnActiveChanged += WorldspaceTooltipInput_OnActiveChanged;

        SpacetimeService.conn.Db.LocationState.OnInsert += LocationTable_OnInsert;
        SpacetimeService.conn.Db.LocationState.OnUpdate += LocationTable_OnUpdate;
        SpacetimeService.conn.Db.LocationState.OnBeforeDelete += LocationTable_OnBeforeDelete;

        SpacetimeService.conn.Db.MobileEntityState.OnInsert += MobileEntitiesTable_OnInsert;
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate += MobileEntitiesTable_OnUpdate;
        SpacetimeService.conn.Db.MobileEntityState.OnBeforeDelete += MobileEntitiesTable_OnBeforeDelete;
        SpacetimeService.conn.Db.EnemyMoveEvent.OnInsert += EnemyMoveEvent_OnInsert;
        SpacetimeService.conn.Db.ResourceDepletedEvent.OnInsert += ResourceDepletedEvent_OnInsert;

        SpacetimeService.conn.Db.HealthState.OnUpdate += HealthTable_OnUpdate;
        SpacetimeService.conn.Db.BuildingState.OnUpdate += BuildingsTable_OnUpdate;
        SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += BuildingNicknameState_OnInsert;
        SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += BuildingNicknameState_OnUpdate;
        SpacetimeService.conn.Db.PlayerState.OnInsert += PlayersTable_OnInsert;
        SpacetimeService.conn.Db.PlayerState.OnUpdate += PlayersTable_OnUpdate;
        SpacetimeService.conn.Db.BuildingState.OnInsert += BuildingsTable_OnInsert;
        SpacetimeService.conn.Db.InventoryState.OnInsert += InventoriesTable_OnInsert;
        SpacetimeService.conn.Db.ResourceState.OnInsert += ResourceDeposit_OnInsert;
        SpacetimeService.conn.Db.ResourceState.OnBeforeDelete += ResourceDeposit_OnBeforeDelete;
        SpacetimeService.conn.Db.DeployableStateV2.OnUpdate += DeployablesTable_OnUpdate;
        SpacetimeService.conn.Db.NpcState.OnUpdate += NpcsTable_OnUpdate;
    }

    public void Init(Player localPlayer)
    {
        // Receiving new world, remove all current players
        foreach (var player in Players.Values)
        {
            if (player != null)
            {
                Destroy(player.gameObject);
            }
        }

        Players.Clear();
        PendingPlayerSpawnIds.Clear();
        Players.Add(localPlayer.EntityId, localPlayer);

        EntityRadius = LastEntityRadius = UserPrefs.EntityRadius;
        DiscoveryRange = ParametersDesc.Values.DiscoveryRange;

        RecalculateDiffArrays();

        OnCenterTileChanged?.Invoke(new LargeHexTile(), localPlayer.FloatCoordinates.ParentLargeTile);
    }

    public void Reset()
    {
        DespawnPlayer(Player.LocalEntityId);
        foreach (var oldTile in PlayerCoord.CoordinatesInRadius(EntityRadius))
        {
            DisappearTile(oldTile);
        }
        PlayerCoord = default;
        PendingPlayerSpawnIds.Clear();
    }

    public void OnInitComplete()
    {
        // DAB Note: If there are no resources in view then just finish waiting for resources
        if (_resourceSpawnQueue.Count == 0)
        {
            OnSpawnResources?.Invoke(1);
        }
    }

    private void RecalculateDiffArrays()
    {
        LargeHexTile startTile = new LargeHexTile();
        for (int i = 0; i < 6; i++)
        {
            HexDirection direction = (HexDirection)(i * 2);
            var neighbor = startTile.Neighbor(direction);
            NeighborDiffAppearTiles[i] = LargeHexTile
                .CoordinatesInRadiusSubtract(neighbor, EntityRadius, startTile, EntityRadius).ToArray();
            NeighborDiffDisappearTiles[i] = LargeHexTile
                .CoordinatesInRadiusSubtract(startTile, EntityRadius, neighbor, EntityRadius).ToArray();
        }
    }

    #region Events

    private void EntityRadius_OnValueChanged(int newValue)
    {
        EntityRadius = newValue;
        RecalculateDiffArrays();
        OnPlayerMoved(PlayerCoord, PlayerCoord, LastEntityRadius, EntityRadius);
    }

    private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
    {
        AddOffsetToFeatures(Resources.Values);
        AddOffsetToFeatures(Buildings.Values);
        AddOffsetToFeatures(LootChests.Values);
        AddOffsetToFeatures(Placeables.Values);
        AddOffsetToMonoBehaviours(Enemies.Values);
        AddOffsetToMonoBehaviours(Npcs.Values);
        AddOffsetToMonoBehaviours(DroppedInventories.Values);
        AddOffsetToMonoBehaviours(Deployables.Values);

        foreach (var player in Players.Values)
        {
            if (player != null && player.transform.parent == null)
            {
                player.transform.position += offsetDelta;
            }
        }

        return;

        void AddOffsetToFeatures(IEnumerable<Feature> dictionary)
        {
            foreach (var feature in dictionary)
            {
                feature?.SetRootPosition(feature.GetRootPosition() + offsetDelta);
            }
        }

        void AddOffsetToMonoBehaviours(IEnumerable<MonoBehaviour> dictionary)
        {
            foreach (var monoBehaviour in dictionary)
            {
                if (monoBehaviour != null)
                {
                    monoBehaviour.transform.position += offsetDelta;
                }
            }
        }
    }

    private void LocationTable_OnInsert(EventContext dbEvent, LocationState insertedValue)
    {
        OnEntityInserted(insertedValue.EntityId, insertedValue.SmallHexTileCoordinates);
    }

    private void LocationTable_OnUpdate(EventContext dbEvent, LocationState oldValue, LocationState newValue)
    {
        OnEntityUpdated(newValue.EntityId, oldValue.SmallHexTileCoordinates, newValue.SmallHexTileCoordinates);
    }

    private void LocationTable_OnBeforeDelete(EventContext dbEvent, LocationState deletedValue)
    {
        if (ResourcesByEntityId.ContainsKey(deletedValue.EntityId))
        {
            return;
        }

        OnEntityDeleted(deletedValue.EntityId, deletedValue.SmallHexTileCoordinates, false);
    }

    private void MobileEntitiesTable_OnInsert(EventContext dbEvent, MobileEntityState insertedValue)
    {
        OnEntityInserted(insertedValue.EntityId, insertedValue.Location);
    }

    private void MobileEntitiesTable_OnUpdate(EventContext dbEvent, MobileEntityState oldValue, MobileEntityState newValue)
    {
        if (Player.IsLocal(newValue.EntityId))
        {
            return;
        }

        OnEntityUpdated(dbEvent, newValue.EntityId, oldValue.Location, newValue.Location);
    }

    private void MobileEntitiesTable_OnBeforeDelete(EventContext dbEvent, MobileEntityState deletedValue)
    {
        OnEntityDeleted(deletedValue.EntityId, deletedValue.Location);
    }

    private void EnemyMoveEvent_OnInsert(EventContext _, EnemyMoveEvent moveEvent)
    {
        if (Enemies.TryGetValue(moveEvent.Request.EntityId, out var enemy))
        {
            enemy.InitMovement(new Reducer.EnemyMove(moveEvent.Request));
        }
    }

    private void ResourceDepletedEvent_OnInsert(EventContext _, ResourceDepletedEvent resourceDepletedEvent)
    {
        Players.TryGetValue(resourceDepletedEvent.PlayerEntityId, out var player);
        VfxEvents.RaiseExtractDepleted(resourceDepletedEvent.ResourceEntityId, resourceDepletedEvent.PlayerEntityId, player);

        OnEntityDeleted(
            resourceDepletedEvent.ResourceEntityId,
            resourceDepletedEvent.Location,
            true,
            resourceDepletedEvent.ShowTimeLeft);
    }

    private void ResourceDeposit_OnBeforeDelete(EventContext _, ResourceState deletedValue)
    {
        var entityId = deletedValue.EntityId;
        if (!LocationState.TryGet(entityId, out var locationState))
        {
            return;
        }

        var location = locationState.SmallHexTileCoordinates;
        var showTimeLeft = deletedValue.Resource?.ShowTimeLeft ?? true;
        _delayedDelegates.Add(() =>
        {
            if (ResourcesByEntityId.ContainsKey(entityId))
            {
                OnEntityDeleted(entityId, location, false, showTimeLeft);
            }
        });
    }

    private void HealthTable_OnUpdate(EventContext dbEvent, HealthState oldValue, HealthState newValue)
    {
        if (WorldspaceTooltipInput.IsActive && BuildingState.TryGet(newValue.EntityId, out var building))
        {
            var coord = GameState.Coordinates(newValue.EntityId);
            var entities = GetTileEntities(coord.ParentLargeTile);
            // The building may still be waiting for its model to load.
            if (entities != null && Buildings.TryGetValue(newValue.EntityId, out var buildingFeature))
            {
                UpdateBuildingCanvas(buildingFeature, newValue.EntityId,
                    BuildingDesc.Get(building.BuildingDescriptionId), newValue);
            }
        }
    }

    private void BuildingsTable_OnUpdate(EventContext dbEvent, BuildingState oldValue, BuildingState newValue)
    {
        var coord = GameState.Coordinates(newValue.EntityId);
        var entities = GetTileEntities(coord.ParentLargeTile);
        if (entities != null)
        {
            if (oldValue.Direction != newValue.Direction)
            {
                UpdateBuildingPosition(newValue, coord);
            }
        }
    }

    private void BuildingNicknameState_OnInsert(EventContext context, BuildingNicknameState row)
    {
        var coord = GameState.Coordinates(row.EntityId);
        var entities = GetTileEntities(coord.ParentLargeTile);
        if (entities != null)
        {
            if (Buildings.TryGetValue(row.EntityId, out var feature))
            {
                feature.Model.GetComponent<BuildingEntity>().OnBuildingNicknameStateUpdate(null, row);
            }
        }
    }

    private void BuildingNicknameState_OnUpdate(EventContext dbEvent, BuildingNicknameState oldValue, BuildingNicknameState newValue)
    {
        var coord = GameState.Coordinates(newValue.EntityId);
        var entities = GetTileEntities(coord.ParentLargeTile);
        if (entities != null)
        {
            if (oldValue.Nickname != newValue.Nickname && Buildings.TryGetValue(newValue.EntityId, out var feature))
            {
                feature.Model.GetComponent<BuildingEntity>().OnBuildingNicknameStateUpdate(oldValue, newValue);
            }
        }
    }

    private void PlayersTable_OnInsert(EventContext dbEvent, PlayerState insertedValue)
    {
        if (insertedValue.EntityId == Player.LocalEntityId || !insertedValue.SignedIn)
        {
            return;
        }

        if (MobileEntityState.TryGet(insertedValue.EntityId, out var mobileEntity))
        {
            OnEntityInserted(insertedValue.EntityId, mobileEntity.Location);
        }
    }

    private void PlayersTable_OnUpdate(EventContext dbEvent, PlayerState oldValue, PlayerState newValue)
    {
        if (newValue.EntityId == Player.LocalEntityId)
        {
            return;
        }

        if (newValue.SignedIn && !Players.ContainsKey(newValue.EntityId) &&
            MobileEntityState.TryGet(newValue.EntityId, out var mobileEntity))
        {
            OnEntityInserted(newValue.EntityId, mobileEntity.Location);
        }
        else if (oldValue.SignedIn && !newValue.SignedIn)
        {
            PendingPlayerSpawnIds.Remove(newValue.EntityId);
            OnEntityDeleted(newValue.EntityId, GameState.CoordinatesFloat(newValue.EntityId));
        }
    }

    private void BuildingsTable_OnInsert(EventContext dbEvent, BuildingState insertedValue)
    {
        var coord = GameState.Coordinates(insertedValue.EntityId);
        var entities = GetTileEntities(coord.ParentLargeTile);
        if (entities == null)
        {
            return;
        }

        if (entities.ProjectSites.Contains(insertedValue.EntityId))
        {
            //Project site turning into building
            OnEntityDeleted(insertedValue.EntityId, coord, false);
            OnEntityInserted(insertedValue.EntityId, coord);
        }
    }

    private void ResourceDeposit_OnInsert(EventContext dbEvent, ResourceState insertedValue)
    {
        if (!LocationState.TryGet(insertedValue.EntityId, out var location))
        {
            // The location insert will handle spawning if it arrives after the resource.
            return;
        }

        var coord = location.SmallHexTileCoordinates;
        var entities = IsDistantVisibleEntity(insertedValue.EntityId)
            ? DistantVisibleEntities
            : GetTileEntities(coord.ParentLargeTile);
        if (entities == null)
        {
            return;
        }

        if (entities.ProjectSites.Contains(insertedValue.EntityId))
        {
            //Project site turning into resource deposit
            OnEntityDeleted(insertedValue.EntityId, coord, false);
        }

        // A distant entity's location can already be cached when its resource row arrives.
        OnEntityInserted(insertedValue.EntityId, coord);
    }

    private void InventoriesTable_OnInsert(EventContext dbEvent, InventoryState insertedValue)
    {
        TrySpawnPendingPlayer(insertedValue.OwnerEntityId, insertedValue.CargoIndex);
    }

    private void TrySpawnPendingPlayer(ulong entityId, int cargoIndex)
    {
        if (cargoIndex != 0 || !PendingPlayerSpawnIds.Contains(entityId) ||
            !MobileEntityState.TryGet(entityId, out var mobileEntity))
        {
            return;
        }

        OnEntityInserted(entityId, mobileEntity.Location);
    }

    private void DeployablesTable_OnUpdate(EventContext dbEvent, DeployableStateV2 oldValue, DeployableStateV2 newValue)
    {
        MobileEntityState.TryGet(newValue.EntityId, out var mes);
        bool isInstanced = Deployables.ContainsKey(newValue.EntityId);
        bool isVisible = mes != null && EntityIsVisible(mes.Location.ParentSmallTile);
        bool modelChanged = oldValue.EffectiveModelAddress != newValue.EffectiveModelAddress;

        if ((newValue.Hidden || mes == null /* not deployed*/) && isInstanced)
        {
            DespawnDeployable(newValue.EntityId);
        }
        else if (!newValue.Hidden && !isInstanced && isVisible)
        {
            SpawnDeployable(newValue.EntityId, newValue);
        }
        else if (!newValue.Hidden && isInstanced && isVisible && modelChanged)
        {
            DespawnDeployable(newValue.EntityId);
            SpawnDeployable(newValue.EntityId, newValue);
        }
    }

    private void NpcsTable_OnUpdate(EventContext context, NpcState oldRow, NpcState newRow)
    {
        if (oldRow.Direction != newRow.Direction && Npcs.TryGetValue(newRow.EntityId, out var npcEntity))
        {
            npcEntity.FacingHexDirection = (HexDirection)newRow.Direction;
        }
    }

    private void WorldspaceTooltipInput_OnActiveChanged(bool isActive)
    {
        foreach (var (entityId, feature) in Buildings)
        {
            if (!isActive)
            {
                feature.HideHealthbar();
                continue;
            }

            if (!BuildingState.TryGet(entityId, out var buildingState) ||
                !BuildingDesc.TryGet(buildingState.BuildingDescriptionId, out var building) ||
                !HealthState.TryGet(entityId, out var healthState))
            {
                feature.HideHealthbar();
                continue;
            }

            UpdateBuildingCanvas(feature, entityId, building, healthState);
        }
    }

    #endregion

    private void OnEntityInserted(ulong key, FloatHexTile coord)
    {
        if (!EntityIsVisible(coord, PlayerCoord, LastEntityRadius)) //Optimize
        {
            return;
        }
        OnEntityInsertedInternal(key, coord);
    }

    private void OnEntityInserted(ulong key, SmallHexTile coord)
    {
        if (IsDistantVisibleEntity(key))
        {
            OnEntityInsertedInternal(key, coord, DistantVisibleEntities);
        }
        else if (EntityIsVisible(coord, PlayerCoord, LastEntityRadius)) //Optimize
        {
            OnEntityInsertedInternal(key, coord, GetTileEntities(coord.ParentLargeTile));
        }
    }

    private void OnEntityInsertedInternal(ulong key, FloatHexTile coord)
    {
        var tile = GetTileEntities(coord.ParentLargeTile);

        if (EnemyState.TryGet(key, out var enemy))
        {
            if (tile.Enemies.Contains(key))
            {
                return; //Already spawned
            }
            tile.Enemies.Add(key);
            SpawnEnemy(enemy, key);
            if (!Discovery.DiscoveredEnemy((EnemyType)enemy.Description.EnemyType))
            {
                DiscoverableEntities.Add(key);
            }
        }
        else if (NpcState.TryGet(key, out var npc))
        {
            if (tile.Npcs.Contains(key))
            {
                return; //Already spawned
            }
            tile.Npcs.Add(key);
            if (!Discovery.DiscoveredNpc(npc.NpcType))
            {
                DiscoverableEntities.Add(key);
            }

            SpawnNpc(npc, key);
        }
        else if (PlayerState.TryGet(key, out var player) && player.SignedIn)
        {
            TrySpawnPlayer(player, tile);
        }
        else if (DeployableStateV2.TryGet(key, out var deployable))
        {
            if (tile.Deployables.Contains(key))
            {
                return; //Already spawned
            }
            tile.Deployables.Add(key);
            if (deployable.Hidden) return;
            SpawnDeployable(key, deployable);
            if (!Discovery.DiscoveredDeployable(deployable.DeployableDescriptionId))
            {
                DiscoverableEntities.Add(key);
            }
        }
    }

    private void TrySpawnPlayer(PlayerState player, LargeTileEntities tile)
    {
        if (Players.ContainsKey(player.EntityId))
        {
            PendingPlayerSpawnIds.Remove(player.EntityId);
            return;
        }

        // Player inventory rows may arrive after the player and mobile-entity rows in separate subscriptions.
        if (InventoryState.GetAllByOwner(player.EntityId) == null)
        {
            PendingPlayerSpawnIds.Add(player.EntityId);
            return;
        }

        SpawnPlayer(player);
        if (Players.ContainsKey(player.EntityId))
        {
            if (!tile.Players.Contains(player.EntityId))
            {
                tile.Players.Add(player.EntityId);
            }
            PendingPlayerSpawnIds.Remove(player.EntityId);
        }
    }


    private void OnEntityInsertedInternal(ulong key, SmallHexTile coord, LargeTileEntities tile)
    {
        if (ResourceState.TryGet(key, out var resource) &&
            (!HasHiddenResources || !HiddenResources.Contains(resource.ResourceId)))
        {
            if (tile.Resources.Contains(key))
            {
                return; // Already spawned or queued by the location/resource insert.
            }

            tile.Resources.Add(key);
            _resourceSpawnQueue.Add(resource);
            if (!Discovery.DiscoveredResource(resource.ResourceId))
            {
                DelayedDiscoverableResources.Add(coord);
            }

            if (_resourceSpawnCoroutine == null)
            {
                _resourceSpawnCoroutine = Zilean.StartAggressiveRoutine(ProcessResourceSpawnQueue());
            }
        }
        else if (BuildingState.TryGet(key, out var building))
        {
            tile.Buildings.Add(key);
            SpawnBuilding(building, coord);
            if (EntityIsVisible(coord, PlayerCoord, DiscoveryRange) &&
                !Discovery.DiscoveredBuilding(building.BuildingDescriptionId))
            {
                DiscoverableEntities.Add(key);
            }
        }
        else if (DroppedInventoryState.TryGet(key, out var droppedInventory))
        {
            tile.DroppedInventories.Add(key);
            SpawnDroppedInventory(key);
            if (Discovery.CanDiscoverEntity(key, true))
            {
                DiscoverableEntities.Add(key);
            }
        }
        else if (LootChestState.TryGet(key, out var lootChest))
        {
            tile.LootChests.Add(key);
            SpawnLootChest(lootChest, coord);
            if (Discovery.CanDiscoverEntity(key, true))
            {
                DiscoverableEntities.Add(key);
            }
        }
        else if (PavedTileState.TryGet(key, out var pavedTile))
        {
            if (!Discovery.DiscoveredPaving(pavedTile.TileTypeId))
            {
                DiscoverableEntities.Add(key);
            }
        }
        else if (ProjectSiteState.TryGet(key, out var projectSite))
        {
            if (projectSite.ConstructionRecipeId != 0 && !Discovery.DiscoveredConstruction(projectSite.ConstructionRecipeId))
            {
                DiscoverableEntities.Add(key);
            }
            if (projectSite.ResourcePlacementRecipeId != 0 && !Discovery.DiscoveredResourcePlacement(projectSite.ResourcePlacementRecipeId))
            {
                DiscoverableEntities.Add(key);
            }

            tile.ProjectSites.Add(key);
            SpawnProjectSite(key);
        }
        else if (PlaceableState.TryGet(key, out var placeable))
        {
            tile.Placeables.Add(key);
            SpawnPlaceable(placeable, coord);
        }
    }

    private void OnEntityUpdated(EventContext dbEvent, ulong key, FloatHexTile oldCoord, FloatHexTile newCoord)
    {
        if (!EntityIsVisible(oldCoord, PlayerCoord, LastEntityRadius) &&
            !EntityIsVisible(newCoord, PlayerCoord, LastEntityRadius)) //Optimize
        {
            return;
        }

        var oldTile = GetTileEntities(oldCoord.ParentLargeTile);
        var newTile = GetTileEntities(newCoord.ParentLargeTile);

        if (EnemyState.TryGet(key, out var enemy))
        {
            if (oldTile == null || newTile == null)
            {
                if (oldTile == null)
                {
                    SpawnEnemy(enemy, key);
                    newTile?.Enemies.Add(key);
                }
                else
                {
                    DespawnEnemy(key);
                    oldTile?.Enemies.Remove(key);
                }
            }
            else
            {
                oldTile.Enemies.Remove(key);
                newTile.Enemies.Add(key);
            }
        }
        else if (NpcState.TryGet(key, out var npc))
        {
            DespawnNpc(key);
            SpawnNpc(npc, key);
            oldTile?.Npcs.Remove(key);
            newTile?.Npcs.Add(key);
        }
        else if (PlayerState.TryGet(key, out var player))
        {
            if (player.SignedIn && !Players.ContainsKey(key))
            {
                // A MES update can arrive before the player and inventory state used to render it.
                // Use the normal insertion path so it either spawns now or waits for the inventory.
                OnEntityInserted(key, newCoord);
                return;
            }

            if (oldTile == null || newTile == null)
            {
                if (oldTile == null)
                {
                    SpawnPlayer(player);
                    newTile?.Players.Add(key);
                }
                else
                {
                    DespawnPlayer(key);
                    oldTile?.Players.Remove(key);
                }
            }
            else if (oldTile != newTile)
            {
                if (oldTile.Players.Remove(key))
                {
                    newTile.Players.Add(key);
                }
            }
        }
        else if (DeployableStateV2.TryGet(key, out var deployable))
        {
            if (oldTile == null || newTile == null)
            {
                if (oldTile == null)
                {
                    SpawnDeployable(key, deployable);
                    newTile?.Deployables.Add(key);
                }
                else
                {
                    DespawnDeployable(key);
                    oldTile?.Deployables.Remove(key);
                }
            }
            else
            {
                oldTile.Deployables.Remove(key);
                newTile.Deployables.Add(key);
            }
        }
    }

    private void OnEntityUpdated(ulong key, SmallHexTile oldCoord, SmallHexTile newCoord)
    {
        if (!EntityIsVisible(oldCoord, PlayerCoord, LastEntityRadius) &&
            !EntityIsVisible(newCoord, PlayerCoord, LastEntityRadius)) //Optimize
        {
            return;
        }

        var oldTile = GetTileEntities(oldCoord.ParentLargeTile);
        var newTile = GetTileEntities(newCoord.ParentLargeTile);
        if (ResourceState.TryGet(key, out var resource))
        {
            //Resources don't move
            Debug.LogError("Resource moved");
        }
        else if (BuildingState.TryGet(key, out var building))
        {
            if (oldTile == null || newTile == null)
            {
                if (oldTile == null)
                {
                    SpawnBuilding(building, newCoord);
                    newTile?.Buildings.Add(key);
                }
                else
                {
                    DespawnBuilding(key);
                    oldTile?.Buildings.Remove(key);
                }
            }
            else
            {
                UpdateBuildingPosition(building, newCoord);
                oldTile.Buildings.Remove(key);
                newTile.Buildings.Add(key);
            }
        }
        else if (DroppedInventoryState.TryGet(key, out var droppedInventory))
        {
            DespawnDroppedInventory(key);
            SpawnDroppedInventory(key);
            oldTile?.DroppedInventories.Remove(key);
            newTile?.DroppedInventories.Add(key);
        }
        else if (LootChestState.TryGet(key, out var lootChest))
        {
            DespawnLootChest(key);
            SpawnLootChest(lootChest, newCoord);
            oldTile?.LootChests.Remove(key);
            newTile?.LootChests.Add(key);
        }
        else if (ProjectSiteState.TryGet(key, out var projectSite))
        {
            DespawnProjectSite(key);
            SpawnProjectSite(key);
            oldTile?.ProjectSites.Remove(key);
            newTile?.ProjectSites.Add(key);
        }
        else if (PlaceableState.TryGet(key, out var placeable))
        {
            if (oldTile == null || newTile == null)
            {
                if (oldTile == null)
                {
                    SpawnPlaceable(placeable, newCoord);
                    newTile?.Placeables.Add(key);
                }
                else
                {
                    DespawnPlaceable(key);
                    oldTile?.Placeables.Remove(key);
                }
            }
            else
            {
                oldTile.Placeables.Remove(key);
                newTile.Placeables.Add(key);
            }
        }
    }

    private void OnEntityDeleted(ulong key, FloatHexTile coord)
    {
        PendingPlayerSpawnIds.Remove(key);

        if (!EntityIsVisible(coord, PlayerCoord, LastEntityRadius))
        {
            return;
        }

        var tile = GetTileEntities(coord.ParentLargeTile);
        if (tile == null)
        {
            return;
        }

        if (tile.Enemies.Remove(key))
        {
            DespawnEnemy(key);
        }
        else if (tile.Npcs.Remove(key))
        {
            DespawnNpc(key);
        }
        else if (tile.Players.Remove(key))
        {
            DespawnPlayer(key);
        }
        else if (tile.Deployables.Remove(key))
        {
            DespawnDeployable(key);
        }
    }

    private void OnEntityDeleted(ulong key, SmallHexTile coord, bool allowDespawnAnimation, bool? showTimeLeft = null)
    {
        LargeTileEntities tile;

        if (IsDistantVisibleEntity(key))
        {
            tile = DistantVisibleEntities;
        }
        else if (EntityIsVisible(coord, PlayerCoord, LastEntityRadius)) //Optimize
        {
            tile = GetTileEntities(coord.ParentLargeTile);
        }
        else
        {
            return;
        }

        if (tile.Resources.Remove(key))
        {
            DespawnResource(coord, key, allowDespawnAnimation, showTimeLeft);
        }
        if (tile.Buildings.Remove(key))
        {
            DespawnBuilding(key);
        }
        else if (tile.DroppedInventories.Remove(key))
        {
            DespawnDroppedInventory(key);
        }
        else if (tile.LootChests.Remove(key))
        {
            DespawnLootChest(key);
        }
        else if (tile.ProjectSites.Remove(key))
        {
            DespawnProjectSite(key);
        }
        else if (tile.Placeables.Remove(key))
        {
            DespawnPlaceable(key);
        }
    }

    public void DisappearTile(LargeHexTile coord)
    {
        var entities = GetTileEntities(coord);
        if (entities == null)
        {
            return;
        }

        try
        {
            foreach (var resource in entities.Resources)
            {
                DespawnResource(GameState.Coordinates(resource), resource, false);
            }

            foreach (var building in entities.Buildings)
            {
                DespawnBuilding(building);
            }

            foreach (var enemy in entities.Enemies)
            {
                DespawnEnemy(enemy);
            }

            foreach (var npc in entities.Npcs)
            {
                DespawnNpc(npc);
            }

            foreach (var droppedInventory in entities.DroppedInventories)
            {
                DespawnDroppedInventory(droppedInventory);
            }

            foreach (var player in entities.Players)
            {
                DespawnPlayer(player);
            }

            foreach (var lootChest in entities.LootChests)
            {
                DespawnLootChest(lootChest);
            }

            foreach (var projectSite in entities.ProjectSites)
            {
                DespawnProjectSite(projectSite);
            }

            foreach (var placeable in entities.Placeables)
            {
                DespawnPlaceable(placeable);
            }

            foreach (var deployable in entities.Deployables)
            {
                DespawnDeployable(deployable);
            }
        }
        catch (Exception e)
        {
            Debug.LogError("VEM crashed while disappearing a tile. This will lead to issues");
            Debug.LogException(e);
        }

        entities.Reset();

        EntitiesMap.Remove(coord);
        Pool.Push(entities);
        //Debug.LogError("Appear " + x + ", " + z);
    }

    public void AppearTile(LargeHexTile coord)
    {
        //Debug.LogError("Appear " + coord.Coordinates.X + ", " + coord.Coordinates.Z);
        LargeTileEntities tile;
        if (Pool.Count == 0)
        {
            tile = new LargeTileEntities();
        }
        else
        {
            tile = Pool.Pop();
        }
#if UNITY_EDITOR
        if (EntitiesMap.TryGetValue(coord, out var _))
        {
            throw new Exception("VEM broke");
        }
#endif
        EntitiesMap.Add(coord, tile);

        if (LocationState.TryGetEntitiesOnLargeTile(coord, out var lEntities))
        {
            foreach (var loc in lEntities)
            {
                if (!IsDistantVisibleEntity(loc.Item1))
                {
                    OnEntityInsertedInternal(loc.Item1, loc.Item2, GetTileEntities(loc.Item2.ParentLargeTile));
                }
            }
        }

        if (MobileEntityState.TryGetEntitiesOnLargeTile(coord, out var meEntities))
        {
            foreach (var loc in meEntities)
            {
                if (loc.Item1 != Player.LocalEntityId)
                {
                    OnEntityInsertedInternal(loc.Item1, loc.Item2);
                }
            }
        }
    }

    public void OnPlayerMoved()
    {
        OnPlayerMoved(PlayerCoord, Player.Local.FloatCoordinates.ParentLargeTile);
    }

    public void OnPlayerMoved(LargeHexTile oldCoord, LargeHexTile newCoord, int oldEntityRadius = -1,
        int newEntityRadius = -1)
    {
        //System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        //sw.Start();

        if (oldCoord == newCoord && oldEntityRadius == newEntityRadius)
        {
            return;
        }

        oldEntityRadius = oldEntityRadius == -1 ? LastEntityRadius : oldEntityRadius;
        newEntityRadius = newEntityRadius == -1 ? EntityRadius : newEntityRadius;

        PlayerCoord = newCoord;
        LastEntityRadius = newEntityRadius;

        if (oldCoord.Dimension != newCoord.Dimension ||
            oldCoord.DistanceTo(newCoord) > oldEntityRadius + newEntityRadius)
        {
            //Complete refresh
            foreach (var oldTile in oldCoord.CoordinatesInRadius(oldEntityRadius))
            {
                DisappearTile(oldTile);
            }

            foreach (var newTile in newCoord.CoordinatesInRadius(newEntityRadius))
            {
                AppearTile(newTile);
            }

            OnCenterTileChanged?.Invoke(oldCoord, newCoord);
            return;
        }

        IEnumerable<LargeHexTile> disappearEnum;
        IEnumerable<LargeHexTile> appearEnum;
        if (oldEntityRadius == newEntityRadius && oldCoord.DistanceTo(newCoord) == 1)
        {
            //See comment above NeighborDiffAppearTiles for why this is like this
            var direction = oldCoord.Coordinates.DirectionOfNeighbor(newCoord.Coordinates);
            disappearEnum = NeighborDiffDisappearTiles[(int)direction / 2]
                .Select(a => new LargeHexTile(a.Coordinates + oldCoord.Coordinates));
            appearEnum = NeighborDiffAppearTiles[(int)direction / 2]
                .Select(a => new LargeHexTile(a.Coordinates + oldCoord.Coordinates));
        }
        else
        {
            disappearEnum =
                LargeHexTile.CoordinatesInRadiusSubtract(oldCoord, oldEntityRadius, newCoord, newEntityRadius);
            appearEnum = LargeHexTile.CoordinatesInRadiusSubtract(newCoord, newEntityRadius, oldCoord, oldEntityRadius);
        }

        //Remove tiles that are outside of render area
        foreach (var tile in disappearEnum)
        {
            var disappearedTile = tile;
            disappearedTile.Coordinates.Dimension = newCoord.Dimension;
            DisappearTile(disappearedTile);
        }

        //Add tiles that got into render area
        foreach (var tile in appearEnum)
        {
            var appearedTile = tile;
            appearedTile.Coordinates.Dimension = newCoord.Dimension;
            AppearTile(appearedTile);
        }

        //sw.Stop();
        //Debug.LogError(sw.ElapsedMilliseconds);

        if (oldCoord != newCoord)
        {
            OnCenterTileChanged?.Invoke(oldCoord, newCoord);
        }
    }

    public LargeTileEntities GetTileEntities(LargeHexTile tile)
    {
        EntitiesMap.TryGetValue(tile, out var r);
        return r;
    }


    public void OnTileTerraformed(LargeHexTile tile)
    {
        var entities = GetTileEntities(tile);
        if (entities == null)
        {
            return;
        }

        //No resources on tile, only digsite and mobile entities / loot
        foreach (var building in entities.Buildings)
        {
            UpdateBuildingPosition(BuildingState.Get(building), GameState.Coordinates(building));
        }
    }

    public void ForceRefresh()
    {
        OnPlayerMoved(PlayerCoord, PlayerCoord, newEntityRadius: 0);
        OnPlayerMoved(PlayerCoord, PlayerCoord);
    }

    public void Clear(bool despawnLocalPlayer = true)
    {
        OnPlayerMoved(PlayerCoord, PlayerCoord, newEntityRadius: 0);

        if (despawnLocalPlayer && Player.Local != null)
        {
            DespawnPlayer(Player.LocalEntityId);
        }
    }

    public void UpdateVisibleResources()
    {
        //TODO hidden resources
    }


    #region PlayerActionController querries

    public List<Player> PlayersOn(SmallHexTile coordinates)
    {
        var players = new List<Player>();
        foreach (var player in Players.Values)
        {
            if (player.SmallHexTileCoordinates == coordinates)
            {
                players.Add(player);
            }
        }

        return players;
    }

    public List<EnemyEntity> EnemiesOn(SmallHexTile coordinates)
    {
        var coord = coordinates;
        var enemies = new List<EnemyEntity>();
        foreach (var (entityId, enemy) in Enemies)
        {
            if (GameState.CoordinatesFloat(entityId).ParentSmallTile == coord)
            {
                enemies.Add(enemy);
            }
        }

        return enemies;
    }

    public NpcEntity NpcOn(SmallHexTile coordinates)
    {
        foreach (var (entityId, npc) in Npcs)
        {
            if (MobileEntityState.TryGet(entityId, out var location))
            {
                if (location.Location.ParentSmallTile == coordinates && npc.State != null)
                {
                    return npc;
                }
            }
        }

        return null;
    }

    public DeployableEntity DeployableOn(SmallHexTile coordinates, bool prioritizeLocalPlayerDeployable = true)
    {
        var found = false;
        DeployableEntity firstDeployable = null;
        foreach (var deployable in Deployables.Values)
        {
            if (!deployable.TryGetCoordinates(out var deployableCoordinates) ||
                deployableCoordinates.ParentSmallTile != coordinates)
            {
                continue;
            }

            if (!prioritizeLocalPlayerDeployable || deployable.State?.OwnerId == Player.LocalEntityId)
            {
                return deployable;
            }

            if (!found)
            {
                found = true;
                firstDeployable = deployable;
            }
        }

        return firstDeployable;
    }

    public Feature PlaceableOn(SmallHexTile coordinates)
    {
        if (PlaceableState.TryGetAtLocation(coordinates, out var placeable) &&
            Placeables.TryGetValue(placeable.EntityId, out var feature))
        {
            return feature;
        }

        return null;
    }

    public List<DeployableEntity> DeployablesOn(SmallHexTile coordinates)
    {
        var deployables = new List<DeployableEntity>();

        foreach (var deployable in Deployables.Values)
        {
            if (!deployable.TryGetCoordinates(out var deployableCoordinates) ||
                deployableCoordinates.ParentSmallTile != coordinates)
            {
                continue;
            }

            deployables.Add(deployable);
        }

        return deployables;
    }

    public List<DroppedInventoryEntity> DroppedInventoriesOn(SmallHexTile coordinates)
    {
        var droppedInventories = new List<DroppedInventoryEntity>();

        foreach (var (entityId, droppedInventory) in DroppedInventories)
        {
            if (LocationState.TryGet(entityId, out var location))
            {
                if (location.SmallHexTileCoordinates == coordinates)
                {
                    if (droppedInventory.IsOwner())
                    {
                        // Owned inventory always come first.
                        droppedInventories.Insert(0, droppedInventory);
                    }
                    else if (droppedInventory.CanInteractWith())
                    {
                        if (droppedInventories.Count == 0 || !droppedInventories[0].IsOwner())
                        {
                            // No inventory yet or non-owned on head. This comes first.
                            droppedInventories.Insert(0, droppedInventory);
                        }
                        else
                        {
                            // Head of inventory is owned, so this comes second.
                            droppedInventories.Insert(1, droppedInventory);
                        }
                    }
                    else
                    {
                        // Non interactible inventory, push it to the end
                        droppedInventories.Add(droppedInventory);
                    }
                }
            }
        }

        return droppedInventories;
    }

    #endregion


    #region Spawn / despawn

    private void SpawnPlayer(PlayerState state)
    {
        if (Player.Local != null && Player.IsLocal(state.EntityId))
        {
            Debug.LogError("Already have a player");
            return;
        }

        var newPlayer = Instantiate(GameAssetManager.PlayerModel, transform, true);
        newPlayer.EntityId = state.EntityId;
        newPlayer.Init();
        Players[state.EntityId] = newPlayer;

        newPlayer.RefreshPosition();
        newPlayer.InitMovement();

        if (newPlayer.Deployable != null)
        {
            // A boarded player spawned after its deployable, we need to board it.
            var mounting = MountingState.Get(state.EntityId);
            newPlayer.Deployable.Board(newPlayer, mounting.DeployableSlot);
        }

        OnPlayerSpawned?.Invoke(newPlayer);
    }

    private void DespawnPlayer(ulong id)
    {
        if (Players.TryGetValue(id, out var player))
        {
            OnPlayerDespawning?.Invoke(player);
            try //AnimationController does a table lookup and can throw exceptions if table has already been cleared (when transfering modules)
            {
                player.CancelAllAnimations();
            }
            catch (Exception e)
            {
                Log.Warning(e);
            }
            Players.Remove(id);
            Destroy(player.gameObject);
        }
        else
        {
            Debug.LogError(
                $"Player with entity ID {id} is no longer mapped and couldn't be deleted. Parsing all players in the scene.");
            var players = FindObjectsOfType<Player>();
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i].EntityId == id)
                {
                    OnPlayerDespawning?.Invoke(players[i]);
                    Destroy(players[i].gameObject);
                    break;
                }
            }
        }
    }

    private void SpawnProjectSite(ulong entityId)
    {
        ProjectSites.Add(entityId);
        ProjectSiteEntity.Create(entityId);
        var footprints = SpacetimeService.conn.Db.FootprintTileState.OwnerEntityId.Filter(entityId)
            .Where(tile => tile.FootprintType != FootprintType.Perimeter)
            .Select(tile => GameState.Coordinates(tile.EntityId)).ToArray();

        BorderRenderer.BorderAddTiles(entityId, footprints);
        BorderRenderer.SetBorderTypeGetter(
            entityId, () => BorderRenderer.BorderType.ProjectSite);
        BorderRenderer.IncrementBorderVisibilityCounter(entityId);
    }

    private void DespawnProjectSite(ulong entityId)
    {
        ProjectSites.Remove(entityId);
        BorderRenderer.RemoveBorder(entityId);
        ProjectSiteEntity.Destroy(entityId);
    }

    private void SpawnDeployable(ulong entityId, DeployableStateV2 state)
    {
        var deployableDesc = DeployableDesc.Get(state.DeployableDescriptionId);
        var modelAddress = state.EffectiveModelAddress;
        _deployablesSpawning.Add(entityId);
        AddressableAssetsManager.LoadPrefab(modelAddress, prefab =>
        {
            if (!_deployablesSpawning.Remove(entityId))
            {
                return; //Deployable disappeared before prefab loaded
            }

            if (prefab == null)
            {
                Debug.LogError($"No prefab for deployable {modelAddress} (entity id {entityId})");
                return;
            }

            DeployableEntity deployable = Instantiate(prefab).GetComponent<DeployableEntity>();
            if (deployable == null)
            {
                Debug.LogError($"Deployable {deployableDesc.Id} - {deployableDesc.Name} is missing DeployableEntity component (entity id {entityId})");
                return;
            }
            deployable.Init(entityId, state);
            deployable.InitMovement();
            Deployables[entityId] = deployable;
            AllOutlines[entityId] = deployable;
        });
    }

    private void DespawnDeployable(ulong entityId)
    {
        _deployablesSpawning.Remove(entityId);
        if (!Deployables.Remove(entityId, out var deployable))
        {
            return;
        }

        VfxEvents.RaiseDeployableDespawnEvent(entityId);

        // Remove passengers references (the deployable should normally be empty by now)
        deployable.DisembarkAll();

        AllOutlines.Remove(entityId);
        Destroy(deployable.gameObject);
    }

    private void SpawnPlaceable(PlaceableState state, SmallHexTile coordinates)
    {
        var placeableDesc = state.Description;
        if (state.OwnerEntityId != Player.LocalEntityId && !placeableDesc.VisibleToOthers)
        {
            return;
        }

        _placeablesSpawning.Add(state.EntityId);
        AddressableAssetsManager.LoadPrefab(placeableDesc.ModelAssetName, prefab =>
        {
            if (!_placeablesSpawning.Remove(state.EntityId))
            {
                return;
            }

            var chosenModel = prefab ?? BuildingAssetManager.DefaultModelPrefab;
            if (chosenModel == null)
            {
                Debug.LogError($"No prefab for placeable {placeableDesc.ModelAssetName} (entity id {state.EntityId})");
                return;
            }

            var feature = new Feature();
            feature.SetPrefab(coordinates.ToCenterPosition(TerrainChunks.GetElevation(coordinates)), chosenModel, false, false);
            feature.EntityId = state.EntityId;
            feature.Model.transform.forward = state.Direction.Forward();
            feature.FeatureEntity.EntityId = state.EntityId;

            Placeables[state.EntityId] = feature;
            AllOutlines[state.EntityId] = feature;
        });
    }

    private void DespawnPlaceable(ulong entityId)
    {
        _placeablesSpawning.Remove(entityId);

        if (!Placeables.Remove(entityId, out var feature))
        {
            return;
        }

        AllOutlines.Remove(entityId);
        feature.DestroyFeature();
    }

    private void SpawnEnemy(EnemyState state, ulong entityId)
    {
        _enemySpawning.Add(entityId);
        AddressableAssetsManager.LoadPrefab(state.Description.PrefabAddress, prefab =>
        {
            if (!_enemySpawning.Remove(entityId))
            {
                return; //Enemy was removed before prefab got loaded
            }

            EnemyEntity enemy = null;
            if (prefab == null)
            {
                enemy = Instantiate(GameAssetManager.DefaultEnemyModel);
            }
            else
            {
                enemy = Instantiate(prefab).GetComponent<EnemyEntity>();
            }

            enemy.Init(entityId);

            // Handle enemy initial movement with approximation
            var mes = MobileEntityState.Get(entityId);
            var d = (mes.Location.ToCenterPosition() - mes.Destination.ToCenterPosition()).magnitude;
            var speed = state.Description.MinSpeed; // default speed
            var reducer = enemy.BuildMoveReducer(WorldPathFinder.MoveType.Walk, mes.Location, mes.Destination, d / speed);
            enemy.InitMovement(reducer);

            Enemies[entityId] = enemy;
            AllOutlines[entityId] = enemy;

            OnEnemySpawned?.Invoke(enemy);
        });
    }

    private bool DespawnEnemy(ulong id)
    {
        _enemySpawning.Remove(id);

        if (Enemies.Remove(id, out var enemy))
        {
            AllOutlines.Remove(id);
            enemy.OnDelete(); // coroutine can play during the frame the enemy will be deleted, resulting in a nullref if the chunks are already gone
            Destroy(enemy.gameObject);

            OnEnemyDespawned?.Invoke(enemy);

            return true;
        }

        return false;
    }

    private void UpdateBuildingPosition(BuildingState state, SmallHexTile coordinates)
    {
        if (Buildings.TryGetValue(state.EntityId, out var feature))
        {
            var oldPos = feature.GetRootPosition();

            feature.Model.transform.forward = state.Direction.Forward();
            feature.SetRootPosition(coordinates.ToCenterPosition(
                elevation: FloatingPlatforms.BuildingVisualElevation(state.BuildingDescriptionId, coordinates)));

            VfxEvents.RaiseBuildingMoveEvent(state.EntityId, oldPos);
        }
    }

    private void SpawnBuilding(BuildingState building, SmallHexTile coordinates)
    {
        // Building models load on demand: if this type's model isn't loaded yet, load it and spawn
        // when it arrives. DespawnBuilding cancels a pending spawn, and the latest state is used.
        if (!BuildingAssetManager.IsModelLoaded(building.BuildingDescriptionId))
        {
            var entityId = building.EntityId;
            if (!_buildingsSpawning.Add(entityId))
            {
                return;
            }

            BuildingAssetManager.LoadModel(building.BuildingDescriptionId, _ =>
            {
                if (!_buildingsSpawning.Remove(entityId) || !BuildingState.TryGet(entityId, out var current))
                {
                    return;
                }

                SpawnBuildingNow(current, coordinates);
            });
            return;
        }

        SpawnBuildingNow(building, coordinates);
    }

    private void SpawnBuildingNow(BuildingState building, SmallHexTile coordinates)
    {
        var feature = CreateBuildingFeature(building, coordinates);
        Buildings[building.EntityId] = feature;
        AllOutlines[building.EntityId] = feature;
        _delayedDelegates.Add(() => VfxEvents.RaiseBuildingEvent(building.EntityId, VfxEvents.BuildingEventType.Spawned));

        OnBuildingSpawned?.Invoke(building);
    }

    public static Feature CreateBuildingFeature(BuildingState building, SmallHexTile coordinates)
    {
        var direction = building.Direction;
        var rootPosition = coordinates.ToCenterPosition(elevation: FloatingPlatforms.BuildingVisualElevation(building.BuildingDescriptionId, coordinates));

        var chosenModel = BuildingAssetManager.GetModelByDescription(building.BuildingDescriptionId);
        var feature = new Feature();
        feature.ParticleCategory = ParticleCategory.Buildings;
        feature.SetPrefab(rootPosition, chosenModel, false, false);
        feature.EntityId = building.EntityId;
        feature.Model.transform.forward = direction.Forward();
        feature.FeatureEntity.EntityId = building.EntityId;
        var entity = feature.Model.AddComponent<BuildingEntity>();
        entity.EntityId = building.EntityId;
        if (feature.Model.TryGetComponent<InfrastructureActiveVisuals>(out var visuals))
        {
            visuals.Initialize(building.EntityId);
        }

        return feature;
    }

    public static void CreateCustomFeature(string modelAddress, SmallHexTile coordinates, HexDirection direction, Action<Feature> onComplete)
    {
        var rootPosition = coordinates.ToCenterPosition(elevation: TerrainChunks.GetElevation(coordinates));

        AddressableAssetsManager.LoadPrefab(modelAddress, prefab =>
        {
            var feature = new Feature();
            feature.SetPrefab(rootPosition, prefab, false, false);
            feature.EntityId = 0;
            feature.Model.transform.forward = direction.Forward();
            feature.FeatureEntity.EntityId = 0;
            var deployableEntity = feature.Model.GetComponentInChildren<DeployableEntity>();
            if (deployableEntity != null)
            {
                deployableEntity.enabled = false;
            }
            onComplete?.Invoke(feature);
        });
    }


    private void UpdateBuildingCanvas(Feature feature, ulong buildingEntityId, BuildingDesc building, HealthState healthState)
    {
        if (building.MaxHealth < 0)
        {
            return;
        }

        if (building.HasCategory(BuildingCategory.ClaimTotem))
        {
            var coordinates = GameState.Coordinates(buildingEntityId);
            var claimDesc = ClaimState.GetClaimDescOnTile(coordinates);
            var shield = claimDesc?.LocalState.Supplies ?? 0f;
            var maxSupplies = claimDesc?.MaxSupplies ?? 0f;

            if (shield > 0 && shield / maxSupplies <= ParametersDesc.Values.ShowShieldBarPercent)
            {
                feature.ShowShield(shield, maxSupplies);
            }
            return;
        }

        var health = healthState.Health;
        if (health > 0 && health / building.MaxHealth < ParametersDesc.Values.RepairBuildingShowDamagePercent)
        {
            feature.ShowHealthbar(Mathf.RoundToInt(health), Mathf.RoundToInt(building.MaxHealth));
        }
    }

    private void DespawnBuilding(ulong entityId)
    {
        _buildingsSpawning.Remove(entityId);
        if (!Buildings.Remove(entityId, out var feature))
        {
            return;
        }

        var building = BuildingState.Get(entityId);
        OnBuildingDespawning?.Invoke(building);
        VfxEvents.RaiseBuildingEvent(entityId, VfxEvents.BuildingEventType.Destroyed);

        Destroy(feature.Model.GetComponent<BuildingEntity>());
        AllOutlines.Remove(entityId);

        var dontReturnToPool = building?.Description.IsPassiveCraftBuilding() ?? false;
        feature.HideHealthbar();
        feature.DestroyFeature(dontReturnToPool);
    }

    private void SpawnLootChest(LootChestState lootChest, SmallHexTile coordinates)
    {
        LootChests[lootChest.EntityId] =
            null; //Reserve value so we don't try spawning this chest again before it's instantiated
        var direction = lootChest.Direction;
        Feature feature;

        var elevation = TerrainChunks.GetElevation(coordinates);
        var rootPosition = coordinates.ToCenterPosition(elevation: elevation);

        var modelAddress = SpacetimeService.conn.Db.LootChestDesc.Id.Find(lootChest.LootChestId).PrefabAddress;
        AddressableAssetsManager.LoadPrefab(modelAddress, prefab =>
        {
            if (prefab == null)
            {
                Debug.LogError($"No prefab for loot chest {modelAddress}");
                return;
            }

            if (!LootChests.TryGetValue(lootChest.EntityId, out var _))
            {
                //Chest was destroyed before feature is spawned
                return;
            }

            feature = new Feature();
            feature.SetPrefab(rootPosition, prefab, false, false);
            feature.EntityId = lootChest.EntityId;
            feature.Model.transform.forward = direction.Forward();
            feature.FeatureEntity.EntityId = lootChest.EntityId;

            feature.Model.transform.localScale = Vector3.one;

            LootChests[lootChest.EntityId] = feature;
            AllOutlines[lootChest.EntityId] = feature;
        });
    }

    private void DespawnLootChest(ulong entityId)
    {
        if (!LootChests.Remove(entityId, out var feature))
        {
            return;
        }

        UIState.CloseInterior(entityId);

        AllOutlines.Remove(entityId);

        feature?.DestroyFeature();
    }

    private void SpawnResource(ResourceState state)
    {
        var models = GameResourceAssetManager.GetModels(state.ResourceId);
        if (models == null)
        {
            return;
        }

        var chosenModel = ResourceHealthState.GetHealth(state.EntityId) > 0 ? models.available : models.depleted;

        var largeTile = state.VemCoordinates.ParentLargeTile;

        TerrainChunks.TryGetBiome(largeTile, out var biome);

        if (models.biomeOverrides?.Length > 0)
        {
            foreach (var bo in models.biomeOverrides)
            {
                if (bo.biome == biome)
                {
                    chosenModel = ResourceHealthState.GetHealth(state.EntityId) > 0 ? bo.available : bo.depleted;
                }
            }
        }

        if (chosenModel == null)
        {
            Debug.LogWarning($"Missing model for {state.Resource.Name}!");
            return;
        }

        var feature = new Feature();
        feature.ParticleCategory = ParticleCategory.Resources;
        var newPosition = state.VemCoordinates.ToCenterPosition();

        var elevation = TerrainChunks.GetElevation(largeTile);
        newPosition.y = TerrainCell.GetPosition(largeTile, elevation).y;
        // get footprint and set lowest Y        
        var footprint = state.Footprint(state.VemCoordinates);
        if (footprint != null)
        {
            newPosition.y = footprint.Min(item => TerrainChunks.GetElevation(item.Item1));
        }

        feature.EntityId = state.EntityId;
        feature.SetPrefab(newPosition, chosenModel, models.gpuInstance, models.spawnCollidersOnGPUInstances);
        feature.LastHealth = ResourceHealthState.GetHealth(state.EntityId);
        feature.FeatureEntity.EntityId = state.EntityId;

        if (state.DirectionIndex == -1)
        {
            var hash = HexMetrics.SampleHashGrid(newPosition);
            feature.SetRootRotation(Quaternion.Euler(0f, 360f * hash, 0f));
        }
        else
        {
            feature.Model.transform.forward = ((HexDirection)state.DirectionIndex).Forward();
        }

        var coord = state.VemCoordinates;
        Resources[coord] = feature;
        ResourcesByEntityId[state.EntityId] = feature;
        AllOutlines[state.EntityId] = feature;

        if (state.Resource?.ShowTimeLeft ?? true)
        {
            OnTimedResourceSpawned?.Invoke(feature);
        }

        // Allow to discover resource once it's spawned
        if (DelayedDiscoverableResources.Remove(coord) && !Discovery.DiscoveredResource(state.ResourceId))
        {
            DiscoverableEntities.Add(feature.EntityId);
        }

#if UNITY_EDITOR
        if (showResourceFootprints)
        {
            BitCraft.FootprintRenderer.AddResource(state.EntityId, state);
        }
#endif
    }

    public static Feature CreateResourceFeature(ResourceState resource, SmallHexTile coordinates)
    {
        var direction = (HexDirection)resource.DirectionIndex;
        var rootPosition = coordinates.ToCenterPosition(elevation: TerrainChunks.GetElevation(coordinates));

        var chosenModel = GameResourceAssetManager.GetModels(resource.ResourceId).available;
        var feature = new Feature();
        feature.SetPrefab(rootPosition, chosenModel, false, false);
        feature.Model.transform.forward = direction.Forward();

        return feature;
    }

    private IEnumerator ProcessResourceSpawnQueue()
    {
        int max = _resourceSpawnQueue.Count;
        int spawnsPerStep =
            Math.Max(
                1, max / ResourceSpawnInvokeSteps); // limit UI update calls (+1 final) max. We don't want to make 2400+ calls when teleporting.
        while (_resourceSpawnQueue.Count > 0)
        {
            if (_resourceSpawnQueue.Count % spawnsPerStep == 0)
            {
                float progress = (max - _resourceSpawnQueue.Count) / (float)max;
                OnSpawnResources?.Invoke(progress);
            }

            var deposit = _resourceSpawnQueue[_resourceSpawnQueue.Count - 1];
            _resourceSpawnQueue.RemoveAt(_resourceSpawnQueue.Count - 1);
            SpawnResource(deposit);
            yield return new ContinueAggressively();
        }

        OnSpawnResources?.Invoke(1);
        _resourceSpawnCoroutine = null;
    }

    private void DespawnResource(SmallHexTile location, ulong entityId, bool allowDespawnAnimation, bool? showTimeLeft = null)
    {
#if UNITY_EDITOR
        if (showResourceFootprints)
        {
            BitCraft.FootprintRenderer.RemoveFootprint(entityId);
        }
#endif

        if (!ResourcesByEntityId.TryGetValue(entityId, out var feature))
        {
            for (int i = 0; i < _resourceSpawnQueue.Count; i++)
            {
                if (_resourceSpawnQueue[i].EntityId == entityId)
                {
                    _resourceSpawnQueue.RemoveAt(i--);
                    break;
                }
            }

            return;
        }

        if (Resources.TryGetValue(location, out var locationFeature) && locationFeature == feature)
        {
            Resources.Remove(location);
        }

        ResourcesByEntityId.Remove(entityId);
        AllOutlines.Remove(entityId);

        bool hasDepleteAnimation = allowDespawnAnimation && feature.FeatureEntity && feature.FeatureEntity.KeepAliveDuringDeplete;
        feature.WillDespawn(hasDepleteAnimation);

        //Reached from the ResourceState delete path, so by now the row is usually already gone and Get
        //returns null. Resource is a descriptor lookup that can come back null too.
        if (ResourceState.Get(feature.EntityId)?.Resource?.ShowTimeLeft == true)
        {
            OnTimedResourceDespawned?.Invoke(feature);
        }
    }

    private void SpawnDroppedInventory(ulong entityId)
    {
        _droppedInventorySpawning.Add(entityId);
        AddressableAssetsManager.LoadPrefab(GameAssetManager.DefaultDroppedInventoryModel.name, prefab =>
        {
            if (!_droppedInventorySpawning.Remove(entityId))
            {
                return; //dropped inventory despawned before prefab loaded
            }

            DroppedInventoryEntity droppedInventoryEntity = null;

            droppedInventoryEntity = Instantiate(GameAssetManager.DefaultDroppedInventoryModel);

            droppedInventoryEntity.Init(entityId);
            DroppedInventories[entityId] = droppedInventoryEntity;
            AllOutlines[entityId] = droppedInventoryEntity;
        });
    }

    private bool DespawnDroppedInventory(ulong entityId)
    {
        _droppedInventorySpawning.Remove(entityId);

        if (DroppedInventories.Remove(entityId, out var droppedInventory))
        {
            AllOutlines.Remove(entityId);
            Destroy(droppedInventory.gameObject);
            return true;
        }

        return false;
    }

    private void SpawnNpc(NpcState state, ulong entityId)
    {
        _npcSpawning.Add(entityId);
        AddressableAssetsManager.LoadPrefab(state.Description.PrefabAddress, prefab =>
        {
            NpcEntity npc = null;
            if (prefab == null)
            {
                npc = Instantiate(GameAssetManager.DefaultNpcModel);
            }
            else
            {
                npc = Instantiate(prefab).GetComponent<NpcEntity>();
            }

            npc.Init(state, entityId);
            Npcs[entityId] = npc;
            AllOutlines[entityId] = npc;
            _npcSpawning.Remove(entityId);

            OnNPCSpawned?.Invoke(npc);
        });
    }

    private bool DespawnNpc(ulong entityId)
    {
        _npcSpawning.Remove(entityId);

        if (Npcs.Remove(entityId, out var npc))
        {
            AllOutlines.Remove(entityId);
            if (npc != null) // coroutine can play during the frame the enemy will be deleted, resulting in a nullref if the chunks are already gone
            {
                Destroy(npc.gameObject);
            }

            return true;
        }

        return false;
    }

    #endregion


    public static bool EntityIsVisible(FloatHexTile coordinates, LargeHexTile centerCoordinates, int entityRadius)
    {
        return EntityIsVisible(coordinates.ParentLargeTile, centerCoordinates, entityRadius);
    }

    public static bool EntityIsVisible(SmallHexTile coordinates, LargeHexTile centerCoordinates, int entityRadius)
    {
        return EntityIsVisible(coordinates.ParentLargeTile, centerCoordinates, entityRadius);
    }

    public bool EntityIsVisible(SmallHexTile coordinates)
    {
        return EntityIsVisible(coordinates.ParentLargeTile, Player.Local.SmallHexTileCoordinates.ParentLargeTile, LastEntityRadius);
    }

    public static bool EntityIsVisible(LargeHexTile coordinates, LargeHexTile centerCoordinates, int entityRadius)
    {
        if (coordinates.Dimension != centerCoordinates.Dimension)
        {
            return false;
        }

        return centerCoordinates.DistanceTo(coordinates) <= entityRadius;
    }

    private static bool IsDistantVisibleEntity(ulong entityId) => SpacetimeService.conn.Db.DistantVisibleEntity.EntityId.Find(entityId) != null;

    public TravelerRuins GetRuins(ulong buildingEntityId)
    {
        if (Buildings.TryGetValue(buildingEntityId, out var feature))
        {
            return feature.Model.GetComponent<TravelerRuins>();
        }

        return null;
    }

    public void AddHiddenResource(int resourceId)
    {
        HiddenResources.Add(resourceId);
        HasHiddenResources = true;
        ForceRefresh();
    }

    public void RemoveHiddenResource(int resourceId)
    {
        HiddenResources.Remove(resourceId);
        HasHiddenResources = HiddenResources.Count == 0;
        ForceRefresh();
    }

    public bool GetEntityPosition(ulong entityId, out Vector3 position)
    {
        position = default;
        if (Players.TryGetValue(entityId, out var player))
        {
            position = player.transform.position;
            return true;
        }

        if (Enemies.TryGetValue(entityId, out var enemy))
        {
            position = enemy.transform.position;
            return true;
        }

        if (Buildings.TryGetValue(entityId, out var building))
        {
            position = building.Model.transform.position;
            return true;
        }

        if (Placeables.TryGetValue(entityId, out var placeable))
        {
            position = placeable.Model.transform.position;
            return true;
        }

        return false;
    }
}