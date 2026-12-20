using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class PlaceablePlacement : StaticDataScriptableObject<PlaceablePlacementDesc>
    {
        [StaticDataFilterable, Required]
        public Placeable placedPlaceable;

        [InlineProperty]
        public Stack inputItem;

        public float requiredTime;

        [StaticDataFilterable]
        public List<SkillAndLevel> levelRequirements;

        [StaticDataFilterable]
        public List<ToolAndTier> toolRequirements;

        public List<SecondaryKnowledge> requiredKnowledges;

        public List<SecondaryKnowledge> blockingKnowledges;

        public List<Biome> requiredBiomes;

        [InfoBox("Any value at 0 or below gets sent as -1 to the server, matching current placement/construction behavior.")]
        public int requiredPavingTier;

        [StaticDataFilterable]
        [InfoBox("Leave empty for no pavement type restriction. Pavement must also meet Required Paving Tier. A matching Acceptable River Platform satisfies both pavement requirements instead.")]
        public List<Paving> acceptablePavements;

        [StaticDataFilterable]
        [InfoBox("Leave empty for no river platform requirement. Otherwise, requires one of these completed platforms beneath the placement. If pavement requirements are also set, either matching pavement or a matching platform is sufficient.")]
        public List<FloatingPlatform> acceptableRiverPlatforms;

        public int requiredInteriorTier;

        public int requiredClaimTier;

        public int minDistanceToPlayerClaims;

        public int minDistanceToGroup;

        public int minDistanceToOtherPlaceables;

        public int minDistanceToExistingFootprints;

        public int maxDistanceToBuildings;

        [StaticDataFilterable]
        public List<Building> buildings;

        [StaticDataFilterable]
        public RecipePerformancePicker recipePerformance;

        public List<PlaceableSelfBuffChance> selfBuffs;

        [StaticDataFilterable]
        [LabelText("Mass Place")]
        [InfoBox("Enables Mass Place: place the center tile and its six neighbors using one placement timer. Normal recipe requirements still apply.")]
        public bool massPlaceable;

        [ShowIf(nameof(massPlaceable))]
        public List<SkillAndLevel> massPlaceLevelRequirements;

        [ShowIf(nameof(massPlaceable))]
        public List<SecondaryKnowledge> massPlaceRequiredKnowledges;

        public override string DisplayName => placedPlaceable != null ? placedPlaceable.DisplayName : "=== Null Placeable ===";

        protected override PlaceablePlacementDesc ToSats()
        {
            return new PlaceablePlacementDesc
            {
                Id = id,
                PlacedPlaceableId = placedPlaceable.id,
                InputItem = inputItem.ToSats(),
                RequiredTime = requiredTime,
                LevelRequirements = levelRequirements?.Select(x => x.ToSats()).ToList() ?? new List<LevelRequirement>(),
                ToolRequirements = toolRequirements?.Select(x => x.ToSats()).ToList() ?? new List<ToolRequirement>(),
                RequiredKnowledges = requiredKnowledges?.Select(x => x.id).ToList() ?? new List<int>(),
                BlockingKnowledges = blockingKnowledges?.Select(x => x.id).ToList() ?? new List<int>(),
                RequiredBiomes = requiredBiomes?.Select(x => x.biomeType).ToList() ?? new List<BitCraft.Spacetime.Biome>(),
                PlaceOnLand = false,
                LandElevationMin = 0,
                LandElevationMax = 0,
                PlaceOnWater = false,
                WaterDepthMin = 0,
                WaterDepthMax = 0,
                RequiredPavingTier = requiredPavingTier > 0 ? requiredPavingTier : -1,
                RequiredInteriorTier = requiredInteriorTier,
                RequiredClaimTier = requiredClaimTier,
                MinDistanceToPlayerClaims = minDistanceToPlayerClaims,
                MinDistanceToGroup = minDistanceToGroup,
                MinDistanceToOtherPlaceables = minDistanceToOtherPlaceables,
                MinDistanceToExistingFootprints = minDistanceToExistingFootprints,
                MaxDistanceToBuildings = maxDistanceToBuildings,
                Buildings = buildings?.Select(x => x.id).ToList() ?? new List<int>(),
                RecipePerformanceId = recipePerformance.GetId(),
                SelfBuffs = selfBuffs?.Select(x => x.ToSats()).ToList() ?? new List<BitCraft.Spacetime.PlaceableSelfBuffChance>(),
                AcceptablePavements = acceptablePavements?.Select(x => x.id).ToList() ?? new List<int>(),
                AcceptableRiverPlatforms = acceptableRiverPlatforms?.Select(x => x.building.id).ToList() ?? new List<int>(),
                MassPlaceable = massPlaceable,
                MassPlaceLevelRequirements = massPlaceLevelRequirements?.Select(x => x.ToSats()).ToList() ?? new List<LevelRequirement>(),
                MassPlaceRequiredKnowledges = massPlaceRequiredKnowledges?.Select(x => x.id).ToList() ?? new List<int>()
            };
        }

        public override Action<List<PlaceablePlacementDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportPlaceablePlacementDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_placeable_placement_desc";
        }

        public override object GetPrimaryKey(PlaceablePlacementDesc sat)
        {
            return sat.Id;
        }
    }
}