using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    /// <summary>
    /// Parameters for a building that floats on water and provides a walkable surface (river platforms, bridges, ...).
    /// A building is a floating platform if and only if it is referenced by one of these.
    /// </summary>
    public class FloatingPlatform : StaticDataScriptableObject<FloatingPlatformDesc>
    {
        [StaticDataFilterable, Required]
        public Building building;

        [StaticDataFilterable]
        public int tier = 1;

        [InfoBox("Inclusive range of water depth (water level - terrain elevation) the platform can be placed over.")]
        public short minWaterDepth = 1;

        public short maxWaterDepth = 20;

        [InfoBox("The dominant biome of the terrain cell must be one of these. Leave empty to allow every biome.")]
        public List<Biome> allowedBiomes = new();

        [InfoBox("Whether other buildings can be placed on top of this platform (e.g. ocean cities). Platforms never overlap each other.")]
        public bool supportsBuildings;

        [InfoBox("Maximum number of platforms of this type a single player can have built at once. 0 = unlimited.")]
        public int maxPerPlayer;

        [InfoBox("Terrain elevation relative to water level. -1 permits boats and walking; +1 raises the terrain above water. The visual deck stays at water level.")]
        public short targetElevation;

        public override string DisplayName => building != null ? building.DisplayName : "=== Null Building ===";

        protected override FloatingPlatformDesc ToSats()
        {
            return new FloatingPlatformDesc
            {
                BuildingId = building != null ? building.id : 0,
                Tier = tier,
                MinWaterDepth = minWaterDepth,
                MaxWaterDepth = maxWaterDepth,
                AllowedBiomes = allowedBiomes?.Where(b => b != null).Select(b => b.biomeType).ToList() ?? new List<Spacetime.Biome>(),
                SupportsBuildings = supportsBuildings,
                MaxPerPlayer = maxPerPlayer,
                TargetElevation = targetElevation,
            };
        }

        public override Action<List<FloatingPlatformDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportFloatingPlatformDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_floating_platform_desc";
        }

        public override object GetPrimaryKey(FloatingPlatformDesc sat)
        {
            return sat.BuildingId;
        }
    }
}
