using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Settings for coverage-based point distribution and empire generation.
    /// </summary>
    [Serializable]
    public class CoverageSettings
    {
        // ============================================================
        // CORE SETTINGS
        // ============================================================

        [FoldoutGroup("Core Settings", expanded: true)]
        [Tooltip("Only place points on land (skip water/ocean). When enabled, uses terrain data to detect land vs water.")]
        public bool LandAwareMode = true;

        [FoldoutGroup("Core Settings")]
        [Tooltip("Territories cannot span across water. Each landmass gets its own set of territories.")]
        public bool RequireLandConnectivity = true;

        [FoldoutGroup("Core Settings")]
        [Tooltip("Minimum percentage of a chunk that must be above water to count as land.\n• 0.0 = any land counts\n• 0.1 = at least 10% land (default)\n• 0.5 = majority land required")]
        [Range(0f, 1f)]
        public float MinLandRatio = 0.1f;

        [FoldoutGroup("Core Settings")]
        [Tooltip("Min ratio of dry land for chunks where remaining water is inland (lakes/rivers/swamps).\nSet lower than MinLandRatio to allow swamp-heavy chunks as traversable land.\n0 = any chunk with only inland water qualifies.")]
        [Range(0f, 1f)]
        public float MinInlandWaterLandRatio = 0.0f;

        // ============================================================
        // MOTHER EMPIRES
        // ============================================================

        [FoldoutGroup("Mother Empires")]
        [Tooltip("Number of starting mother empires")]
        [Range(1, 20)]
        public int MotherEmpireCount = 5;

        [FoldoutGroup("Mother Empires")]
        [Tooltip("How to place mother empires:\n• false = Central placement using landmass centroids\n• true = Random distribution on land")]
        public bool RandomMotherPlacement = false;

        // ============================================================
        // TERRITORY SIZE
        // ============================================================

        [FoldoutGroup("Territory Size")]
        [Tooltip("Minimum chunks each empire can claim during flood fill")]
        [Range(5, 200)]
        public int TerritoryBudgetMin = 15;

        [FoldoutGroup("Territory Size")]
        [Tooltip("Maximum chunks each empire can claim during flood fill")]
        [Range(10, 500)]
        public int TerritoryBudgetMax = 50;

        // ============================================================
        // CHILD SPAWN
        // ============================================================

        [FoldoutGroup("Child Spawn")]
        [Tooltip("Minimum cost-distance from parent territory edge to spawn child")]
        [Range(1f, 100f)]
        public float SpawnDistanceMin = 5f;

        [FoldoutGroup("Child Spawn")]
        [Tooltip("Maximum cost-distance from parent territory edge to spawn child")]
        [Range(5f, 200f)]
        public float SpawnDistanceMax = 15f;

        [FoldoutGroup("Child Spawn")]
        [Tooltip("Maximum children to spawn simultaneously per watchtower")]
        [Range(1, 8)]
        public int MaxSimultaneousChildren = 4;

        [FoldoutGroup("Child Spawn")]
        [Tooltip("Minimum angle between children (degrees) to ensure spread")]
        [Range(30f, 120f)]
        public float MinChildAngleSeparation = 60f;

        [FoldoutGroup("Child Spawn")]
        [Tooltip("Minimum distance (in chunks) between empire watchtowers")]
        [Range(1, 50)]
        public int MinEmpireSpacing = 8;

        // ============================================================
        // GAP FILL
        // ============================================================

        [FoldoutGroup("Gap Fill")]
        [Tooltip("After tree expansion, spawn new empires in large uncovered land areas.\nEnsures all significant territories get radial flood fills instead of linear gap-filling.")]
        public bool EnableGapFill = true;

        [FoldoutGroup("Gap Fill")]
        [ShowIf("EnableGapFill")]
        [Tooltip("Minimum unclaimed land region size (chunks) to warrant a new empire.\nRegions smaller than this are left for ClaimUnclaimedLandChunks.")]
        [Range(5, 200)]
        public int MinGapSizeForFill = 30;

        [FoldoutGroup("Gap Fill")]
        [ShowIf("EnableGapFill")]
        [Tooltip("Maximum rounds of gap-fill (each round detects gaps, spawns empires, flood fills).\nMultiple rounds handle cascading gaps.")]
        [Range(1, 10)]
        public int MaxGapFillIterations = 3;

        [FoldoutGroup("Gap Fill")]
        [ShowIf("EnableGapFill")]
        [Tooltip("Minimum distance (chunks) between gap-fill empires and existing empires. Lower than MinEmpireSpacing to allow tighter packing in uncovered areas.")]
        public int MinGapFillSpacing = 5;

        // ============================================================
        // EXPANSION COSTS
        // ============================================================

        [FoldoutGroup("Expansion Costs")]
        [Tooltip("How strongly distance from center affects expansion priority.\nHigher = more radial/circular expansion.\nLower = terrain has more influence.")]
        [Range(1f, 20f)]
        public float RadialExpansionWeight = 10f;

        [FoldoutGroup("Expansion Costs")]
        [Tooltip("Base cost for land chunks")]
        public float LandCost = 1f;

        [FoldoutGroup("Expansion Costs")]
        [Tooltip("Multiplier for crossing ocean/deep water chunks")]
        public float OceanCrossingCost = 10f;

        [FoldoutGroup("Expansion Costs")]
        [Tooltip("Multiplier for crossing inland water chunks (swamps, lakes).\nApplies to chunks that qualified as land via MinInlandWaterLandRatio.\nLower than ocean cost to allow expansion through these areas.")]
        public float InlandWaterCrossingCost = 3f;

        [FoldoutGroup("Expansion Costs")]
        [Tooltip("Extra cost for island chunks (surrounded by water)")]
        public float IslandMaintenanceCost = 2f;

        [FoldoutGroup("Expansion Costs")]
        [Tooltip("Cost added per elevation unit when expanding UPHILL (positive = harder)")]
        public float UphillCostFactor = 0.5f;

        [FoldoutGroup("Expansion Costs")]
        [Tooltip("Cost added per elevation unit when expanding DOWNHILL (negative = easier, 0 = free)")]
        public float DownhillCostFactor = -0.1f;

        // ============================================================
        // SHAPE & COMPACTNESS
        // ============================================================

        [FoldoutGroup("Shape & Compactness")]
        [Tooltip("Extra cost per chunk of distance from empire center (encourages compact shapes, 0 = disabled)")]
        public float DistanceMaintenanceFactor = 0.5f;

        [FoldoutGroup("Shape & Compactness")]
        [Tooltip("Penalty for elongated shapes (aspect ratio > 1.5), 0 = disabled")]
        public float CompactnessFactor = 5.0f;

        [FoldoutGroup("Shape & Compactness")]
        [Tooltip("Minimum number of chunks for a territory to be valid (smaller territories are dissolved)")]
        public int MinTerritorySize = 4;

        [FoldoutGroup("Shape & Compactness")]
        [Tooltip("Minimum bounding box dimension (both width AND height must be >= this, 0 = disabled)")]
        [Range(0, 5)]
        public int MinBoundingDimension = 2;

        [FoldoutGroup("Shape & Compactness")]
        [Tooltip("Maximum aspect ratio allowed (max(w/h, h/w), elongated territories are dissolved, 0 = disabled)")]
        [Range(0f, 10f)]
        public float MaxAspectRatio = 3.0f;

        // ============================================================
        // NATURAL BORDERS
        // ============================================================

        [FoldoutGroup("Natural Borders")]
        [Tooltip("Enable snapping expansion to natural boundaries")]
        public bool PreferNaturalBorders = true;

        [FoldoutGroup("Natural Borders")]
        [ShowIf("PreferNaturalBorders")]
        [Tooltip("Cost for crossing inland water features (rivers, lakes, swamps).\nEncourages empire borders along water features.")]
        public float InlandWaterBorderCost = 3f;

        [FoldoutGroup("Natural Borders")]
        [ShowIf("PreferNaturalBorders")]
        [Tooltip("Cost multiplier for crossing mountain ridges")]
        public float MountainRidgeCost = 5f;

        [FoldoutGroup("Natural Borders")]
        [ShowIf("PreferNaturalBorders")]
        [Tooltip("Elevation difference to consider a 'ridge' (units)")]
        public float RidgeElevationThreshold = 20f;

        // ============================================================
        // BIOME COSTS
        // ============================================================

        [FoldoutGroup("Biome Costs")]
        [Tooltip("Enable biome-based expansion costs")]
        public bool UseBiomeCosts = true;

        [FoldoutGroup("Biome Costs")]
        [ShowIf("UseBiomeCosts")]
        [Tooltip("Biome cost settings (editable per biome)")]
        public BiomeCostSettings BiomeCosts = new BiomeCostSettings();

        // ============================================================
        // CHOKEPOINTS
        // ============================================================

        [FoldoutGroup("Chokepoints")]
        [Tooltip("Enable chokepoint detection and bonuses")]
        public bool DetectChokepoints = true;

        [FoldoutGroup("Chokepoints")]
        [ShowIf("DetectChokepoints")]
        [Tooltip("Defense multiplier for chokepoint chunks")]
        public float ChokepointDefenseBonus = 2f;

        [FoldoutGroup("Chokepoints")]
        [ShowIf("DetectChokepoints")]
        [Tooltip("Maximum width (chunks) to consider a chokepoint")]
        [Range(1, 10)]
        public int ChokepointMaxWidth = 3;

        // ============================================================
        // INFLUENCE DECAY
        // ============================================================

        [FoldoutGroup("Influence Decay")]
        [Tooltip("Enable influence decay from capital")]
        public bool UseInfluenceDecay = true;

        [FoldoutGroup("Influence Decay")]
        [ShowIf("UseInfluenceDecay")]
        [Tooltip("Decay rate per chunk distance from capital")]
        [Range(0f, 0.1f)]
        public float InfluenceDecayRate = 0.02f;

        [FoldoutGroup("Influence Decay")]
        [ShowIf("UseInfluenceDecay")]
        [Tooltip("Minimum influence at edges (0-1)")]
        [Range(0.1f, 1f)]
        public float MinInfluence = 0.3f;

        // ============================================================
        // EMPIRE WARS
        // ============================================================

        [FoldoutGroup("Empire Wars")]
        [Tooltip("Assign unclaimed land chunks to nearest watchtower")]
        public bool ClaimUnclaimedChunks = true;

        [FoldoutGroup("Empire Wars")]
        [ShowIf("ClaimUnclaimedChunks")]
        [Tooltip("Weight for adjacent chunk count when claiming.\nHigher = prefer empires with more surrounding chunks.")]
        [Range(0f, 20f)]
        public float ClaimAdjacencyWeight = 10f;

        [FoldoutGroup("Empire Wars")]
        [ShowIf("ClaimUnclaimedChunks")]
        [Tooltip("Penalty per chunk distance from capital.\nHigher = more compact territories, chunks go to closer capitals.")]
        [Range(0f, 5f)]
        public float ClaimDistancePenalty = 1f;

        [FoldoutGroup("Empire Wars")]
        [ShowIf("ClaimUnclaimedChunks")]
        [Tooltip("Penalty for empire size relative to average.\nHigher = more balanced territories, large empires penalized.")]
        [Range(0f, 20f)]
        public float ClaimSizeBalancePenalty = 5f;

        [FoldoutGroup("Empire Wars")]
        [Tooltip("Enable empire wars post-processing (reassign weak territories)")]
        public bool EnableEmpireWars = true;

        [FoldoutGroup("Empire Wars")]
        [Tooltip("Enable thin territory wars (conquers thin snaking paths between empires)")]
        public bool EnableThinTerritoryWars = true;

        [FoldoutGroup("Empire Wars")]
        [ShowIf("EnableEmpireWars")]
        [Tooltip("Territories below this fraction of average strength are considered weak")]
        [Range(0.1f, 0.5f)]
        public float WeakTerritoryThreshold = 0.2f;

        [FoldoutGroup("Empire Wars")]
        [ShowIf("EnableEmpireWars")]
        [Tooltip("Minimum effective strength to avoid absorption")]
        public float MinEffectiveStrength = 10f;

        [FoldoutGroup("Empire Wars")]
        [ShowIf("EnableEmpireWars")]
        [Tooltip("Defensive bonus per elevation unit above attacker")]
        public float ElevationDefenseBonus = 0.1f;

        [FoldoutGroup("Empire Wars")]
        [ShowIf("EnableEmpireWars")]
        [Tooltip("Multiplier for attacking across inland water (rivers, lakes, swamps)")]
        public float InlandWaterCrossingPenalty = 2f;

        [FoldoutGroup("Empire Wars")]
        [ShowIf("EnableEmpireWars")]
        [Tooltip("Multiplier for attacking across ocean")]
        public float OceanCrossingPenalty = 5f;

        [FoldoutGroup("Empire Wars")]
        [ShowIf("EnableEmpireWars")]
        [Tooltip("Defensive bonus for island empires")]
        public float IslandDefenseBonus = 3f;

        // ============================================================
        // CAPITAL PLACEMENT
        // ============================================================

        [FoldoutGroup("Capital Placement")]
        [Tooltip("Minimum spacing between points as fraction of coverage diameter.\n• 0.5 = points can be half-diameter apart\n• 0.7 = default, good balance\n• 1.0 = points must be full diameter apart")]
        [Range(0.3f, 1.5f)]
        public float MinPointSpacing = 0.7f;

        [FoldoutGroup("Capital Placement")]
        [Tooltip("Place points exactly at chunk centers. When disabled, points are randomly offset within their chunk.")]
        public bool SnapToChunkCenter = true;

        [FoldoutGroup("Capital Placement")]
        [HideIf("SnapToChunkCenter")]
        [Tooltip("How far points can be randomly offset from chunk center.\n• 0 = always centered\n• 0.4 = slight variation\n• 1.0 = can be anywhere in chunk")]
        [Range(0f, 1f)]
        public float RandomOffsetRange = 0.4f;

        [FoldoutGroup("Capital Placement")]
        [Tooltip("Minimum distance from existing buildings for CAPITAL placement (in large hex tiles).\nOnly affects where the capital watchtower is placed - empires can still claim chunks with buildings.\nRequires on-demand subscription to building_state + location_state (heavy tables).")]
        [Range(0, 100)]
        public int MinDistanceFromBuildings = 0;

        [FoldoutGroup("Capital Placement")]
        [Tooltip("Minimum distance from existing player claims for CAPITAL placement (in large hex tiles).\nOnly affects where the capital watchtower is placed - empires can still claim chunks near claims.")]
        [Range(0, 100)]
        public int MinDistanceFromClaims = 0;

        [FoldoutGroup("Capital Placement")]
        [Tooltip("Minimum distance from ocean/coastline tiles for CAPITAL placement (in large hex tiles).\nOnly affects where the capital watchtower is placed - empires can still claim coastal chunks.\nUses per-tile SurfaceType data to distinguish ocean from inland water.")]
        [Range(0, 10)]
        public int MinLargeHexDistanceFromOcean = 3;

        [FoldoutGroup("Capital Placement")]
        [Tooltip("Minimum distance from inland water (lakes/rivers/swamps) for CAPITAL placement (in large hex tiles).\nSet to 0 to allow placement near inland water bodies.\nUses per-tile SurfaceType data for precision.")]
        [Range(0, 10)]
        public int MinLargeHexDistanceFromInlandWater = 0;

        [FoldoutGroup("Capital Placement")]
        [Tooltip("Minimum distance from empire borders for capital placement (in chunks).\nCapital will be placed in interior chunks when possible.\nIsland empires automatically use 0 (no interior requirement).")]
        [Range(0, 5)]
        public int MinDistanceFromBorder = 1;

        [FoldoutGroup("Capital Placement")]
        [Tooltip("Biomes excluded from watchtower PLACEMENT only.\nEmpires can still claim and fill chunks of these biomes, but watchtowers will not be placed in them.")]
        public List<Biome> ExcludedBiomesForPlacement = new();

        [FoldoutGroup("Capital Placement")]
        [Tooltip("When enabled, unclaimed land chunks are assigned to the nearest empire after watchtower placement.\nUseful as a fallback when dissolved empires leave gaps.")]
        public bool FillUnclaimedAfterPlacement = false;

        // ============================================================
        // VISUALIZATION
        // ============================================================

        [FoldoutGroup("Visualization")]
        [Tooltip("Show territory fill colors")]
        public bool ShowTerritoryFill = true;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show spawn paths between parent and child empires")]
        public bool ShowSpawnPaths = true;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show direct parent-child connection lines (straight lines)")]
        public bool ShowDirectParentChildLines = true;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show chunk-sequence paths (terrain-following grid paths)")]
        public bool ShowChunkSequencePaths = true;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show empire node markers (spheres at watchtower positions)")]
        public bool ShowEmpireNodes = true;

        [FoldoutGroup("Visualization")]
        [Tooltip("Color nodes and lines by generation depth (mothers=red, children=orange, etc.)")]
        public bool ColorByGeneration = true;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show expansion cost heatmap")]
        public bool ShowCostHeatmap = false;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show defense strength heatmap")]
        public bool ShowStrengthHeatmap = false;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show influence decay from capitals")]
        public bool ShowInfluenceDecay = false;

        [FoldoutGroup("Visualization")]
        [Tooltip("Highlight chokepoint chunks")]
        public bool ShowChokepoints = false;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show owned chunk boundaries for each empire (debug)")]
        public bool ShowOwnedChunks = true;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show biome color overlay")]
        public bool ShowBiomeOverlay = false;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show natural borders (inland water, ridges)")]
        public bool ShowNaturalBorders = false;

        [FoldoutGroup("Visualization")]
        [Tooltip("Show elevation contours")]
        public bool ShowElevationContours = false;

        // ============================================================
        // DEBUG & RANDOMIZATION
        // ============================================================

        [FoldoutGroup("Debug")]
        [Tooltip("Enable step-by-step expansion mode")]
        public bool StepByStepMode = false;

        [FoldoutGroup("Debug")]
        [Tooltip("Use specific seed for reproducible results")]
        public bool UseFixedSeed = false;

        [FoldoutGroup("Debug")]
        [ShowIf("UseFixedSeed")]
        [Tooltip("Random seed value (used when UseFixedSeed is enabled)")]
        public int RandomSeed = 12345;

        [FoldoutGroup("Debug")]
        [Tooltip("Log seed value when generating")]
        public bool LogSeedOnGeneration = true;

        [FoldoutGroup("Debug")]
        [Tooltip("Enable curve-based parameters instead of flat min/max")]
        public bool UseParameterCurves = false;

        [FoldoutGroup("Debug")]
        [ShowIf("UseParameterCurves")]
        [Tooltip("Budget curve based on distance from world center (x=0 center, x=1 edge)")]
        public AnimationCurve BudgetByDistanceCurve = AnimationCurve.Linear(0f, 35f, 1f, 15f);

        [FoldoutGroup("Debug")]
        [ShowIf("UseParameterCurves")]
        [Tooltip("Spawn distance curve based on empire density (x=0 few, x=1 many)")]
        public AnimationCurve SpawnDistanceByDensityCurve = AnimationCurve.Linear(0f, 20f, 1f, 8f);

        [FoldoutGroup("Debug")]
        [ShowIf("UseParameterCurves")]
        [Tooltip("Defense bonus curve based on elevation (x=elevation, y=bonus)")]
        public AnimationCurve ElevationDefenseCurve = AnimationCurve.EaseInOut(0f, 1f, 100f, 3f);

        /// <summary>
        /// Create a copy of these settings.
        /// </summary>
        public CoverageSettings Clone()
        {
            return new CoverageSettings
            {
                // Core settings
                LandAwareMode = LandAwareMode,
                RequireLandConnectivity = RequireLandConnectivity,
                MinLandRatio = MinLandRatio,
                MinInlandWaterLandRatio = MinInlandWaterLandRatio,

                // Mother empires
                MotherEmpireCount = MotherEmpireCount,
                RandomMotherPlacement = RandomMotherPlacement,

                // Territory size
                TerritoryBudgetMin = TerritoryBudgetMin,
                TerritoryBudgetMax = TerritoryBudgetMax,

                // Child spawn
                SpawnDistanceMin = SpawnDistanceMin,
                SpawnDistanceMax = SpawnDistanceMax,
                MaxSimultaneousChildren = MaxSimultaneousChildren,
                MinChildAngleSeparation = MinChildAngleSeparation,
                MinEmpireSpacing = MinEmpireSpacing,

                // Gap fill
                EnableGapFill = EnableGapFill,
                MinGapSizeForFill = MinGapSizeForFill,
                MaxGapFillIterations = MaxGapFillIterations,
                MinGapFillSpacing = MinGapFillSpacing,

                // Expansion costs
                RadialExpansionWeight = RadialExpansionWeight,
                LandCost = LandCost,
                OceanCrossingCost = OceanCrossingCost,
                InlandWaterCrossingCost = InlandWaterCrossingCost,
                IslandMaintenanceCost = IslandMaintenanceCost,
                UphillCostFactor = UphillCostFactor,
                DownhillCostFactor = DownhillCostFactor,

                // Shape & compactness
                DistanceMaintenanceFactor = DistanceMaintenanceFactor,
                CompactnessFactor = CompactnessFactor,
                MinTerritorySize = MinTerritorySize,
                MinBoundingDimension = MinBoundingDimension,
                MaxAspectRatio = MaxAspectRatio,

                // Natural borders
                PreferNaturalBorders = PreferNaturalBorders,
                InlandWaterBorderCost = InlandWaterBorderCost,
                MountainRidgeCost = MountainRidgeCost,
                RidgeElevationThreshold = RidgeElevationThreshold,

                // Biome costs
                UseBiomeCosts = UseBiomeCosts,
                BiomeCosts = BiomeCosts, // Note: shallow copy, but BiomeCostSettings is simple

                // Chokepoints
                DetectChokepoints = DetectChokepoints,
                ChokepointDefenseBonus = ChokepointDefenseBonus,
                ChokepointMaxWidth = ChokepointMaxWidth,

                // Influence decay
                UseInfluenceDecay = UseInfluenceDecay,
                InfluenceDecayRate = InfluenceDecayRate,
                MinInfluence = MinInfluence,

                // Empire wars
                ClaimUnclaimedChunks = ClaimUnclaimedChunks,
                ClaimAdjacencyWeight = ClaimAdjacencyWeight,
                ClaimDistancePenalty = ClaimDistancePenalty,
                ClaimSizeBalancePenalty = ClaimSizeBalancePenalty,
                EnableEmpireWars = EnableEmpireWars,
                EnableThinTerritoryWars = EnableThinTerritoryWars,
                WeakTerritoryThreshold = WeakTerritoryThreshold,
                MinEffectiveStrength = MinEffectiveStrength,
                ElevationDefenseBonus = ElevationDefenseBonus,
                InlandWaterCrossingPenalty = InlandWaterCrossingPenalty,
                OceanCrossingPenalty = OceanCrossingPenalty,
                IslandDefenseBonus = IslandDefenseBonus,

                // Capital placement
                MinPointSpacing = MinPointSpacing,
                SnapToChunkCenter = SnapToChunkCenter,
                RandomOffsetRange = RandomOffsetRange,
                MinDistanceFromBuildings = MinDistanceFromBuildings,
                MinDistanceFromClaims = MinDistanceFromClaims,
                MinLargeHexDistanceFromOcean = MinLargeHexDistanceFromOcean,
                MinLargeHexDistanceFromInlandWater = MinLargeHexDistanceFromInlandWater,
                MinDistanceFromBorder = MinDistanceFromBorder,

                // Visualization
                ShowTerritoryFill = ShowTerritoryFill,
                ShowSpawnPaths = ShowSpawnPaths,
                ShowDirectParentChildLines = ShowDirectParentChildLines,
                ShowChunkSequencePaths = ShowChunkSequencePaths,
                ShowEmpireNodes = ShowEmpireNodes,
                ColorByGeneration = ColorByGeneration,
                ShowCostHeatmap = ShowCostHeatmap,
                ShowStrengthHeatmap = ShowStrengthHeatmap,
                ShowInfluenceDecay = ShowInfluenceDecay,
                ShowChokepoints = ShowChokepoints,
                ShowOwnedChunks = ShowOwnedChunks,
                ShowBiomeOverlay = ShowBiomeOverlay,
                ShowNaturalBorders = ShowNaturalBorders,
                ShowElevationContours = ShowElevationContours,

                // Debug & randomization
                StepByStepMode = StepByStepMode,
                UseFixedSeed = UseFixedSeed,
                RandomSeed = RandomSeed,
                LogSeedOnGeneration = LogSeedOnGeneration,
                UseParameterCurves = UseParameterCurves,
            };
        }

        /// <summary>
        /// Check if settings are equal (for change detection).
        /// Note: Only checks key settings that affect output, not visualization toggles.
        /// </summary>
        public bool Equals(CoverageSettings other)
        {
            if (other == null) return false;
            return LandAwareMode == other.LandAwareMode
                && RequireLandConnectivity == other.RequireLandConnectivity
                && Mathf.Approximately(MinLandRatio, other.MinLandRatio)
                && Mathf.Approximately(MinInlandWaterLandRatio, other.MinInlandWaterLandRatio)
                && Mathf.Approximately(MinPointSpacing, other.MinPointSpacing)
                && MinDistanceFromBuildings == other.MinDistanceFromBuildings
                && MinDistanceFromClaims == other.MinDistanceFromClaims
                && MinLargeHexDistanceFromOcean == other.MinLargeHexDistanceFromOcean
                && MinLargeHexDistanceFromInlandWater == other.MinLargeHexDistanceFromInlandWater
                && SnapToChunkCenter == other.SnapToChunkCenter
                // Empire Growth key settings
                && MotherEmpireCount == other.MotherEmpireCount
                && RandomMotherPlacement == other.RandomMotherPlacement
                && TerritoryBudgetMin == other.TerritoryBudgetMin
                && TerritoryBudgetMax == other.TerritoryBudgetMax
                && Mathf.Approximately(SpawnDistanceMin, other.SpawnDistanceMin)
                && Mathf.Approximately(SpawnDistanceMax, other.SpawnDistanceMax)
                && MinEmpireSpacing == other.MinEmpireSpacing
                && MaxSimultaneousChildren == other.MaxSimultaneousChildren
                && EnableGapFill == other.EnableGapFill
                && MinGapSizeForFill == other.MinGapSizeForFill
                && MaxGapFillIterations == other.MaxGapFillIterations
                && MinGapFillSpacing == other.MinGapFillSpacing
                && UseBiomeCosts == other.UseBiomeCosts
                && PreferNaturalBorders == other.PreferNaturalBorders
                && DetectChokepoints == other.DetectChokepoints
                && UseInfluenceDecay == other.UseInfluenceDecay
                && EnableEmpireWars == other.EnableEmpireWars
                && EnableThinTerritoryWars == other.EnableThinTerritoryWars
                && Mathf.Approximately(ClaimAdjacencyWeight, other.ClaimAdjacencyWeight)
                && Mathf.Approximately(ClaimDistancePenalty, other.ClaimDistancePenalty)
                && Mathf.Approximately(ClaimSizeBalancePenalty, other.ClaimSizeBalancePenalty)
                && UseFixedSeed == other.UseFixedSeed
                && RandomSeed == other.RandomSeed
                && UseParameterCurves == other.UseParameterCurves;
        }
    }

    /// <summary>
    /// Biome-specific cost settings for empire expansion.
    /// </summary>
    [Serializable]
    public class BiomeCostSettings
    {
        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Calm Forest")]
        public float CalmForest = 1.0f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Pine Woods")]
        public float PineWoods = 1.2f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Snowy Peaks (mountains)")]
        public float SnowyPeaks = 2.5f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Breezy Plains (easy open terrain)")]
        public float BreezyPlains = 0.8f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Autumn Forest")]
        public float AutumnForest = 1.0f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Tundra (cold, difficult)")]
        public float Tundra = 1.8f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Desert (harsh, hard to maintain)")]
        public float Desert = 2.0f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Deserted Beach")]
        public float DesertedBeach = 2.0f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Swamp (difficult terrain)")]
        public float Swamp = 1.5f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Canyon (rugged terrain)")]
        public float Canyon = 2.0f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Volcanic Crag")]
        public float VolcanicCrag = 2.0f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Safe Meadows (very easy)")]
        public float SafeMeadows = 0.7f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Jungle (dense vegetation)")]
        public float Jungle = 1.8f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Tropical Canopy")]
        public float TropicalCanopy = 1.8f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Sapwoods")]
        public float Sapwoods = 1.1f;

        [FoldoutGroup("Traversal Costs")]
        [Tooltip("Cost to expand into Uncharted Ocean")]
        public float UnchartedOcean = 1.0f;

        [FoldoutGroup("Defense Bonuses")]
        [Tooltip("Defense bonus for forest biomes (cover)")]
        public float ForestDefenseBonus = 1.3f;

        [FoldoutGroup("Defense Bonuses")]
        [Tooltip("Defense bonus for mountain biomes (high ground)")]
        public float MountainDefenseBonus = 2.0f;

        [FoldoutGroup("Defense Bonuses")]
        [Tooltip("Defense bonus for swamp biomes (difficult traverse)")]
        public float SwampDefenseBonus = 1.5f;

        [FoldoutGroup("Defense Bonuses")]
        [Tooltip("Defense bonus for desert biomes (attrition)")]
        public float DesertDefenseBonus = 1.2f;

        [FoldoutGroup("Defense Bonuses")]
        [Tooltip("Defense bonus for Deserted Beach")]
        public float DesertedBeachDefenseBonus = 1.2f;

        [FoldoutGroup("Defense Bonuses")]
        [Tooltip("Defense bonus for Tropical Canopy")]
        public float TropicalCanopyDefenseBonus = 1.3f;

        [FoldoutGroup("Defense Bonuses")]
        [Tooltip("Defense bonus for Volcanic Crag")]
        public float VolcanicCragDefenseBonus = 2.0f;

        [FoldoutGroup("Defense Bonuses")]
        [Tooltip("Defense bonus for Uncharted Ocean")]
        public float UnchartedOceanDefenseBonus = 1.0f;

        /// <summary>
        /// Get traversal cost for a biome type.
        /// </summary>
        public float GetTraversalCost(Biome biome)
        {
            return biome switch
            {
                Biome.CalmForest => CalmForest,
                Biome.PineWoods => PineWoods,
                Biome.SnowyPeaks => SnowyPeaks,
                Biome.BreezyPlains => BreezyPlains,
                Biome.AutumnForest => AutumnForest,
                Biome.Tundra => Tundra,
                Biome.Desert => Desert,
                Biome.DesertedBeach => DesertedBeach,
                Biome.Swamp => Swamp,
                Biome.Canyon => Canyon,
                Biome.VolcanicCrag => VolcanicCrag,
                Biome.SafeMeadows => SafeMeadows,
                Biome.Jungle => Jungle,
                Biome.TropicalCanopy => TropicalCanopy,
                Biome.Sapwoods => Sapwoods,
                Biome.UnchartedOcean => UnchartedOcean,
                _ => 1.0f
            };
        }

        /// <summary>
        /// Get defense bonus for a biome type.
        /// </summary>
        public float GetDefenseBonus(Biome biome)
        {
            return biome switch
            {
                Biome.CalmForest or Biome.PineWoods or Biome.AutumnForest or Biome.Jungle or Biome.Sapwoods => ForestDefenseBonus,
                Biome.TropicalCanopy => TropicalCanopyDefenseBonus,
                Biome.SnowyPeaks or Biome.Canyon => MountainDefenseBonus,
                Biome.VolcanicCrag => VolcanicCragDefenseBonus,
                Biome.Swamp => SwampDefenseBonus,
                Biome.Desert => DesertDefenseBonus,
                Biome.DesertedBeach => DesertedBeachDefenseBonus,
                Biome.UnchartedOcean => UnchartedOceanDefenseBonus,
                _ => 1.0f
            };
        }
    }
}