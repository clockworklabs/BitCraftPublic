using BitCraft;
using BitCraft.Spacetime;

namespace BotClient.Bots;

public class BotSubscriptions(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId)
{
    private SubscriptionHandle _staticSubscriptions;
    private BitCraft.Global.SubscriptionHandle _globalSubscriptions;
    private SubscriptionHandle _playerSubscriptions;
    private SubscriptionHandle _chunkSubscriptions;

    #region Copied from Client

    private const int EntityRadius = 3 * ((int)(TerrainChunkState.Width * 1.5) - 1);
    private const int ExtendedEntityRadius = 3 * ((int)(TerrainChunkState.Width * 2.0) - 1); //~4x4 instead of 5x5
    public const int EntityChunkRadius = 1;
    public const int EntityChunkDiameter = EntityChunkRadius * 2 + 1;
    public const int SubscriptionEntityChunksCount = EntityChunkDiameter * EntityChunkDiameter;
    public const int ExtendedEntityChunkRadius = 2; //Some entities (ex. ProjectSiteState) have large footprints, so we need to know footprint owner that may be outside EntityChunkRadius
    public const int ExtendedEntityChunkDiameter = ExtendedEntityChunkRadius * 2 + 1;
    public const int SubscriptionExtendedEntityChunksCount = ExtendedEntityChunkDiameter * ExtendedEntityChunkDiameter;
    public const int TerrainChunkRadius = 2;
    public const int TerrainChunkDiameter = TerrainChunkRadius * 2 + 1;
    public const int SubscriptionTerrainChunksCount = TerrainChunkDiameter * TerrainChunkDiameter;

    private static List<string> ActiveRegionSubscriptions = new List<string>(256);
    private static readonly List<string> ChunkIdFilterForLocation = new List<string>(SubscriptionEntityChunksCount);
    private static readonly List<string> ChunkIdFilterForMobileEntity = new List<string>(SubscriptionEntityChunksCount);
    private static readonly List<string> ChunkIdFilterForEntity = new List<string>(SubscriptionEntityChunksCount);
    private static readonly List<string> ChunkIdFilterForLocationExtended = new List<string>(SubscriptionExtendedEntityChunksCount);
    private static readonly List<string> ChunkIdFilterForMobileEntityExtended = new List<string>(SubscriptionEntityChunksCount);
    private static readonly List<string> ChunkIdFilterForDistantVisibleEntities = new List<string>();
    private static readonly List<string> ChunkIdFilter = new List<string>(SubscriptionTerrainChunksCount);

    private static readonly string[] StaticDataSubscriptions =
    {
        "SELECT * FROM achievement_desc",
        "SELECT * FROM alert_desc",
        "SELECT * FROM biome_desc",
        "SELECT * FROM buff_type_desc",
        "SELECT * FROM buff_desc",
        "SELECT * FROM building_desc",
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
        "SELECT * FROM crafting_recipe_desc",
        "SELECT * FROM deconstruction_recipe_desc",
        "SELECT * FROM empire_notification_desc",
        "SELECT * FROM empire_supplies_desc",
        "SELECT * FROM empire_territory_desc",
        "SELECT * FROM emote_desc",
        "SELECT * FROM empire_color_desc",
        "SELECT * FROM empire_icon_desc",
        "SELECT * FROM enemy_desc",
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
        "SELECT * FROM item_desc",
        "SELECT * FROM item_conversion_recipe_desc",
        "SELECT * FROM item_list_desc",
        "SELECT * FROM knowledge_scroll_desc",
        "SELECT * FROM loot_chest_desc",
        "SELECT * FROM loot_table_desc",
        "SELECT * FROM npc_desc",
        "SELECT * FROM parameters_desc",
        "SELECT * FROM pathfinding_desc",
        "SELECT * FROM paving_tile_desc",
        "SELECT * FROM pillar_shaping_desc",
        "SELECT * FROM resource_desc",
        "SELECT * FROM resource_placement_recipe_desc",
        "SELECT * FROM secondary_knowledge_desc",
        "SELECT * FROM skill_desc",
        "SELECT * FROM teleport_item_desc",
        "SELECT * FROM terraform_recipe_desc",
        "SELECT * FROM tool_desc",
        "SELECT * FROM tool_type_desc",
        "SELECT * FROM traveler_trade_order_desc",
        "SELECT * FROM deployable_desc",
        "SELECT * FROM weapon_desc",
        "SELECT * FROM weapon_type_desc",
        "SELECT * FROM wall_desc",
        "SELECT * FROM gate_desc",
        "SELECT * FROM terraform_progress_state",
        "SELECT * FROM elevator_desc",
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
    };

    private static readonly string[] RegionWideSubscriptions =
    {
        // Global tables                
        "SELECT * FROM admin_broadcast",
        "SELECT * FROM globals",
        "SELECT * FROM world_region_state",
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
        "SELECT * FROM marketplace_state",
        "SELECT building_state.* FROM building_state JOIN dungeon_state ON building_state.entity_id = dungeon_state.entity_id",
    };

    private static readonly string[] GlobalSubscriptions =
    {
        "SELECT * FROM admin_broadcast",
        "SELECT * FROM region_connection_info",
        "SELECT * FROM player_vote_state",
        "SELECT * FROM region_population_info",
        "SELECT * FROM world_region_name_state",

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
        "SELECT * FROM empire_expansion_state",       // all - for map
        "SELECT * FROM empire_foundry_state",       // TODO should we filter this? Does it matter?
        "SELECT * FROM empire_siege_engine_state",       // TODO should we filter this? Does it matter?
        "SELECT * FROM chat_message_state",          // RLS filters irrelevent messages
        "SELECT * FROM direct_message_state",          // RLS filters irrelevent messages // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
    };

    private static (int minX, int minZ, int maxX, int maxZ) CoordinateBoundsInRadius(ChunkCoordinates center, int radius)
    {
        var chunkCenter = center.CenterLargeTile().CenterTile.ToOffsetCoordinates();

        var minX = Math.Max(chunkCenter.X - EntityRadius, 0);
        var maxX = chunkCenter.X + EntityRadius;
        var minZ = Math.Max(chunkCenter.Z - EntityRadius, 0);
        var maxZ = chunkCenter.Z + EntityRadius;

        var topRight = (FloatHexTile)SmallHexTile.FromOffsetCoordinates(maxX, maxZ, 0);
        var bottomLeft = (FloatHexTile)SmallHexTile.FromOffsetCoordinates(minX, minZ, 0);

        var maxFloatX = Math.Max(topRight.Coordinates.ToOffsetCoordinates().X, 0);
        var maxFloatZ = topRight.Coordinates.ToOffsetCoordinates().Z;
        var minFloatX = Math.Max(bottomLeft.Coordinates.ToOffsetCoordinates().X, 0);
        var minFloatZ = bottomLeft.Coordinates.ToOffsetCoordinates().Z;

        return (minFloatX, minFloatZ, maxFloatX, maxFloatZ);
    }

    private static void GenerateChunkFilters(ChunkCoordinates center, int minRadius, int maxRadius, string formatString, List<string> collector)
    {
        var minChunkX = (short)Math.Max(center.X - maxRadius, 0);
        var maxChunkX = center.X + maxRadius;
        var minChunkZ = (short)Math.Max(center.Z - maxRadius, 0);
        var maxChunkZ = center.Z + maxRadius;

        //We COULD subscribe to chunk ranges, and that WOULD result in better individual performance,
        //HOWEVER STDB dedups subscriptions for incremental evaluation, and that doesn't work with ranges,
        //So subscribing to individual chunks is slower INDIVIDUALLY, but faster with many players
        //https://discord.com/channels/931210784011321394/1067212802990813194/1291099545618612254
        for (short x = minChunkX; x <= maxChunkX; x++)
        {
            for (short z = minChunkZ; z <= maxChunkZ; z++)
            {
                if (Math.Abs(center.X - x) < minRadius && Math.Abs(center.Z - z) < minRadius)
                {
                    continue;
                }

                var chunkCoord = new ChunkCoordinates(x, z, center.Dimension);
                var chunkIndex = TerrainChunkState.CalculateChunkIndex(chunkCoord);
                collector.Add(string.Format(formatString, chunkIndex));
            }
        }
    }

    private static void AddSubscriptionWithLocationFilters(string baseQuery, List<string> locationsFilters)
    {
        foreach (var loc in locationsFilters)
        {
            ActiveRegionSubscriptions.Add($@"{baseQuery} {loc}");
        }
    }

    private string[] GetLocalSubscriptions(ChunkCoordinates newChunkCoordinates)
    {
        ActiveRegionSubscriptions.Clear();

        var dimension = newChunkCoordinates.Dimension;

        (int minFloatX, int minFloatZ, int maxFloatX, int maxFloatZ) = CoordinateBoundsInRadius(newChunkCoordinates, EntityRadius);
        (int minExtendedFloatX, int minExtendedFloatZ, int maxExtendedFloatX, int maxExtendedFloatZ) = CoordinateBoundsInRadius(newChunkCoordinates, ExtendedEntityRadius);

        ChunkIdFilterForLocation.Clear();
        ChunkIdFilterForMobileEntity.Clear();
        ChunkIdFilterForEntity.Clear();
        ChunkIdFilterForLocationExtended.Clear();
        ChunkIdFilterForMobileEntityExtended.Clear();
        ChunkIdFilterForDistantVisibleEntities.Clear();
        ChunkIdFilter.Clear();
        if (newChunkCoordinates.Dimension != Dimensions.OVERWORLD)
        {
            var chunkIndex = TerrainChunkState.CalculateChunkIndex(newChunkCoordinates);
            ChunkIdFilterForLocation.Add($@"WHERE location_state.chunk_index = {chunkIndex}");
            ChunkIdFilterForMobileEntity.Add($@"WHERE mobile_entity_state.chunk_index = {chunkIndex}");
            ChunkIdFilterForEntity.Add($@"WHERE chunk_index = {chunkIndex}");
            ChunkIdFilterForLocationExtended.Add($@"WHERE location_state.chunk_index = {chunkIndex}");
            ChunkIdFilterForMobileEntityExtended.Add($@"WHERE mobile_entity_state.chunk_index = {chunkIndex}");
            ChunkIdFilter.Add($@"WHERE chunk_index = {chunkIndex}");
        }
        else
        {
            GenerateChunkFilters(newChunkCoordinates, 0, EntityChunkRadius, "WHERE location_state.chunk_index = {0}", ChunkIdFilterForLocation);
            GenerateChunkFilters(newChunkCoordinates, 0, EntityChunkRadius, "WHERE mobile_entity_state.chunk_index = {0}", ChunkIdFilterForMobileEntity);
            GenerateChunkFilters(newChunkCoordinates, 0, ExtendedEntityChunkRadius, "WHERE location_state.chunk_index = {0}", ChunkIdFilterForLocationExtended);
            GenerateChunkFilters(newChunkCoordinates, 0, ExtendedEntityChunkRadius, "WHERE mobile_entity_state.chunk_index = {0}", ChunkIdFilterForMobileEntityExtended);
            GenerateChunkFilters(newChunkCoordinates, EntityChunkRadius + 1, TerrainChunkRadius, "WHERE distant_visible_entity.chunk_index = {0}", ChunkIdFilterForDistantVisibleEntities);
            GenerateChunkFilters(newChunkCoordinates, 0, TerrainChunkRadius, "WHERE chunk_index = {0}", ChunkIdFilter);
            GenerateChunkFilters(newChunkCoordinates, 0, EntityChunkRadius, "WHERE chunk_index = {0}", ChunkIdFilterForEntity);
        }

        Func<string, string> LocationOwnerJoin = tableName => $"JOIN location_state ON {tableName}.owner_entity_id = location_state.entity_id";
        Func<string, string> LocationJoin = tableName => $"JOIN location_state ON {tableName}.entity_id = location_state.entity_id";
        Func<string, string, string> LocationJoinOnColumn = (tableName, tableColumn) => $"JOIN location_state ON {tableName}.{tableColumn} = location_state.entity_id";

        Func<string, string> MobileEntityOwnerJoin = tableName => $"JOIN mobile_entity_state ON {tableName}.owner_entity_id = mobile_entity_state.entity_id";
        Func<string, string> MobileEntityJoin = tableName => $"JOIN mobile_entity_state ON {tableName}.entity_id = mobile_entity_state.entity_id";
        Func<string, string, string> MobileEntityJoinOnColumn = (tableName, tableColumn) => $"JOIN mobile_entity_state ON {tableName}.{tableColumn} = mobile_entity_state.entity_id";


        AddSubscriptionWithLocationFilters($"SELECT building_state.* FROM building_state {LocationJoin("building_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT building_nickname_state.* FROM building_nickname_state {LocationJoin("building_nickname_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT progressive_action_state.* FROM progressive_action_state {LocationJoinOnColumn("progressive_action_state", "building_entity_id")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT passive_craft_state.* FROM passive_craft_state {LocationJoinOnColumn("passive_craft_state", "building_entity_id")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT inventory_state.* FROM inventory_state {LocationJoinOnColumn("inventory_state", "owner_entity_id")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT loot_chest_state.* FROM loot_chest_state {LocationJoin("loot_chest_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT dropped_inventory_state.* FROM dropped_inventory_state {LocationJoin("dropped_inventory_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT dropped_inventory_ownership_timer.* FROM dropped_inventory_ownership_timer {LocationJoin("dropped_inventory_ownership_timer")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT dropped_inventory_despawn_timer.* FROM dropped_inventory_despawn_timer {LocationJoin("dropped_inventory_despawn_timer")}", ChunkIdFilterForLocation);

        AddSubscriptionWithLocationFilters($"SELECT portal_state.* FROM portal_state {LocationJoin("portal_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT paved_tile_state.* FROM paved_tile_state {LocationJoin("paved_tile_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT pillar_shaping_state.* FROM pillar_shaping_state {LocationJoin("pillar_shaping_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT footprint_tile_state.* FROM footprint_tile_state {LocationJoin("footprint_tile_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT resource_state.* FROM resource_state {LocationJoin("resource_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT player_note_state.* FROM player_note_state {LocationJoin("player_note_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT light_source_state.* FROM light_source_state {LocationJoin("light_source_state")} ", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT * FROM location_state", ChunkIdFilterForLocation);
        // this one only returns non-mobile entities health (buildings, deposits, etc.)
        AddSubscriptionWithLocationFilters($"SELECT health_state.* FROM health_state {LocationJoin("health_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT resource_health_state.* FROM resource_health_state {LocationJoin("resource_health_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT claim_tile_state.* FROM claim_tile_state {LocationJoin("claim_tile_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT * FROM terrain_chunk_state", ChunkIdFilter);
        AddSubscriptionWithLocationFilters($"SELECT player_use_elevator_timer.* FROM player_use_elevator_timer {LocationJoinOnColumn("player_use_elevator_timer", "origin_platform_entity_id")}", ChunkIdFilterForLocation);

        //Location-based subscriptions that need extended range (5x5 chunks instead of 3x3)
        //Ex. Project sites can have large footprints, so we need to know what site a specific footprint belongs to, even if it's in a different chunk
        AddSubscriptionWithLocationFilters($"SELECT project_site_state.* FROM project_site_state {LocationJoin("project_site_state")}", ChunkIdFilterForLocationExtended);

        // HealthStates and InventoryStates for mobile entities
        AddSubscriptionWithLocationFilters($"SELECT health_state.* FROM health_state {MobileEntityJoin("health_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT inventory_state.* FROM inventory_state {MobileEntityJoinOnColumn("inventory_state", "owner_entity_id")}", ChunkIdFilterForMobileEntity);

        // Action States of everything loaded in chunks
        AddSubscriptionWithLocationFilters($"SELECT action_state.* FROM action_state {MobileEntityJoinOnColumn("action_state", "owner_entity_id")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT on_durability_zero_timer.* FROM on_durability_zero_timer {MobileEntityJoinOnColumn("on_durability_zero_timer", "player_entity_id")}", ChunkIdFilterForMobileEntity);

        // This will need to be joined on MobileEntityState before we hit too many players
        // We need this because UserState holds the player's identity which is what we use
        // To identify which actor is doing an action
        // For now, we can subscribe only to signed in players
        ActiveRegionSubscriptions.Add($"SELECT user_state.* FROM user_state JOIN signed_in_player_state ON signed_in_player_state.entity_id = user_state.entity_id WHERE signed_in_player_state.entity_id>0");
        ActiveRegionSubscriptions.Add($"SELECT * FROM user_state WHERE entity_id = {entityId}");

        AddSubscriptionWithLocationFilters($"SELECT npc_state.* FROM npc_state {MobileEntityJoin("npc_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT target_state.* FROM target_state {MobileEntityJoin("target_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT combat_state.* FROM combat_state {MobileEntityJoin("combat_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT attack_outcome_state.* FROM attack_outcome_state {MobileEntityJoin("attack_outcome_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT attack_outcome_state.* FROM attack_outcome_state {LocationJoin("attack_outcome_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT deployable_state.* FROM deployable_state {MobileEntityJoin("deployable_state")}", ChunkIdFilterForMobileEntityExtended);
        AddSubscriptionWithLocationFilters($"SELECT mounting_state.* FROM mounting_state {MobileEntityJoin("mounting_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT enemy_state.* FROM enemy_state {MobileEntityJoin("enemy_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT targetable_state.* FROM targetable_state {MobileEntityJoin("targetable_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT active_buff_state.* FROM active_buff_state {MobileEntityJoin("active_buff_state")}", ChunkIdFilterForMobileEntity);

        // Trade orders rely on both mobileentity and location since they can be issued from deployables and buildings. They don't have an individual location anymore.
        AddSubscriptionWithLocationFilters($"SELECT trade_order_state.* FROM trade_order_state {LocationJoinOnColumn("trade_order_state", "shop_entity_id")} ", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT trade_order_state.* FROM trade_order_state {MobileEntityJoinOnColumn("trade_order_state", "shop_entity_id")} ", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT barter_stall_state.* FROM barter_stall_state {LocationJoin("barter_stall_state")}", ChunkIdFilterForLocation);
        AddSubscriptionWithLocationFilters($"SELECT barter_stall_state.* FROM barter_stall_state {MobileEntityJoin("barter_stall_state")}", ChunkIdFilterForMobileEntity);

        // Player Data for OTHER players
        AddSubscriptionWithLocationFilters($"SELECT character_stats_state.* FROM character_stats_state {MobileEntityJoin("character_stats_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT experience_state.* FROM experience_state {MobileEntityJoin("experience_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT * FROM player_action_state", ChunkIdFilterForEntity);
        AddSubscriptionWithLocationFilters($"SELECT vault_state.* FROM vault_state {MobileEntityJoin("vault_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT equipment_state.* FROM equipment_state {MobileEntityJoin("equipment_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT player_state.* FROM player_state {MobileEntityJoin("player_state")}", ChunkIdFilterForMobileEntity);
        AddSubscriptionWithLocationFilters($"SELECT player_username_state.* FROM player_username_state {MobileEntityJoin("player_username_state")}", ChunkIdFilterForMobileEntity);

        // Misc
        ActiveRegionSubscriptions.Add($"SELECT * FROM dimension_description_state WHERE dimension_id = {dimension}");
        AddSubscriptionWithLocationFilters($"SELECT threat_state.* FROM threat_state {MobileEntityJoin("threat_state")}", ChunkIdFilterForMobileEntity);
        // Do we need building threat tables? maybe not? unsure.
        AddSubscriptionWithLocationFilters($"SELECT threat_state.* FROM threat_state {LocationOwnerJoin("threat_state")}", ChunkIdFilterForLocation);

        // Location table subscriptions that aren't the player's
        AddSubscriptionWithLocationFilters($"SELECT * FROM mobile_entity_state", ChunkIdFilterForMobileEntity);

        //Distant visible entities
        AddSubscriptionWithLocationFilters($"SELECT location_state.* FROM location_state JOIN distant_visible_entity ON distant_visible_entity.entity_id = location_state.entity_id", ChunkIdFilterForDistantVisibleEntities);
        AddSubscriptionWithLocationFilters($"SELECT building_state.* FROM building_state JOIN distant_visible_entity ON distant_visible_entity.entity_id = building_state.entity_id", ChunkIdFilterForDistantVisibleEntities);

        //Events
        ActiveRegionSubscriptions.Add($"SELECT * FROM player_region_transfer_event WHERE player_entity_id = {entityId}");
        ActiveRegionSubscriptions.Add($"SELECT * FROM player_set_name_outcome_event WHERE player_entity_id = {entityId}");
        ActiveRegionSubscriptions.Add($"SELECT * FROM player_notification_event WHERE player_entity_id = {entityId}");
        return ActiveRegionSubscriptions.ToArray();
    }

    #endregion

    private async Task<SubscriptionHandle> InitStaticSubscriptionsAsync() => await SubscribeAsync(nameof(InitStaticSubscriptionsAsync), RegionWideSubscriptions.Concat(StaticDataSubscriptions).ToArray());

    private async Task<SubscriptionHandle> InitPlayerSubscriptionsAsync()
    {
        var entityIdFilter = $"WHERE entity_id = {entityId}";
        var playerEntityIdFilter = $"WHERE player_entity_id = {entityId}";
        var ownerEntityIdFilter = $"WHERE owner_entity_id = {entityId}";
        var subscriptionQueries = new[]
        {
            $"SELECT * FROM player_state {entityIdFilter}",
            $"SELECT * FROM mobile_entity_state {entityIdFilter}",
            $"SELECT * FROM exploration_chunks_state {entityIdFilter}",
            $"SELECT * FROM knowledge_achievement_state {entityIdFilter}",
            $"SELECT * FROM knowledge_battle_action_state {entityIdFilter}",
            $"SELECT * FROM knowledge_building_state {entityIdFilter}",
            $"SELECT * FROM knowledge_cargo_state {entityIdFilter}",
            $"SELECT * FROM knowledge_claim_state {entityIdFilter}",
            $"SELECT * FROM knowledge_construction_state {entityIdFilter}",
            $"SELECT * FROM knowledge_craft_state {entityIdFilter}",
            $"SELECT * FROM knowledge_enemy_state {entityIdFilter}",
            $"SELECT * FROM knowledge_extract_state {entityIdFilter}",
            $"SELECT * FROM knowledge_item_state {entityIdFilter}",
            $"SELECT * FROM knowledge_lore_state {entityIdFilter}",
            $"SELECT * FROM knowledge_npc_state {entityIdFilter}",
            $"SELECT * FROM knowledge_paving_state {entityIdFilter}",
            $"SELECT * FROM knowledge_pillar_shaping_state {entityIdFilter}",
            $"SELECT * FROM knowledge_resource_placement_state {entityIdFilter}",
            $"SELECT * FROM knowledge_resource_state {entityIdFilter}",
            $"SELECT * FROM knowledge_ruins_state {entityIdFilter}",
            $"SELECT * FROM knowledge_secondary_state {entityIdFilter}",
            $"SELECT * FROM knowledge_vault_state {entityIdFilter}",
            $"SELECT * FROM knowledge_deployable_state {entityIdFilter}",
            $"SELECT * FROM satiation_state {entityIdFilter}",
            $"SELECT * FROM stamina_state {entityIdFilter}",
            $"SELECT * FROM player_prefs_state {entityIdFilter}",
            $"SELECT * FROM onboarding_state {entityIdFilter}",
            $"SELECT * FROM global_search_state {entityIdFilter}",
            $"SELECT * FROM teleportation_energy_state {entityIdFilter}",
            $"SELECT * FROM traveler_task_state {playerEntityIdFilter}",
            $"SELECT * FROM alert_state {playerEntityIdFilter}",
            $"SELECT * FROM lost_items_state {ownerEntityIdFilter}",
            $"SELECT * FROM toolbar_state {ownerEntityIdFilter}",
            $"SELECT * FROM buy_order_state {ownerEntityIdFilter}",
            $"SELECT * FROM sell_order_state {ownerEntityIdFilter}",
            $"SELECT * FROM vault_state {entityIdFilter}",
            $"SELECT * FROM equipment_state {entityIdFilter}",
            $"SELECT * FROM inventory_state {ownerEntityIdFilter}",
            $"SELECT * FROM action_state {ownerEntityIdFilter}",
            $"SELECT * FROM player_action_state {entityIdFilter}",
            $"SELECT * FROM character_stats_state {entityIdFilter}",
            $"SELECT * FROM experience_state {entityIdFilter}",
            $"SELECT * FROM health_state {entityIdFilter}",
            $"SELECT * FROM extract_outcome_state {entityIdFilter}",
            $"SELECT inventory_state.* FROM inventory_state {ownerEntityIdFilter}",
            $"SELECT * FROM player_housing_state {entityIdFilter}",
            $"SELECT * FROM player_username_state {entityIdFilter}",
            $"SELECT * FROM deployable_collectible_state {ownerEntityIdFilter}",
            $"SELECT * FROM player_region_transfer_event {playerEntityIdFilter}",
            $"SELECT * FROM player_set_name_outcome_event {playerEntityIdFilter}"
        };

        return await SubscribeAsync(nameof(InitPlayerSubscriptionsAsync), subscriptionQueries);
    }

    private BitCraft.Global.SubscriptionHandle InitGlobalSubscriptionsAsync()
    {
        var entityIdFilter = $"WHERE entity_id = {entityId}";
        var subscriptionQueries = GlobalSubscriptions.Concat(new[]
            {
                $"SELECT * FROM player_shard_state {entityIdFilter}",
                $"SELECT * FROM empire_player_log_state {entityIdFilter}",
                "SELECT * FROM user_moderation_state"
            })
            .ToArray();

        return globalConnection.SubscriptionBuilder()
            .OnError((_, exception) => Logger.Error(entityId, $"Subscription error during {nameof(InitGlobalSubscriptionsAsync)}: {exception}"))
            .Subscribe(subscriptionQueries);
    }

    private SubscriptionHandle InitChunkSubscriptions(ulong chunkIndex) => regionConnection.SubscriptionBuilder()
            .OnError((_, exception) => Logger.Error(entityId, $"Subscription error during {nameof(InitChunkSubscriptions)}: {exception}"))
            .Subscribe(GetLocalSubscriptions(TerrainChunkState.ChunkCoordinatesFromChunkIndex(chunkIndex)));

    private async Task<SubscriptionHandle> InitChunkSubscriptionsAsync(ulong chunkIndex) => await SubscribeAsync(nameof(InitChunkSubscriptionsAsync), GetLocalSubscriptions(TerrainChunkState.ChunkCoordinatesFromChunkIndex(chunkIndex)));

    private async Task<SubscriptionHandle> SubscribeAsync(string methodName, params string[] queries)
    {
        var taskCompletionSource = new TaskCompletionSource<bool>();

        var subscriptionHandle = regionConnection.SubscriptionBuilder()
            .OnApplied(_ => taskCompletionSource.SetResult(true))
            .OnError((_, exception) =>
            {
                Logger.Error(entityId, $"Subscription error during {methodName}: {exception}");
                taskCompletionSource.SetResult(false);
            })
            .Subscribe(queries);

        var success = await taskCompletionSource.Task;
        return success ? subscriptionHandle : null;
    }

    private void MobileEntityState_OnUpdate(EventContext eventContext, MobileEntityState oldValue, MobileEntityState newValue)
    {
        if (newValue.EntityId != entityId || oldValue.ChunkIndex == newValue.ChunkIndex)
        {
            return;
        }

        try
        {
            var newSubscription = InitChunkSubscriptions(newValue.ChunkIndex);
            if (_chunkSubscriptions.IsActive)
            {
                _chunkSubscriptions.Unsubscribe();
            }

            _chunkSubscriptions = newSubscription;
        }
        catch (Exception exception)
        {
            Logger.Error(newValue.EntityId, exception.ToString());
        }
    }

    public async Task<bool> InitAsync()
    {
        PathfindingDesc.RegisterHandlers(regionConnection);

        _staticSubscriptions = await InitStaticSubscriptionsAsync();
        if (_staticSubscriptions == null)
        {
            return false;
        }

        _playerSubscriptions = await InitPlayerSubscriptionsAsync();
        if (_playerSubscriptions == null)
        {
            return false;
        }

        _globalSubscriptions = InitGlobalSubscriptionsAsync();

        TerrainChunkState.RegisterHandlers(regionConnection);
        FootprintTileState.RegisterHandlers(regionConnection);
        PavedTileState.RegisterHandlers(regionConnection);

        _chunkSubscriptions = await InitChunkSubscriptionsAsync(regionConnection.Db.MobileEntityState.EntityId.Find(entityId).ChunkIndex);
        if (_chunkSubscriptions == null)
        {
            return false;
        }

        Dimensions.SetCurrentDimension(regionConnection.Db.DimensionDescriptionState.DimensionId.Find(Dimensions.OVERWORLD));
        regionConnection.Db.MobileEntityState.OnUpdate += MobileEntityState_OnUpdate;

        return true;
    }

    public void Dispose()
    {
        regionConnection.Db.MobileEntityState.OnUpdate -= MobileEntityState_OnUpdate;
    }
}