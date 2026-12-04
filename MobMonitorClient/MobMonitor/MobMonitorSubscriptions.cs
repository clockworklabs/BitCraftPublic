using BitCraft;
using BitCraft.Spacetime;
using Prometheus;
using System.Diagnostics;

public static class MobMonitorSubscriptions
{
    private static readonly Dictionary<uint, SubscriptionHandle> SubscribedDimensions = [];

    // Interior subscriptions being subscribed to. Increases when we launch a new subscription and decreases when it's applied.
    private static int InteriorSubscriptionsInProgress = 0;

    private static async Task<SubscriptionHandle> Subscribe(string[] subscriptions)
    {
        var subscribed = false;
        var handle = SpacetimeRegionService.Conn.SubscriptionBuilder()
            .OnApplied((_context) => subscribed = true)
            .Subscribe(subscriptions);

        while (!subscribed)
        {
            await Task.Delay(25);
        }

        return handle;
    }

    public static async Task Init()
    {
        using var _ = BitCraft.MobMonitor.Metrics.SubscriptionTime.WithLabels([BitCraft.MobMonitor.Metrics.InstanceName]).NewTimer();

        var start = Time.RealtimeSinceStartup;

        await SubscribeToGlobalState();
        Log.Info("Subscribed to global state");

        await SubscribeToStaticData();
        Log.Info("Subscribed to static data");

        await SubscribeToOverworld();
        Log.Info("Subscribed to local state");

        await SubscribeToInteriorDimensions();
        Log.Info("Subscribed to interior dimensions");

        var end = Time.RealtimeSinceStartup;
        Log.Info($"Subscriptions time = {end - start}s");
        try
        {
            Log.Info($"Location Count => {SpacetimeRegionService.Conn.Db.LocationState.Iter().Count()}");
            Log.Info($"MobileEntityState Count => {SpacetimeRegionService.Conn.Db.MobileEntityState.Iter().Count()}");
            Log.Info($"EnemyMobMonitorState Count => {SpacetimeRegionService.Conn.Db.EnemyMobMonitorState.Iter().Count()}");
            Log.Info($"SignedInPlayerState Count => {SpacetimeRegionService.Conn.Db.SignedInPlayerState.Iter().Count()}");
            Log.Info($"BuildingState Count => {SpacetimeRegionService.Conn.Db.BuildingState.Iter().Count()}");
            Log.Info($"HealthState Count => {SpacetimeRegionService.Conn.Db.HealthState.Iter().Count()}");
            Log.Info($"FootprintTileState Count => {SpacetimeRegionService.Conn.Db.FootprintTileState.Iter().Count()}");
            Log.Info($"TerrainChunkState Count => {SpacetimeRegionService.Conn.Db.TerrainChunkState.Iter().Count()}");
        }
        catch 
        {
        }
    }

    private static readonly string[] GlobalSubscriptions = [
        // Global tables                
		"SELECT * FROM globals",
        "SELECT * FROM world_region_state",
        "SELECT user_state.* FROM user_state JOIN signed_in_player_state ON signed_in_player_state.entity_id = user_state.entity_id WHERE signed_in_player_state.entity_id > 0"
    ];

    private static async Task SubscribeToGlobalState()
    {
        await Subscribe(GlobalSubscriptions);
    }

    private static readonly string[] StaticDataSubscriptions = [
        "SELECT * FROM building_desc",
        "SELECT * FROM buff_desc",
        "SELECT * FROM combat_action_desc",
        "SELECT * FROM enemy_desc",
        "SELECT * FROM enemy_ai_params_desc",
        "SELECT * FROM parameters_desc",
        "SELECT * FROM targeting_matrix_desc",
        "SELECT * FROM dimension_description_state",
        "SELECT * FROM interior_shape_desc",
        "SELECT * FROM interior_instance_desc",
        "SELECT * FROM pathfinding_desc",
        "SELECT * FROM attack_timer",
    ];

    private static async Task SubscribeToStaticData()
    {
        await Subscribe(StaticDataSubscriptions);
    }

    private enum LocalTableJoinType
    {
        MobileEntityJoin,
        MobileEntityOwnerJoin,
        LocationJoin,
        LocationOwnerJoin
    }

    private static readonly List<(string, LocalTableJoinType)> AllComponentTables = [
        // Mobile Entity Join
        ("enemy_mob_monitor_state", LocalTableJoinType.MobileEntityJoin),
        ("signed_in_player_state", LocalTableJoinType.MobileEntityJoin),
        ("health_state", LocalTableJoinType.MobileEntityJoin),
        ("active_buff_state", LocalTableJoinType.MobileEntityJoin),
        ("character_stats_state", LocalTableJoinType.MobileEntityJoin),
        ("combat_immunity_state", LocalTableJoinType.MobileEntityJoin),

        // Location Join
        ("building_state", LocalTableJoinType.LocationJoin),
        ("health_state", LocalTableJoinType.LocationJoin),
        ("herd_state", LocalTableJoinType.LocationJoin),
        ("light_source_state", LocalTableJoinType.LocationJoin),
        ("footprint_tile_state", LocalTableJoinType.LocationJoin),

        // Mobile Entity Owner Join
        ("threat_state", LocalTableJoinType.MobileEntityOwnerJoin),

        // Location Owner Join
        ("threat_state", LocalTableJoinType.LocationOwnerJoin),

        // Prize mobs
        ("prospecting_state", LocalTableJoinType.MobileEntityJoin),
        ("crumb_trail_contribution_lock_state", LocalTableJoinType.MobileEntityJoin),

    ];

    private static async Task SubscribeToOverworld()
    {
        await Subscribe([
            "SELECT * FROM player_move_event",
            "SELECT * FROM enemy_despawn_event"
        ]);

        // create overworld subscription queries per chunk index
        var tasks = new List<Task>();
        for (var chunkX = WorldRegionState.Region.RegionMinChunkX; chunkX < WorldRegionState.Region.RegionMaxChunkX; ++chunkX)
        {
            tasks.Clear();
            for (var chunkZ = WorldRegionState.Region.RegionMinChunkZ; chunkZ < WorldRegionState.Region.RegionMaxChunkZ; ++chunkZ)
            {
                var chunkCoordinates = new ChunkCoordinates((short)chunkX, (short)chunkZ, Dimensions.OVERWORLD);
                var chunkIndex = chunkCoordinates.ChunkIndex;
                var mobileEntityStateFilter = $"WHERE mobile_entity_state.chunk_index = {chunkIndex}";
                var locationStateFilter = $"WHERE location_state.chunk_index = {chunkIndex}";
                var subscriptions = GetLocationBasedSubscriptions(mobileEntityStateFilter, locationStateFilter);
                subscriptions.Add($"SELECT * FROM terrain_chunk_state WHERE terrain_chunk_state.chunk_index = {chunkIndex}");
                tasks.Add(Subscribe([.. subscriptions]));
            }
            // Wait for subscriptions to one "row" of chunks in the map to complete before subscribing to the next row
            await Task.WhenAll(tasks);
        }
    }

    private static async Task SubscribeToInteriorDimensions()
    {
        SpacetimeRegionService.Conn.Db.CombatDimensionState.OnInsert += CombatDimensionState_OnInsert;
        SpacetimeRegionService.Conn.Db.CombatDimensionState.OnDelete += CombatDimensionState_OnDelete;

        // Subscribe to interior mob information.
        // If this is an interior mob monitor, when a new interior mob is inserted then we subscribe
        // to additional tables for that interior (building_state, signed_in_player_state, etc.)

        // Note: combat_dimension_state is a self-updating table with all dimension ids containing an interior_spawn of type enemy
        var handle = await Subscribe([
            $"SELECT * FROM combat_dimension_state",
        ]);

        // The previous subscription is going to trigger some callbacks that will subscribe to individual dimensions.
        // We need to wait for those dimensions subscriptions to complete as well.
        while (InteriorSubscriptionsInProgress > 0)
        {
            await Task.Delay(100);
        }
    }

    private static void CombatDimensionState_OnInsert(EventContext context, CombatDimensionState row)
    {
        SubscribeToDimension(row.DimensionId);
    }

    private static void CombatDimensionState_OnDelete(EventContext context, CombatDimensionState row)
    {
        if (SubscribedDimensions.TryGetValue(row.DimensionId, out var handle))
        {
            handle.Unsubscribe();
        }
    }

    public static void SubscribeToDimension(uint dimensionId)
    {
        if (SubscribedDimensions.ContainsKey(dimensionId))
        {
            // already subscribed
            return;
        }

        InteriorSubscriptionsInProgress++;

        Log.Verbose($"Subscribing to dimension {dimensionId}");

        var mobileEntityStateFilter = $"WHERE mobile_entity_state.dimension = {dimensionId}";
        var locationStateFilter = $"WHERE location_state.dimension = {dimensionId}";
        var subscriptions = GetLocationBasedSubscriptions(mobileEntityStateFilter, locationStateFilter);
        // add chunks
        subscriptions.Add($"SELECT * FROM terrain_chunk_state WHERE terrain_chunk_state.dimension = {dimensionId}");

        var handle = SpacetimeRegionService.Conn.SubscriptionBuilder()
            .OnApplied( _ => InteriorSubscriptionsInProgress-- )
            .Subscribe([.. subscriptions]);

        SubscribedDimensions[dimensionId] = handle;
    }

    private static List<string> GetLocationBasedSubscriptions(string mobileEntityStateFilter, string locationStateFilter)
    {
        string LocationJoin(string tableName) => $"JOIN location_state ON {tableName}.entity_id = location_state.entity_id {locationStateFilter}";
        string MobileEntityJoin(string tableName) => $"JOIN mobile_entity_state ON {tableName}.entity_id = mobile_entity_state.entity_id {mobileEntityStateFilter}";
        string LocationOwnerJoin(string tableName) => $"JOIN location_state ON {tableName}.owner_entity_id = location_state.entity_id {locationStateFilter}";
        string MobileEntityOwnerJoin(string tableName) => $"JOIN mobile_entity_state ON {tableName}.owner_entity_id = mobile_entity_state.entity_id {mobileEntityStateFilter}";

        var subscriptions = new List<string>
        {
            $"SELECT mobile_entity_state.* FROM mobile_entity_state {mobileEntityStateFilter}",
            $"SELECT location_state.* FROM location_state {locationStateFilter}"
        };

        foreach (var (tableName, joinType) in AllComponentTables)
        {
            switch (joinType)
            {
                case LocalTableJoinType.MobileEntityJoin:
                    subscriptions.Add($"SELECT {tableName}.* FROM {tableName} {MobileEntityJoin(tableName)}");
                    break;
                case LocalTableJoinType.LocationJoin:
                    subscriptions.Add($"SELECT {tableName}.* FROM {tableName} {LocationJoin(tableName)}");
                    break;
                case LocalTableJoinType.MobileEntityOwnerJoin:
                    subscriptions.Add($"SELECT {tableName}.* FROM {tableName} {MobileEntityOwnerJoin(tableName)}");
                    break;
                case LocalTableJoinType.LocationOwnerJoin:
                    subscriptions.Add($"SELECT {tableName}.* FROM {tableName} {LocationOwnerJoin(tableName)}");
                    break;
            }
        }

        return subscriptions;
    }
}
