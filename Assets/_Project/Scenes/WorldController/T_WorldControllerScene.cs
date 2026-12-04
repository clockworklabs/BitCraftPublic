using System.Collections.Generic;

namespace BitCraft
{
    /// <summary>
    /// Identifies a World Controller scene. Each scene has its own subscription set; add values when adding scenes.
    /// None = no scene (disconnected / main menu).
    /// </summary>
    public enum T_WorldControllerSceneId
    {
        None,
        WorldController,
        WorldMapExporter,
    }

    /// <summary>
    /// Defines a World Controller scene: subscription sets and display name. Enter scene = apply subs; exit = remove.
    /// Listeners use OnSceneChanged and <see cref="Id"/> to show the right scene root.
    /// </summary>
    public class T_WorldControllerScene
    {
        public T_WorldControllerSceneId Id { get; }
        public string DisplayName { get; }
        public IReadOnlyList<string> GlobalSubscriptionSet { get; }
        public IReadOnlyList<string> RegionSubscriptionSet { get; }

        public bool HasRegionSubscriptions => RegionSubscriptionSet != null && RegionSubscriptionSet.Count > 0;

        public T_WorldControllerScene(T_WorldControllerSceneId id, string displayName, IReadOnlyList<string> globalSet, IReadOnlyList<string> regionSet)
        {
            Id = id;
            DisplayName = displayName;
            GlobalSubscriptionSet = globalSet ?? System.Array.Empty<string>();
            RegionSubscriptionSet = regionSet ?? System.Array.Empty<string>();
        }

        private static readonly string[] FullGlobalSet = new[]
        {
            "SELECT * FROM region_connection_info",
            "SELECT * FROM world_region_state",
            "SELECT * FROM empire_state",
            "SELECT * FROM empire_emblem_state",
            "SELECT * FROM empire_node_state",
            "SELECT * FROM empire_chunk_state",
            "SELECT * FROM empire_color_desc",
        };

        private static readonly string[] ExporterGlobalSet = new[]
        {
            "SELECT * FROM world_region_state",
            "SELECT * FROM empire_chunk_state",
            "SELECT * FROM empire_node_state",
            "SELECT * FROM empire_emblem_state",
            "SELECT * FROM empire_color_desc",
        };

        private static readonly string[] FullRegionSet = new[]
        {
            "SELECT * FROM dimension_description_state",
            "SELECT * FROM world_region_name_state",
            "SELECT * FROM world_region_state",
            "SELECT * FROM globals",
            "SELECT * FROM dimension_network_state",
            "SELECT * FROM terrain_chunk_state",
            "SELECT * FROM claim_local_state",
            "SELECT * FROM empire_icon_desc",
            "SELECT * FROM world_entity_placement_results",
        };

        /// <summary>World Controller (map, coverage, placement). Full global + region subscriptions.</summary>
        public static readonly T_WorldControllerScene WorldController = new T_WorldControllerScene(
            T_WorldControllerSceneId.WorldController,
            "World Controller",
            FullGlobalSet,
            FullRegionSet);

        /// <summary>World Map Exporter. Global-only, minimal global subscription set; no region connections.</summary>
        public static readonly T_WorldControllerScene WorldMapExporter = new T_WorldControllerScene(
            T_WorldControllerSceneId.WorldMapExporter,
            "World Map Exporter",
            ExporterGlobalSet,
            System.Array.Empty<string>());

        /// <summary>All available scenes for the main menu. Single source of truth.</summary>
        public static readonly IReadOnlyList<T_WorldControllerScene> Registry = new[]
        {
            WorldController,
            WorldMapExporter,
        };
    }
}
