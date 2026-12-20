using BitCraft.Spacetime;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Collections;
using System;
using BitCraft;
using System.Linq;

public static class SubscriptionQueries
{
    private static ulong LocalPlayerEntityId { get; set; }

    public static ChunkCoordinates CurrentChunkCoords { get; private set; }
    public const int EntityChunkRadius = 1;
    public const int EntityChunkDiameter = EntityChunkRadius * 2 + 1;
    public const int SubscriptionEntityChunksCount = EntityChunkDiameter * EntityChunkDiameter;
    public const int ExtendedEntityChunkRadius = 2; //Some entities (ex. ProjectSiteState) have large footprints, so we need to know footprint owner that may be outside EntityChunkRadius
    public const int ExtendedEntityChunkDiameter = ExtendedEntityChunkRadius * 2 + 1;
    public const int SubscriptionExtendedEntityChunksCount = ExtendedEntityChunkDiameter * ExtendedEntityChunkDiameter;
    public const int TerrainChunkRadius = 2;
    public const int TerrainChunkDiameter = TerrainChunkRadius * 2 + 1;
    public const int SubscriptionTerrainChunksCount = TerrainChunkDiameter * TerrainChunkDiameter;

    private static bool Initialized { get; set; } = false;
    private static ChunkCoordinates? SubscriptionInProgress = null;
    public static bool IsWaitingOnSubscriptionUpdate => SubscriptionInProgress.HasValue;
    public static ChunkCoordinates? PendingSubscriptionCoordinates => SubscriptionInProgress;

    public static event Action OnSubscriptionsUpdated;
    public static Action OnStaticDataLoaded;

    private sealed class ChunkSubscription
    {
        public bool Full;
        public SubscriptionHandle Handle;
    }

    // Retain overlapping chunks instead of reloading the entire window on every step.
    private static Dictionary<ChunkCoordinates, ChunkSubscription> ChunkSubscriptions = new();
    private static SubscriptionHandle DimensionSubscriptionHandle;
    private static uint? SubscribedDimension;
    private static DbConnection WorldConnection;
    private static int WorldSession;

    public static IEnumerator InitCoroutine(ulong PlayerEntityId)
    {
        var task = Init(PlayerEntityId);
        while (!task.IsCompleted)
        {
            yield return null;
        }
    }

    public static async Task Init(ulong PlayerEntityId)
    {
        ResetWorldSubscriptions();

        var tasks = new List<Task>();
        List<string> staticSubscriptions = new List<string>();
        staticSubscriptions.AddRange(RegionWideSubscriptions);
        staticSubscriptions.AddRange(StaticDataSubscriptions);
        foreach (var subscription in staticSubscriptions)
        {
            tasks.Add(SubscriptionTask.RegionSubscribe(new string[] { subscription }));
        }
        tasks.Add(SubscriptionTask.RegionSubscribe(new string[] { ChatMessageSubscription() }));
        await Task.WhenAll(tasks);

        LocalPlayerEntityId = PlayerEntityId;

        SpacetimeService.conn.SubscriptionBuilder().OnError(OnPlayerSubscriptionError).Subscribe(GetPlayerSubscriptions());
        MobileEntityState playerLocationState = SpacetimeService.conn.Db.MobileEntityState.EntityId.Find(PlayerEntityId);
        while (playerLocationState == null)
        {
            await Task.Delay(25);
            playerLocationState = SpacetimeService.conn.Db.MobileEntityState.EntityId.Find(PlayerEntityId);
        }

        tasks.Clear();
        foreach (var subscription in GetGlobalSubscriptions())
        {
            tasks.Add(SubscriptionTask.GlobalSubscribe(new string[] { subscription }));
        }
        await Task.WhenAll(tasks);

        CurrentChunkCoords = ChunkCoordinates.FromLargeHexTile(playerLocationState.Location.ParentLargeTile);
        OnStaticDataLoaded?.Invoke();
    }

    static void OnPlayerSubscriptionError(ErrorContext err, Exception exception)
    {
        Log.Error($"Player Subscription error => {exception.Message}");
    }

    public static IEnumerator SubscribeToWorld()
    {
        WorldConnection = SpacetimeService.conn;
        WorldConnection.Db.MobileEntityState.OnUpdate -= OnPlayerLocationChanged;
        WorldConnection.Db.MobileEntityState.OnUpdate += OnPlayerLocationChanged;
        SpacetimeService.OnDisconnect -= OnDisconnect;
        SpacetimeService.OnDisconnect += OnDisconnect;
        var session = WorldSession;
        Subscribe(CurrentChunkCoords);
        while (!Initialized && session == WorldSession)
        {
            yield return null;
        }
    }

    private static void ResetWorldSubscriptions()
    {
        // Invalidate callbacks from the previous region/connection, including in-flight unsubscriptions.
        WorldSession++;
        if (WorldConnection != null)
        {
            WorldConnection.Db.MobileEntityState.OnUpdate -= OnPlayerLocationChanged;
        }
        SpacetimeService.OnDisconnect -= OnDisconnect;
        WorldConnection = null;
        Initialized = false;
        SubscriptionInProgress = null;
        ChunkSubscriptions.Clear();
        DimensionSubscriptionHandle = null;
        SubscribedDimension = null;
    }

    private static void OnDisconnect(DbConnection connection, Exception exception)
    {
        if (connection == WorldConnection)
        {
            ResetWorldSubscriptions();
        }
    }

    private static void UpdateSubscriptions(ChunkCoordinates chunk)
    {
        if (!SubscriptionInProgress.HasValue && chunk != CurrentChunkCoords)
        {
            Subscribe(chunk);
        }
    }

    private static void OnPlayerLocationChanged(EventContext dbEvent, MobileEntityState oldValue, MobileEntityState newValue)
    {
        if (newValue.EntityId == LocalPlayerEntityId)
        {
            UpdateSubscriptions(newValue.Location.ChunkCoordinates);
        }
    }

    private static Dictionary<ChunkCoordinates, bool> GetDesiredChunks(ChunkCoordinates center)
    {
        var desired = new Dictionary<ChunkCoordinates, bool>(SubscriptionTerrainChunksCount);
        if (center.Dimension != Dimensions.OVERWORLD)
        {
            // Interiors use only the player's chunk, even when another interior chunk is nearby.
            desired.Add(center, true);
            return desired;
        }

        for (int x = Math.Max(center.X - TerrainChunkRadius, 0); x <= Math.Min(center.X + TerrainChunkRadius, short.MaxValue); x++)
        {
            for (int z = Math.Max(center.Z - TerrainChunkRadius, 0); z <= Math.Min(center.Z + TerrainChunkRadius, short.MaxValue); z++)
            {
                bool full = Math.Abs(center.X - x) <= EntityChunkRadius && Math.Abs(center.Z - z) <= EntityChunkRadius;
                desired.Add(new ChunkCoordinates((short)x, (short)z, center.Dimension), full);
            }
        }
        return desired;
    }

    private static void Subscribe(ChunkCoordinates center)
    {
        var connection = WorldConnection;
        var session = WorldSession;
        SubscriptionInProgress = center;
        var desired = GetDesiredChunks(center);
        var next = new Dictionary<ChunkCoordinates, ChunkSubscription>(desired.Count);
        var additions = new List<ChunkCoordinates>();
        var retired = new List<SubscriptionHandle>();

        foreach (var pair in desired)
        {
            if (ChunkSubscriptions.TryGetValue(pair.Key, out var existing) && existing.Full == pair.Value)
            {
                next.Add(pair.Key, existing);
            }
            else
            {
                next.Add(pair.Key, new ChunkSubscription { Full = pair.Value });
                additions.Add(pair.Key);
            }
        }
        foreach (var pair in ChunkSubscriptions)
        {
            if (!next.TryGetValue(pair.Key, out var retained) || retained != pair.Value)
            {
                retired.Add(pair.Value.Handle);
            }
        }

        bool changeDimension = SubscribedDimension != center.Dimension;
        if (changeDimension && DimensionSubscriptionHandle != null)
        {
            retired.Add(DimensionSubscriptionHandle);
        }
        var nextDimensionHandle = DimensionSubscriptionHandle;
        int pending = additions.Count + (changeDimension ? 1 : 0);

        bool IsCurrentSession() => session == WorldSession && connection == WorldConnection && connection == SpacetimeService.conn;

        void OnError(ErrorContext context, Exception exception)
        {
            // This also handles errors on retained subscriptions after their initial OnApplied.
            if (!IsCurrentSession()) return;
            Log.Error($"World subscription error near chunk {center}: {exception.Message}");
            ResetWorldSubscriptions();
            // Do not publish a partially loaded world or silently wait forever after a rejected query.
            GameInitializer.Shared.DisconnectToTitleScreen();
        }

        void Complete()
        {
            if (!IsCurrentSession()) return;
            CurrentChunkCoords = center;
            SubscriptionInProgress = null;

            // Read the authoritative cache: Player.Local may not exist yet during initial loading.
            var player = connection.Db.MobileEntityState.EntityId.Find(LocalPlayerEntityId);
            if (player != null)
            {
                UpdateSubscriptions(player.Location.ChunkCoordinates);
            }
            Initialized = !SubscriptionInProgress.HasValue;
            OnSubscriptionsUpdated?.Invoke();
        }

        void RetirePreviousSubscriptions()
        {
            if (!IsCurrentSession()) return;
            ChunkSubscriptions = next;
            DimensionSubscriptionHandle = nextDimensionHandle;
            SubscribedDimension = center.Dimension;
            // SDK handles retain their callbacks. Do not let an old callback retain whole
            // subscription windows (and, transitively, every previously visited window).
            next = null;
            nextDimensionHandle = null;
            pending = retired.Count;
            if (pending == 0)
            {
                Complete();
                return;
            }
            foreach (var handle in retired)
            {
                // All replacements have applied before any old data is released. In SDK 2.x
                // UnsubscribeThen also waits for the old rows to leave the client cache.
                handle.UnsubscribeThen(_ =>
                {
                    if (IsCurrentSession() && --pending == 0) Complete();
                });
            }
            retired.Clear();
        }

        Action<SubscriptionEventContext> OnFirstApplied()
        {
            bool applied = false;
            return _ =>
            {
                if (applied || !IsCurrentSession()) return;
                applied = true;
                if (--pending == 0) RetirePreviousSubscriptions();
            };
        }

        try
        {
            if (pending == 0)
            {
                RetirePreviousSubscriptions();
                return;
            }
            if (changeDimension)
            {
                nextDimensionHandle = connection.SubscriptionBuilder()
                    .OnError(OnError).OnApplied(OnFirstApplied())
                    .Subscribe(GetDimensionSubscriptions(center.Dimension));
            }
            foreach (var chunk in additions)
            {
                next[chunk].Handle = connection.SubscriptionBuilder()
                    .OnError(OnError).OnApplied(OnFirstApplied())
                    .Subscribe(next[chunk].Full ? GetRegionSubscriptionForChunk(chunk) : GetRegionExtendedSubscriptionForChunk(chunk));
            }
        }
        catch (Exception exception)
        {
            OnError(null, exception);
        }
    }

    // TODO: Continue from here - see if we can get updates about UesrModeratioState.
    private static readonly string[] StaticDataSubscriptions = new[] {
        "SELECT * FROM achievement_desc",
        "SELECT * FROM compendium_resource_biomes",
        "SELECT * FROM alert_desc",
        "SELECT * FROM biome_desc",
        "SELECT * FROM buff_type_desc",
        "SELECT * FROM buff_desc",
        "SELECT * FROM building_desc",
        "SELECT * FROM building_spawn_desc",
        "SELECT * FROM building_claim_desc",
        "SELECT * FROM building_portal_desc",
        "SELECT * FROM building_repairs_desc",
        "SELECT * FROM building_type_desc",
        "SELECT * FROM cargo_desc",
        "SELECT * FROM character_stat_desc",
        "SELECT * FROM claim_tech_desc",
        "SELECT * FROM claim_tile_cost",
        "SELECT * FROM climb_requirement_desc",
        "SELECT * FROM clothing_desc",
        "SELECT * FROM collectible_desc",
        "SELECT * FROM combat_action_desc",
        // "SELECT * FROM combat_action_multi_hit_desc", // we'll only want that if we use the data in some tooltips - right now the description text handles that.
        "SELECT * FROM construction_recipe_desc",
        "SELECT * FROM contribution_loot_desc",
        "SELECT * FROM crafting_recipe_desc",
        "SELECT * FROM deconstruction_recipe_desc",
        "SELECT * FROM empire_notification_desc",
        "SELECT * FROM empire_supplies_desc",
        "SELECT * FROM empire_territory_desc",
        "SELECT * FROM emote_desc",
        "SELECT * FROM furniture_emote_desc",
        "SELECT * FROM empire_color_desc",
        "SELECT * FROM empire_icon_desc",
        "SELECT * FROM enemy_desc",
        "SELECT * FROM enemy_ai_params_desc",
        "SELECT * FROM environment_debuff_desc",
        "SELECT * FROM equipment_desc",
        "SELECT * FROM extraction_recipe_desc",
        "SELECT * FROM food_desc",
        "SELECT * FROM interior_network_desc",
        "SELECT * FROM interior_instance_desc",
        "SELECT * FROM interior_environment_desc",
        "SELECT * FROM interior_portal_connections_desc",
        "SELECT * FROM interior_shape_desc",
        "SELECT * FROM interior_spawn_desc",
        "SELECT * FROM interior_spawn_random_group_desc",
        "SELECT * FROM interior_spawn_destroy_trigger_desc",
        "SELECT * FROM item_desc",
        "SELECT * FROM item_conversion_recipe_desc",
        "SELECT * FROM item_list_desc",
        "SELECT * FROM knowledge_scroll_desc",
        "SELECT * FROM knowledge_stat_modifier_desc",
        "SELECT * FROM loot_chest_desc",
        "SELECT * FROM chest_rarity_desc",
        "SELECT * FROM loot_table_desc",
        "SELECT * FROM npc_desc",
        "SELECT * FROM parameters_desc",
        "SELECT * FROM pathfinding_desc",
        "SELECT * FROM paving_tile_desc",
        "SELECT * FROM pillar_shaping_desc",
        "SELECT * FROM placeable_desc",
        "SELECT * FROM placeable_group_desc",
        "SELECT * FROM placeable_growth_desc",
        "SELECT * FROM placeable_interaction_desc",
        "SELECT * FROM placeable_placement_desc",
        "SELECT * FROM resource_desc",
        "SELECT * FROM resource_clump_desc",
        "SELECT * FROM resource_growth_recipe_desc",
        "SELECT * FROM resource_placement_recipe_desc",
        "SELECT * FROM secondary_knowledge_desc",
        "SELECT * FROM skill_level_knowledge_desc",
        "SELECT * FROM skill_desc",
        "SELECT * FROM teleport_item_desc",
        "SELECT * FROM terraform_recipe_desc",
        "SELECT * FROM tool_desc",
        "SELECT * FROM tool_type_desc",
        "SELECT * FROM traveler_trade_order_desc",
        "SELECT * FROM deployable_desc",
        "SELECT * FROM deployable_appearance_override_desc",
        "SELECT * FROM weapon_desc",
        "SELECT * FROM weapon_type_desc",
        "SELECT * FROM wall_desc",
        "SELECT * FROM gate_desc",
        "SELECT * FROM terraform_progress_state",
        "SELECT * FROM elevator_desc",
        "SELECT * FROM floating_platform_desc",
        "SELECT * FROM player_action_desc",
        "SELECT * FROM traveler_task_desc",
        "SELECT * FROM distant_visible_entity_desc",
        "SELECT * FROM hexite_exchange_entry_desc",
        "SELECT * FROM empire_rank_desc",
        "SELECT * FROM player_housing_desc",
        "SELECT * FROM wind_params_desc",
        "SELECT * FROM wind_dbg_desc",
        "SELECT * FROM premium_item_desc",
        "SELECT * FROM premium_service_desc",
        "SELECT * FROM ability_unlock_desc",
        "SELECT * FROM ability_custom_desc",
        "SELECT * FROM prospecting_desc",
        "SELECT * FROM quest_chain_desc",
        "SELECT * FROM building_buff_desc",
        "SELECT * FROM quest_stage_desc",
        "SELECT * FROM quest_drop_desc",
        "SELECT * FROM stage_rewards_desc",
        "SELECT * FROM onboarding_reward_desc",
        "SELECT * FROM building_map_icon_desc",
    };

    private static readonly string[] RegionWideSubscriptions = new[] {
        // These queries do not depend on the player's chunk.
        "SELECT user_state.* FROM user_state JOIN signed_in_player_state ON signed_in_player_state.entity_id = user_state.entity_id WHERE signed_in_player_state.entity_id>0",
        "SELECT building_state.* FROM building_state JOIN building_map_icon_desc ON building_map_icon_desc.building_id = building_state.building_description_id",
        "SELECT player_housing_customization_state.* FROM player_housing_customization_state JOIN player_housing_state ON player_housing_customization_state.entity_id = player_housing_state.entity_id",
        // Global tables                
        "SELECT * FROM admin_broadcast",
        "SELECT * FROM world_region_state",
        "SELECT * FROM region_exploration_info",
        "SELECT * FROM trade_session_state",
        "SELECT * FROM claim_state",
        "SELECT * FROM claim_local_state",
        "SELECT * FROM claim_local_supply_security_threshold_state",
        "SELECT * FROM claim_member_state", // TODO: We should be subscribed to our own claim globally
        "SELECT * FROM rent_state",
        "SELECT * FROM claim_tech_state",
        "SELECT * FROM dimension_network_state",
        "SELECT * FROM permission_state",
        "SELECT * FROM traveler_task_loop_timer",
        "SELECT * FROM distant_visible_entity",        //Distant visible entities
        "SELECT * FROM claim_recruitment_state",       // Components that are part of non-mobile entities with a LocationState. Shouldn't it be joined with location state? (todo?)
        "SELECT * FROM player_vote_state",
        "SELECT * FROM dungeon_state",
        "SELECT * FROM interior_player_count_state",
        "SELECT * FROM waystone_state",
        "SELECT * FROM bank_state",
        "SELECT * FROM regional_bank_state",
        "SELECT * FROM marketplace_state",
        "SELECT * FROM buy_order_state",
        "SELECT * FROM sell_order_state",
        "SELECT building_state.* FROM building_state JOIN dungeon_state ON building_state.entity_id = dungeon_state.entity_id",
    };

    private static readonly string[] GlobalSubscriptions = new[] {
        "SELECT * FROM admin_broadcast",
        "SELECT * FROM region_connection_info",
        "SELECT * FROM player_vote_state",
        "SELECT * FROM region_population_info",
        "SELECT * FROM world_region_name_state",
        "SELECT * FROM region_control_info",

        "SELECT * FROM empire_state",
        "SELECT * FROM empire_emblem_state",
        "SELECT * FROM empire_directive_state",
        "SELECT * FROM empire_node_state",            // Roughly max. 1000 entries in a 128x128 world, ~50 bytes per entry. Need this global for map purpose.
        "SELECT * FROM empire_settlement_state",
        "SELECT * FROM empire_chunk_state",           // Needs to be global for map
        "SELECT * FROM empire_player_data_state",      // filter by mobile entity state?
        "SELECT * FROM empire_rank_state",            // filter by empire? if displayed as other players titles we might need a string in the field and filter by mobile entity state
        "SELECT * FROM empire_node_siege_state",       // tbd
        "SELECT * FROM empire_notification_state",    // filter by player
        "SELECT * FROM empire_foundry_state",       // TODO should we filter this? Does it matter?
        "SELECT * FROM empire_siege_engine_state",       // TODO should we filter this? Does it matter?
        "SELECT * FROM chat_message_state",          // RLS filters irrelevent messages
        "SELECT * FROM direct_message_state",          // RLS filters irrelevent messages // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
        "SELECT * FROM official_translators",
        "SELECT * FROM translation_corrections"
    };

    private static string ChatMessageSubscription()
    {
        // Get utc timestamp of yesterday 11pm. At least 1 hour of chat history, at most 25hours
        var utcNow = DateTime.UtcNow;
        var todayUtc = new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, 23, 0, 0, DateTimeKind.Utc);
        var yesterdayUtc = todayUtc.AddDays(-1);
        var unixTimestamp = new DateTimeOffset(yesterdayUtc).ToUnixTimeSeconds();

        return $"SELECT * FROM chat_message_state WHERE chat_message_state.timestamp > {unixTimestamp}";
    }

    private static String[] GetGlobalSubscriptions()
    {
        var subscriptions = GlobalSubscriptions.ToList();
        subscriptions.Add($"SELECT * FROM player_shard_state WHERE entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM player_developer_notification_state WHERE entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM empire_player_log_state WHERE entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM player_username_state WHERE entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM friends_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM friends_state WHERE friend_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM blocked_player_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM blocked_player_state WHERE blocked_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM visibility_state WHERE entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM claim_member_state WHERE player_entity_id = {LocalPlayerEntityId}");
        // subscriptions.Add($"SELECT visibility_state.* FROM visibility_state JOIN friends_state ON visibility_state.entity_id = friends_state.friend_entity_id WHERE friends_state.owner_entity_id = {LocalPlayerEntityId}");
        // subscriptions.Add($"SELECT claim_member_state.* FROM claim_member_state JOIN friends_state ON claim_member_state.player_entity_id = friends_state.friend_entity_id WHERE friends_state.owner_entity_id = {LocalPlayerEntityId}");
        // subscriptions.Add($"SELECT signed_in_player_state.* FROM signed_in_player_state JOIN friends_state ON signed_in_player_state.entity_id = friends_state.friend_entity_id WHERE friends_state.owner_entity_id = {LocalPlayerEntityId}");
        // TODO: Subscribe to all friends_state where friend_entity_id is local player entity id
        // subscriptions.Add($"SELECT * FROM user_region_state WHERE identity = {SpacetimeService.Identity.ToQueryString()}"); // We can get the user region from mobile_entity_id, but if we are gonna subscribe for all our friends, we might as well subscribe for local player
        // TODO: Subscribe to all user_region_state of local player's friends
        subscriptions.Add($"SELECT * FROM chat_channel_permission_state WHERE player_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT chat_channel_state.* FROM chat_channel_state JOIN chat_channel_permission_state ON chat_channel_state.entity_id = chat_channel_permission_state.chat_channel_entity_id WHERE chat_channel_permission_state.player_entity_id = {LocalPlayerEntityId}");
        return subscriptions.ToArray();
    }

    private static String[] GetPlayerSubscriptions()
    {
        var subscriptions = new List<String>();
        var entityFilter = $"WHERE entity_id = {LocalPlayerEntityId}";
        subscriptions.Add($"SELECT * FROM player_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM mobile_entity_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM exploration_chunks_state_v2 {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_achievement_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_battle_action_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_building_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_cargo_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_claim_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_construction_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_craft_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_enemy_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_extract_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_item_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_lore_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_npc_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_paving_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_pillar_shaping_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_resource_placement_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_resource_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_ruins_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_secondary_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_vault_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM knowledge_deployable_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM satiation_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM stamina_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM player_prefs_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM onboarding_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM global_search_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM teleportation_energy_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM traveler_task_state WHERE player_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM alert_state WHERE player_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM lost_items_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM toolbar_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM closed_listing_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM vault_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM equipment_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM equipment_preset_state WHERE player_entity_id = {LocalPlayerEntityId}");

        subscriptions.Add($"SELECT * FROM inventory_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM inventory_state WHERE owner_entity_id = 0 AND player_owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM player_action_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM character_stats_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM experience_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM health_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM extract_outcome_state {entityFilter}");
        subscriptions.Add($"SELECT inventory_state.* FROM inventory_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        // the following line used to exist, but should no longer be necessary with the introduction of the previous subscription
        // subscriptions.Add($"SELECT inventory_state.* FROM inventory_state JOIN lost_items_state ON inventory_state.entity_id = lost_items_state.inventory_entity_id WHERE inventory_state.owner_entity_id = {LocalPlayerEntityId}"); // all private lost item inventories

        subscriptions.Add($"SELECT * FROM duel_state WHERE initiator_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM duel_state WHERE acceptor_entity_id = {LocalPlayerEntityId}");

        subscriptions.Add($"SELECT * FROM player_housing_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM player_housing_moving_cost_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM player_username_state {entityFilter}");
        subscriptions.Add($"SELECT * FROM deployable_collectible_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM placeable_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT location_state.* FROM location_state JOIN placeable_state ON location_state.entity_id = placeable_state.entity_id WHERE placeable_state.owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM player_settings_state WHERE entity_id = {LocalPlayerEntityId}");

        subscriptions.Add($"SELECT * FROM user_state WHERE entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM player_notification_event WHERE player_entity_id = {LocalPlayerEntityId}");

        //Events
        subscriptions.Add($"SELECT * FROM player_region_transfer_event WHERE player_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM player_set_name_outcome_event WHERE player_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM player_signed_out_event WHERE identity = {SpacetimeService.Identity.ToQueryString()}");
        subscriptions.Add("SELECT * FROM player_move_event");
        subscriptions.Add("SELECT * FROM entity_attack_start_event");
        subscriptions.Add("SELECT * FROM extract_start_event");
        subscriptions.Add("SELECT * FROM craft_initiate_start_event");
        subscriptions.Add("SELECT * FROM craft_continue_start_event");
        subscriptions.Add("SELECT * FROM project_site_advance_project_start_event");
        subscriptions.Add("SELECT * FROM terraform_start_event");
        subscriptions.Add("SELECT * FROM building_repair_start_event");
        subscriptions.Add("SELECT * FROM building_deconstruct_start_event");
        subscriptions.Add("SELECT * FROM claim_resupply_start_event");
        subscriptions.Add("SELECT * FROM empire_resupply_node_start_event");
        subscriptions.Add("SELECT * FROM item_convert_start_event");
        subscriptions.Add("SELECT * FROM emote_start_event");
        subscriptions.Add("SELECT * FROM deployable_deploy_start_event");
        subscriptions.Add("SELECT * FROM deployable_store_start_event");
        subscriptions.Add("SELECT * FROM placeable_place_start_event");
        subscriptions.Add("SELECT * FROM placeable_interact_start_event");
        subscriptions.Add("SELECT * FROM paving_place_tile_start_event");
        subscriptions.Add("SELECT * FROM paving_destroy_tile_start_event");
        subscriptions.Add("SELECT * FROM pillar_shaping_place_pillar_start_event");
        subscriptions.Add("SELECT * FROM pillar_shaping_destroy_start_event");
        subscriptions.Add("SELECT * FROM player_climb_start_event");
        subscriptions.Add("SELECT * FROM player_teleport_home_start_event");
        subscriptions.Add("SELECT * FROM player_teleport_waystone_start_event");
        subscriptions.Add("SELECT * FROM prospect_start_event");
        subscriptions.Add("SELECT * FROM sleep_event");
        subscriptions.Add("SELECT * FROM set_home_event");
        subscriptions.Add("SELECT * FROM player_death_start_event");
        subscriptions.Add("SELECT * FROM attack_impact_event");
        subscriptions.Add("SELECT * FROM attack_event");
        subscriptions.Add("SELECT * FROM enemy_move_event");
        subscriptions.Add("SELECT * FROM extract_event");
        subscriptions.Add("SELECT * FROM resource_depleted_event");
        subscriptions.Add("SELECT * FROM deployable_move_event");
        subscriptions.Add("SELECT * FROM player_teleport_event");
        subscriptions.Add("SELECT * FROM player_death_event");
        subscriptions.Add("SELECT * FROM deployable_disembark_event");
        subscriptions.Add("SELECT * FROM deployable_mount_event");
        subscriptions.Add("SELECT * FROM server_teleport_event");
        subscriptions.Add($"SELECT * FROM environment_damage_event WHERE player_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM threat_state WHERE target_entity_id = {LocalPlayerEntityId}");

        subscriptions.Add($"SELECT * FROM action_bar_state WHERE player_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM ability_state WHERE owner_entity_id = {LocalPlayerEntityId}");
        subscriptions.Add($"SELECT * FROM crumb_trail_contribution_spent_state WHERE player_entity_id = {LocalPlayerEntityId}");

        subscriptions.Add($"SELECT * FROM quest_chain_state WHERE player_entity_id = {LocalPlayerEntityId}");

        subscriptions.Add($"SELECT * FROM prospecting_participants");
        subscriptions.Add($"SELECT * FROM exposed_breadcrumbs");
        subscriptions.Add($"SELECT * FROM traveler_task_credit_state WHERE player_entity_id = {LocalPlayerEntityId}");

        return subscriptions.ToArray();
    }

    private static string[] GetRegionSubscriptionForChunk(ChunkCoordinates chunk)
    {
        var chunkIndex = TerrainChunkState.CalculateChunkIndex(chunk);
        var subscriptions = new List<string>(60);
        string LocationOwnerJoin(string tableName) => $"JOIN location_state ON {tableName}.owner_entity_id = location_state.entity_id";
        string LocationJoin(string tableName) => $"JOIN location_state ON {tableName}.entity_id = location_state.entity_id";
        string LocationJoinOnColumn(string tableName, string tableColumn) => $"JOIN location_state ON {tableName}.{tableColumn} = location_state.entity_id";
        string MobileEntityOwnerJoin(string tableName) => $"JOIN mobile_entity_state ON {tableName}.owner_entity_id = mobile_entity_state.entity_id";
        string MobileEntityJoin(string tableName) => $"JOIN mobile_entity_state ON {tableName}.entity_id = mobile_entity_state.entity_id";
        string MobileEntityJoinOnColumn(string tableName, string tableColumn) => $"JOIN mobile_entity_state ON {tableName}.{tableColumn} = mobile_entity_state.entity_id";

        subscriptions.Add($"SELECT building_state.* FROM building_state {LocationJoin("building_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT building_nickname_state.* FROM building_nickname_state {LocationJoin("building_nickname_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT progressive_action_state.* FROM progressive_action_state {LocationJoinOnColumn("progressive_action_state", "building_entity_id")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT public_progressive_action_state.* FROM public_progressive_action_state {LocationJoinOnColumn("public_progressive_action_state", "building_entity_id")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT passive_craft_state.* FROM passive_craft_state {LocationJoinOnColumn("passive_craft_state", "building_entity_id")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT inventory_state.* FROM inventory_state {LocationJoinOnColumn("inventory_state", "owner_entity_id")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT loot_chest_state.* FROM loot_chest_state {LocationJoin("loot_chest_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT dropped_inventory_state.* FROM dropped_inventory_state {LocationJoin("dropped_inventory_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT dropped_inventory_ownership_timer.* FROM dropped_inventory_ownership_timer {LocationJoin("dropped_inventory_ownership_timer")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT dropped_inventory_despawn_timer.* FROM dropped_inventory_despawn_timer {LocationJoin("dropped_inventory_despawn_timer")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT portal_state.* FROM portal_state {LocationJoin("portal_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT paved_tile_state.* FROM paved_tile_state {LocationJoin("paved_tile_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT pillar_shaping_state.* FROM pillar_shaping_state {LocationJoin("pillar_shaping_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT footprint_tile_state.* FROM footprint_tile_state {LocationJoin("footprint_tile_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT placeable_state.* FROM placeable_state {LocationJoin("placeable_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT resource_state.* FROM resource_state {LocationJoin("resource_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT player_note_state.* FROM player_note_state {LocationJoin("player_note_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT light_source_state.* FROM light_source_state {LocationJoin("light_source_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT infrastructure_fuel_state.* FROM infrastructure_fuel_state {LocationJoin("infrastructure_fuel_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT * FROM location_state WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT health_state.* FROM health_state {LocationJoin("health_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT resource_health_state.* FROM resource_health_state {LocationJoin("resource_health_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT resource_growth_timer.* FROM resource_growth_timer {LocationJoin("resource_growth_timer")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT placeable_growth_timer.* FROM placeable_growth_timer {LocationJoin("placeable_growth_timer")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT claim_tile_state.* FROM claim_tile_state {LocationJoin("claim_tile_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT * FROM terrain_chunk_state WHERE chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT player_use_elevator_timer.* FROM player_use_elevator_timer {LocationJoinOnColumn("player_use_elevator_timer", "origin_platform_entity_id")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT crumb_trail_contribution_lock_state.* FROM crumb_trail_contribution_lock_state {LocationJoin("crumb_trail_contribution_lock_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT project_site_state.* FROM project_site_state {LocationJoin("project_site_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT health_state.* FROM health_state {MobileEntityJoin("health_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT inventory_state.* FROM inventory_state {MobileEntityJoinOnColumn("inventory_state", "owner_entity_id")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT combat_immunity_state.* FROM combat_immunity_state {MobileEntityJoin("combat_immunity_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT on_durability_zero_timer.* FROM on_durability_zero_timer {MobileEntityJoinOnColumn("on_durability_zero_timer", "player_entity_id")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT npc_state.* FROM npc_state {MobileEntityJoin("npc_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT target_state.* FROM target_state {MobileEntityJoin("target_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT combat_state.* FROM combat_state {MobileEntityJoin("combat_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT attack_outcome_state.* FROM attack_outcome_state {MobileEntityJoin("attack_outcome_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT attack_outcome_state.* FROM attack_outcome_state {LocationJoin("attack_outcome_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT deployable_state_v2.* FROM deployable_state_v2 {MobileEntityJoin("deployable_state_v2")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT mounting_state.* FROM mounting_state {MobileEntityJoin("mounting_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT enemy_state.* FROM enemy_state {MobileEntityJoin("enemy_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT targetable_state.* FROM targetable_state {MobileEntityJoin("targetable_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT active_buff_state.* FROM active_buff_state {MobileEntityJoin("active_buff_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT prospecting_state.* FROM prospecting_state {MobileEntityJoin("prospecting_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");   // need to see other players prospecting results
        subscriptions.Add($"SELECT trade_order_state.* FROM trade_order_state {LocationJoinOnColumn("trade_order_state", "shop_entity_id")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT trade_order_state.* FROM trade_order_state {MobileEntityJoinOnColumn("trade_order_state", "shop_entity_id")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT barter_stall_state.* FROM barter_stall_state {LocationJoin("barter_stall_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT barter_stall_state.* FROM barter_stall_state {MobileEntityJoin("barter_stall_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT character_stats_state.* FROM character_stats_state {MobileEntityJoin("character_stats_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT experience_state.* FROM experience_state {MobileEntityJoin("experience_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT * FROM player_action_state WHERE chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT vault_state.* FROM vault_state {MobileEntityJoin("vault_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT equipment_state.* FROM equipment_state {MobileEntityJoin("equipment_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT equipment_preset_state.* FROM equipment_preset_state {MobileEntityJoinOnColumn("equipment_preset_state", "player_entity_id")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT player_state.* FROM player_state {MobileEntityJoin("player_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT player_username_state.* FROM player_username_state {MobileEntityJoin("player_username_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT threat_state.* FROM threat_state {MobileEntityOwnerJoin("threat_state")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT threat_state.* FROM threat_state {LocationOwnerJoin("threat_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT * FROM mobile_entity_state WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT attack_impact_timer_migrated.* FROM attack_impact_timer_migrated {MobileEntityJoinOnColumn("attack_impact_timer_migrated", "attacker_entity_id")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        return subscriptions.ToArray();
    }

    private static string[] GetRegionExtendedSubscriptionForChunk(ChunkCoordinates chunk)
    {
        var chunkIndex = TerrainChunkState.CalculateChunkIndex(chunk);
        var subscriptions = new List<string>(7);
        string LocationJoin(string tableName) => $"JOIN location_state ON {tableName}.entity_id = location_state.entity_id";
        string MobileEntityJoin(string tableName) => $"JOIN mobile_entity_state ON {tableName}.entity_id = mobile_entity_state.entity_id";

        // Terrain, large project footprints, and deployables all require the full 5x5 window.
        subscriptions.Add($"SELECT * FROM terrain_chunk_state WHERE chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT project_site_state.* FROM project_site_state {LocationJoin("project_site_state")} WHERE location_state.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT deployable_state_v2.* FROM deployable_state_v2 {MobileEntityJoin("deployable_state_v2")} WHERE mobile_entity_state.chunk_index = {chunkIndex}");
        // The inner 3x3 already includes these rows through the full location/building/resource queries.
        subscriptions.Add($"SELECT location_state.* FROM location_state JOIN distant_visible_entity ON distant_visible_entity.entity_id = location_state.entity_id WHERE distant_visible_entity.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT building_state.* FROM building_state JOIN distant_visible_entity ON distant_visible_entity.entity_id = building_state.entity_id WHERE distant_visible_entity.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT resource_state.* FROM resource_state JOIN distant_visible_entity ON distant_visible_entity.entity_id = resource_state.entity_id WHERE distant_visible_entity.chunk_index = {chunkIndex}");
        subscriptions.Add($"SELECT resource_health_state.* FROM resource_health_state JOIN distant_visible_entity ON distant_visible_entity.entity_id = resource_health_state.entity_id WHERE distant_visible_entity.chunk_index = {chunkIndex}");
        return subscriptions.ToArray();
    }

    private static string[] GetDimensionSubscriptions(uint dimensionId)
    {
        return new[]
        {
            $"SELECT * FROM dimension_description_state WHERE dimension_id = {dimensionId}",
            $"SELECT player_housing_state.* FROM player_housing_state JOIN dimension_description_state ON player_housing_state.network_entity_id = dimension_description_state.dimension_network_entity_id WHERE dimension_description_state.dimension_id = {dimensionId}"
        };
    }
}