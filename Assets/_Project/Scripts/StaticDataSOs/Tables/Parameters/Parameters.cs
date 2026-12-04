using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    [LabelWidth(300)]
    public class Parameters : StaticDataScriptableObject<ParametersDesc>
    {
        [BoxGroup("Search"), DelayedProperty, ShowInInspector, LabelText("Search")]
        private string _search;

        [ShowIf("ShouldShow")]
        public int version;

        [ShowIf("ShouldShow")]
        public MovementSpeed[] defaultSpeed;

        [ShowIf("ShouldShow")]
        public int defaultNumInventoryPockets;

        [ShowIf("ShouldShow")]
        public float techTimePowerExponent;

        [ShowIf("ShouldShow")]
        public float techTimeLogBase;

        [ShowIf("ShouldShow")]
        public int minSecondsToPassiveRegenHealth;

        [ShowIf("ShouldShow")]
        public int minSecondsToPassiveRegenStamina;

        [ShowIf("ShouldShow")]
        public int repairBuildingDuration;

        [ShowIf("ShouldShow")]
        public float repairBuildingMaxRepairPercent;

        [ShowIf("ShouldShow")]
        public float repairBuildingShowDamagePercent;

        [ShowIf("ShouldShow")]
        public int environmentDebuffTickMillis;

        [ShowIf("ShouldShow")]
        public int discoveryRange;

        [ShowIf("ShouldShow")]
        public int maxBuildRange;

        [ShowIf("ShouldShow"), MinValue(0)]
        public int floatingPlatformRegionEdgeMarginChunks = 2;

        [ShowIf("ShouldShow")]
        public float deconstructDefaultTime;

        [ShowIf("ShouldShow")]
        public int respawnSeconds;

        [ShowIf("ShouldShow")]
        public int daytime;

        [ShowIf("ShouldShow")]
        public int nighttime;

        [ShowIf("ShouldShow")]
        public int resourcesRegenLoops;

        [ShowIf("ShouldShow")]
        public int selectedTravelerOrderCount;

        [ShowIf("ShouldShow")]
        public int resourcesRegenTickMillis;

        [ShowIf("ShouldShow")]
        public int buildingDecayTickMillis;

        [ShowIf("ShouldShow")]
        public int teleportationEnergyRegenTickMillis;

        [ShowIf("ShouldShow")]
        public int maxTradedItems;

        [ShowIf("ShouldShow")]
        public int maxTradeDistanceLargeTiles;

        [ShowIf("ShouldShow")]
        public int minDistanceBetweenClaims;

        [ShowIf("ShouldShow"), MinValue(0)]
        public int minDistanceToNeutralClaims = 8;

        [ShowIf("ShouldShow"), MinValue(0)]
        public int claimTotemSpacing = 150;

        [ShowIf("ShouldShow")]
        public int startingSupplies;

        [ShowIf("ShouldShow")]
        public float showShieldBarPercent;

        [ShowIf("ShouldShow")]
        public float swimSprintSpeedMultiplier;

        [ShowIf("ShouldShow")]
        public float lootChestDespawnTimeSeconds;

        [ShowIf("ShouldShow")]
        [UnityEngine.Serialization.FormerlySerializedAs("vehicleDisembarkMaxElevation")]
        public int deployableDisembarkMaxElevation;

        [ShowIf("ShouldShow")]
        [UnityEngine.Serialization.FormerlySerializedAs("maxDeployedVehicles")]
        public int maxDeployedDeployables;

        [ShowIf("ShouldShow")]
        public int defaultNumToolbeltPockets;

        [ShowIf("ShouldShow")]
        public int defaultNumWalletPockets;

        [ShowIf("ShouldShow")]
        public int resourceGrowthTickRateMilliseconds;

        [ShowIf("ShouldShow")]
        public int rentDepositDays;

        [ShowIf("ShouldShow")]
        public float rentCollectionTimeOfDay;

        [ShowIf("ShouldShow")]
        public float playerHousingIncomeTimeOfDay;

        [ShowIf("ShouldShow")]
        public float rentEvictionCompensation;

        [ShowIf("ShouldShow")]
        public int maxRentalDepositDays;

        [ShowIf("ShouldShow")]
        public int recommendedAchievements;

        [ShowIf("ShouldShow")]
        public int empireDecayTickMillis;

        [ShowIf("ShouldShow")]
        public int hexiteCapsuleSupplyCost;

        [ShowIf("ShouldShow")]
        public int hexiteCapsuleShardCost;

        [ShowIf("ShouldShow")]
        public int hexiteCapsuleCraftTimeSeconds;

        [ShowIf("ShouldShow")]
        public int empireSiegeTickMilliseconds;

        [ShowIf("ShouldShow")]
        [Tooltip("Multiplies the one-based charge-tick index after the siege delay. A value of 10 gives costs of 10, 20, 30, etc.")]
        public float empireSiegeRaisePct;

        [ShowIf("ShouldShow")]
        [MinValue(0)]
        [Tooltip("Number of siege ticks before the first energy charge. 48 ticks at 10 minutes is 8 hours.")]
        public int empireSiegeDelayTicks = 48;

        [ShowIf("ShouldShow")]
        public int empireDefaultNobilityThreshold;

        [ShowIf("ShouldShow")]
        public int dailyShards;

        [ShowIf("ShouldShow")]
        public int empireShardCost;

        [ShowIf("ShouldShow")]
        public int empireStartingShards;

        [ShowIf("ShouldShow")]
        public int empireNodeMaxEnergy;

        [ShowIf("ShouldShow")]
        public int empireNodeStartingEnergy;

        [ShowIf("ShouldShow")]
        public int empireMinSiegeDistance;

        [ShowIf("ShouldShow")]
        public int empireMaxSiegeDistance;

        [ShowIf("ShouldShow")]
        public int craftingLockDurationSecs;

        [ShowIf("ShouldShow")]
        public int starvingTickMillis;

        [ShowIf("ShouldShow")]
        public float starvingDamage;

        [ShowIf("ShouldShow")]
        public float claimStabilityParamM;

        [ShowIf("ShouldShow")]
        public float claimStabilityParamB;

        [ShowIf("ShouldShow")]
        public int enemyRegenTickMillis;

        [ShowIf("ShouldShow")]
        public int playerRegenTickMillis;

        [ShowIf("ShouldShow")]
        public int autoRespawnAttempts;

        [ShowIf("ShouldShow")]
        public int floatingOriginDistanceThreshold;

        [ShowIf("ShouldShow")]
        public int withdrawFromDeployablesRange;

        [ShowIf("ShouldShow")]
        public int depositToDeployablesRange;

        [ShowIf("ShouldShow")]
        public int signInAggroImmunity;

        [ShowIf("ShouldShow")]
        public int respawnAggroImmunity;

        [ShowIf("ShouldShow")]
        public int newUserAggroImmunity;

        [ShowIf("ShouldShow")]
        public float terraformExperiencePerProgress;

        [ShowIf("ShouldShow")]
        public int droppedInventoryOwnershipSeconds;

        [ShowIf("ShouldShow")]
        public int droppedInventoryDespawnSeconds;

        [ShowIf("ShouldShow")]
        public int travelerTasksPerNpc;

        [ShowIf("ShouldShow")]
        public int[] travelerTasksTimesOfDay;

        [Required, ShowIf("ShouldShow")]
        public Pathfinding playerPathfinding;

        [Required, ShowIf("ShouldShow")]
        public Buff nearbyFlameBuff;

        [Unit(Units.Second), ShowIf("ShouldShow")]
        public float teleportChannelTimeHome;

        [Unit(Units.Second), ShowIf("ShouldShow")]
        public float teleportChannelTimeWaystone;

        [ShowIf("ShouldShow")]
        public float teleportationHomeEnergyCost;

        [ShowIf("ShouldShow")]
        public float teleportationBaseEnergyCost;

        [ShowIf("ShouldShow")]
        public float teleportationCostPerLargeTile;

        [ShowIf("ShouldShow")]
        public float teleportationFullInventoryMultiplier;

        [ShowIf("ShouldShow")]
        public int regionCrossoverDistanceLargeTiles = 10;

        [ShowIf("ShouldShow")]
        public int itemRecoveryRange;

        [ShowIf("ShouldShow")]
        public int quickBoardRange;

        [ShowIf("ShouldShow")]
        [Unit(Units.Minute)]
        public int playerHousingEvictionTime;

        [ShowIf("ShouldShow")]
        public float duelRange;

        [ShowIf("ShouldShow")]
        public int duelOutOfRangeGracePeriodMillis;

        [ShowIf("ShouldShow")]
        public float rpWalkSpeed = 9;

        [ShowIf("ShouldShow")]
        public TravelerTaskWeeklyCredits[] travelerTaskWeeklyCredits;

        [ShowIf("ShouldShow")]
        public int travelerTaskRerollCreditCost;

        public int coOwnerTakeOwnershipSupplyTime;
        public int officerTakeOwnershipSupplyTime;
        public int memberTakeOwnershipSupplyTime;

        public uint empireStartingCurrency;
        public uint empireRenameCurrencyCost;
        public uint empireMoveCapitalCurrencyCost;
        public uint hexiteCapsuleCurrencyCost;

        public uint prospectingHerdImmunitySecs;

        [ShowIf("ShouldShow"), ValidateInput(nameof(IsValidUpkeepParameter), "Must be finite and nonnegative.")]
        [Tooltip("Base hourly upkeep per chunk assigned to a player watchtower (B).")]
        public double empireWatchtowerUpkeepPerChunk = 0.1;

        [ShowIf("ShouldShow"), ValidateInput(nameof(IsValidUpkeepParameter), "Must be finite and nonnegative.")]
        [Tooltip("Empire territory coefficient (C). Hourly upkeep = ceil(tower chunks * B * (1 + C * occupied empire chunks squared)). NPC towers retain fixed upkeep.")]
        public double empireWatchtowerUpkeepPerTotalChunks = 0.0000000375;

        private static bool IsValidUpkeepParameter(double value) =>
            !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;

        public override string DisplayName => "Params";
        protected override bool ShowIdInInspector => false;

        protected override ParametersDesc ToSats()
        {
            return new ParametersDesc
            {
                Version = version,
                DefaultSpeed = defaultSpeed.Select(s => s.ToSats()).ToList(),
                DefaultNumInventoryPockets = defaultNumInventoryPockets,
                TechTimePowerExponent = techTimePowerExponent,
                TechTimeLogBase = techTimeLogBase,
                MinSecondsToPassiveRegenHealth = minSecondsToPassiveRegenHealth,
                MinSecondsToPassiveRegenStamina = minSecondsToPassiveRegenStamina,
                RepairBuildingDuration = repairBuildingDuration,
                RepairBuildingMaxRepairPercent = repairBuildingMaxRepairPercent,
                RepairBuildingShowDamagePercent = repairBuildingShowDamagePercent,
                EnvironmentDebuffTickMillis = environmentDebuffTickMillis,
                DiscoveryRange = discoveryRange,
                MaxBuildRange = maxBuildRange,
                DeconstructDefaultTime = deconstructDefaultTime,
                RespawnSeconds = respawnSeconds,
                Daytime = daytime,
                Nighttime = nighttime,
                ResourcesRegenLoops = resourcesRegenLoops,
                SelectedTravelerOrderCount = selectedTravelerOrderCount,
                ResourcesRegenTickMillis = resourcesRegenTickMillis,
                BuildingDecayTickMillis = buildingDecayTickMillis,
                MaxTradedItems = maxTradedItems,
                MaxTradeDistanceLargeTiles = maxTradeDistanceLargeTiles,
                MinDistanceBetweenClaims = minDistanceBetweenClaims,
                MinDistanceToNeutralClaims = minDistanceToNeutralClaims,
                ClaimTotemSpacing = claimTotemSpacing,
                StartingSupplies = startingSupplies,
                ShowShieldBarPercent = showShieldBarPercent,
                SwimSprintSpeedMultiplier = swimSprintSpeedMultiplier,
                LootChestDespawnTimeSeconds = lootChestDespawnTimeSeconds,
                DeployableDisembarkMaxElevation = deployableDisembarkMaxElevation,
                DefaultNumToolbeltPockets = defaultNumToolbeltPockets,
                ResourceGrowthTickRateMilliseconds = resourceGrowthTickRateMilliseconds,
                RentDepositDays = rentDepositDays,
                RentCollectionTimeOfDay = rentCollectionTimeOfDay,
                PlayerHousingIncomeTimeOfDay = playerHousingIncomeTimeOfDay,
                RentEvictionCompensation = rentEvictionCompensation,
                MaxRentalDepositDays = maxRentalDepositDays,
                RecommendedAchievements = recommendedAchievements,
                EmpireDecayTickMillis = empireDecayTickMillis,
                HexiteCapsuleSupplyCost = hexiteCapsuleSupplyCost,
                HexiteCapsuleShardCost = hexiteCapsuleShardCost,
                HexiteCapsuleCraftTimeSeconds = hexiteCapsuleCraftTimeSeconds,
                EmpireSiegeTickMillis = empireSiegeTickMilliseconds,
                EmpireSiegeRaisePct = empireSiegeRaisePct,
                EmpireSiegeDelayTicks = empireSiegeDelayTicks,
                EmpireDefaultNobilityThreshold = empireDefaultNobilityThreshold,
                DailyShards = dailyShards,
                EmpireShardCost = empireShardCost,
                EmpireStartingShards = empireStartingShards,
                EmpireNodeMaxEnergy = empireNodeMaxEnergy,
                EmpireNodeStartingEnergy = empireNodeStartingEnergy,
                EmpireMinSiegeDistance = empireMinSiegeDistance,
                EmpireMaxSiegeDistance = empireMaxSiegeDistance,
                CraftingLockDurationSecs = craftingLockDurationSecs,
                StarvingTickMillis = starvingTickMillis,
                StarvingDamage = starvingDamage,
                ClaimStabilityParamM = claimStabilityParamM,
                ClaimStabilityParamB = claimStabilityParamB,
                EnemyRegenTickMillis = enemyRegenTickMillis,
                PlayerRegenTickMillis = playerRegenTickMillis,
                AutoRespawnAttempts = autoRespawnAttempts,
                FloatingOriginDistanceThreshold = floatingOriginDistanceThreshold,
                WithdrawFromDeployablesRange = withdrawFromDeployablesRange,
                DepositToDeployablesRange = depositToDeployablesRange,
                PlayerPathfindingId = playerPathfinding.Id,
                NearbyFlameBuffId = nearbyFlameBuff.id,
                SignInAggroImmunity = signInAggroImmunity,
                RespawnAggroImmunity = respawnAggroImmunity,
                NewUserAggroImmunity = newUserAggroImmunity,
                TerraformExperiencePerProgress = terraformExperiencePerProgress,
                DroppedInventoryDespawnSeconds = droppedInventoryDespawnSeconds,
                DroppedInventoryOwnershipSeconds = droppedInventoryOwnershipSeconds,
                TravelerTasksPerNpc = travelerTasksPerNpc,
                TravelerTasksTimesOfDay = travelerTasksTimesOfDay.ToList(),
                TeleportChannelTimeHome = teleportChannelTimeHome,
                TeleportChannelTimeWaystone = teleportChannelTimeWaystone,
                TeleportationEnergyRegenTickMillis = teleportationEnergyRegenTickMillis,
                TeleportationHomeEnergyCost = teleportationHomeEnergyCost,
                TeleportationBaseEnergyCost = teleportationBaseEnergyCost,
                TeleportationCostPerLargeTile = teleportationCostPerLargeTile,
                TeleportationFullInventoryMultiplier = teleportationFullInventoryMultiplier,
                RegionCrossoverDistanceLargeTiles = regionCrossoverDistanceLargeTiles,
                ItemRecoveryRange = itemRecoveryRange,
                QuickBoardRange = quickBoardRange,
                PlayerHousingEvictionTimeMinutes = playerHousingEvictionTime,
                DuelOutOfRangeGracePeriodMillis = duelOutOfRangeGracePeriodMillis,
                DuelRange = duelRange,
                CoOwnerTakeOwnershipSupplyTime = coOwnerTakeOwnershipSupplyTime,
                OfficerTakeOwnershipSupplyTime = officerTakeOwnershipSupplyTime,
                MemberTakeOwnershipSupplyTime = memberTakeOwnershipSupplyTime,
                EmpireStartingCurrency = empireStartingCurrency,
                EmpireRenameCurrencyCost = empireRenameCurrencyCost,
                EmpireMoveCapitalCurrencyCost = empireMoveCapitalCurrencyCost,
                HexiteCapsuleCurrencyCost = hexiteCapsuleCurrencyCost,
                ProspectingHerdImmunitySecs = prospectingHerdImmunitySecs,
                RpWalkSpeed = rpWalkSpeed,
                TravelerTaskWeeklyCredits = travelerTaskWeeklyCredits?.Select(c => new TravelerWeeklyTaskCredits
                {
                    TravelerType = c.travelerType,
                    WeeklyTaskCredits = c.weeklyTaskCredits,
                }).ToList() ?? new List<TravelerWeeklyTaskCredits>(),
                TravelerTaskRerollCreditCost = travelerTaskRerollCreditCost,
                EmpireWatchtowerUpkeepPerChunk = empireWatchtowerUpkeepPerChunk,
                EmpireWatchtowerUpkeepPerTotalChunks = empireWatchtowerUpkeepPerTotalChunks,
                FloatingPlatformRegionEdgeMarginChunks = floatingPlatformRegionEdgeMarginChunks,
            };
        }

        public override Action<List<ParametersDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportParametersDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_parameters_desc";
        }


#if UNITY_EDITOR && ODIN_INSPECTOR
        private bool ShouldShow(InspectorProperty prop)
        {
            if (string.IsNullOrEmpty(_search))
            {
                return true;
    		}

            return prop.Name.Contains(_search, StringComparison.InvariantCultureIgnoreCase);
		}
#endif
        public override object GetPrimaryKey(ParametersDesc sat)
        {
            return sat.Version;
        }

        [System.Serializable]
        public struct TravelerTaskWeeklyCredits
        {
            public NpcType travelerType;
            public int weeklyTaskCredits;
        }

    }
}