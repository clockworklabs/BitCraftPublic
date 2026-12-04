using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.Playground
{
    public static class PlaygroundSession
    {
        public static bool IsConnected { get; private set; }

        public static void Connect()
        {
#if UNITY_EDITOR
            if (IsConnected)
            {
                return;
            }

            Config.Load();

            var host = UnityEditor.EditorPrefs.GetString("SpacetimeHost");
            var module = $"{UnityEditor.EditorPrefs.GetString("SpacetimeModulePrefix")}-1";

            SpacetimeService.OnConnect += OnConnectionSuccess;
            SpacetimeService.OnConnectError += OnConnectionError;
            SpacetimeService.Connect(host, module);
#endif
        }

        private static void OnIdentityReceived(string arg1, Identity arg2, ConnectionId arg3)
        {
            Debug.LogError("Identity Received");
        }

        public static void Disconnect()
        {
            SpacetimeService.conn.Disconnect();
        }

        private static void OnConnectionSuccess(DbConnection conn, Identity identity, string authToken)
        {
            IsConnected = true;
            Debug.Log("> Connect success");

            SpacetimeService.OnConnect -= OnConnectionSuccess;
            SpacetimeService.OnConnectError -= OnConnectionError;

            Subscribe();

            ExtractionRecipeDesc.Init();
            ConstructionRecipeDesc.Init();
            CollectibleDesc.Init();
            VaultCollectible.Init();
            DeconstructionRecipeDesc.Init();
            ResourceDesc.Init();
            ResourcePlacementRecipeDesc.Init();
            TerraformRecipeDesc.Init();

#if UNITY_EDITOR
            var host = UnityEditor.EditorPrefs.GetString("SpacetimeHost");
            var module = $"{UnityEditor.EditorPrefs.GetString("SpacetimeModulePrefix")}-1";
            SharedGameObject.Instance.StartCoroutine(ServerTime.SyncTime(host, module));
#endif
        }

        private static void OnConnectionError(Exception e)
        {
            IsConnected = false;

            Debug.LogError(e.Message);

            SpacetimeService.OnConnect -= OnConnectionSuccess;
            SpacetimeService.OnConnectError -= OnConnectionError;
        }

        private static void Subscribe()
        {
            var subscriptions = CreateStaticDataSubscriptions();
            SpacetimeService.conn.SubscriptionBuilder().Subscribe(subscriptions.ToArray());
        }

        private static List<string> CreateStaticDataSubscriptions() => new()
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
            "SELECT * FROM resource_desc",
            "SELECT * FROM resource_placement_recipe_desc",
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
        };
    }
}