using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0.Biomes;
using SpacetimeDB;
using UnityEngine;
using Biome = BitCraft.Spacetime.Biome;
using Random = System.Random;

namespace BitCraft
{
    public static class T_BuildingPlacement
    {
        private static int _placingInRegions;
        public static event Action<float> OnPlacementProgress;

        public static bool Placing => _placingInRegions > 0;
        private static int _regionPlacementResultsApplied = 0;

        private static int _placementRequestsTotal;
        private static int _placementRequestsCompleted;

        public static void ResetPlacementResults()
        {
            _regionPlacementResultsApplied = 0;
        }

        public static void Init()
        {
            foreach (var connInfo in T_WorldControllerConnection.SpacetimeDbNetworkManager.RegionConnections)
            {
                (connInfo.Value.Connection as DbConnection).Reducers.OnWorldPlaceBuilding += ((ctx, request) =>
                    OnWorldPlaceBuilding(connInfo.Key, ctx, request));
            }

            foreach (var connInfo in T_WorldControllerConnection.SpacetimeDbNetworkManager.RegionConnections)
            {
                (connInfo.Value.Connection as DbConnection).Db.WorldEntityPlacementResults.OnInsert += WorldEntityPlacementResults_OnInsert;
            }
        }

        private static void WorldEntityPlacementResults_OnInsert(EventContext context, WorldEntityPlacementResults row)
        {
            if (!T_WorldControllerConnection.SpacetimeDbNetworkManager.IsTriggeredByMyIdentity(context))
            {
                Debug.Log($"Identity {context.Identity} not in ({T_WorldControllerConnection.SpacetimeDbNetworkManager.GetAllIdentities()})");
                return;
            }

            var buildingPlacements = row.Placements.Where(a => a.PlacementType == WorldPlacementType.Building).ToList();
            if (!buildingPlacements.Any())
            {
                // Debug.Log("No buildings were placed . . .");
                return;
            }

            Debug.Log($"Placed {buildingPlacements.Count} buildings!");

            var additive = _regionPlacementResultsApplied != 0;
            T_SharedPreviewPoints.Instance.ApplyPlacementResults(
                buildingPlacements.Select(a => SmallHexTile.FromOffsetCoordinates(a.Coordinates)),
                true, additive);

            _regionPlacementResultsApplied++;
        }

        private static void OnWorldPlaceBuilding(int regionId, ReducerEventContext ev, WorldPlaceBuildingRequest request)
        {
            if (!T_WorldControllerConnection.SpacetimeDbNetworkManager.IsTriggeredByMyIdentity(ev.Identity)) return;

            if (ev.Event.Status is Status.Failed(var message))
            {
                Debug.Log($"Failed to place buildings {message}");
            }
            else
            {
                Debug.Log($"region {regionId} finished placing buildings batch ({request.Buildings.Count}) . . .");
            }

            _placementRequestsCompleted++;
            if (_placementRequestsTotal > 0)
            {
                OnPlacementProgress?.Invoke(Mathf.Clamp01((float)_placementRequestsCompleted / _placementRequestsTotal));
            }

            _placingInRegions--;
        }

        public static bool PlaceBuildingsFromLocations(
            int buildingId,
            ConstructionRecipe constructionRecipe,
            BiomeDefinition[] inputBiomes,
            IReadOnlyCollection<Vector3> worldLocations,
            int placementBatchSize,
            List<BiomeDefinition> allBiomes,
            bool dryRun = false,
            bool logPlacementResults = true,
            bool clearAndLevelGround = true,
            bool ignoreClaims = true,
            bool ignoreDimensionRules = true,
            bool ignoreEmpireChecks = true,
            bool ignoreBiomes = false,
            int randomDirectionSeed = 12345)
        {
            if (Placing)
            {
                Debug.LogWarning("Already placing buildings . . .");
                return false;
            }

            _regionPlacementResultsApplied = 0;
            _placementRequestsCompleted = 0;
            _placementRequestsTotal = 0;

            Debug.Log($"Attempting to place {worldLocations.Count} buildings . . . ");

            var batchSize = placementBatchSize > 0 ? placementBatchSize : int.MaxValue;

            var regionPlacementGroups = new Dictionary<int, List<SmallHexTile>>();
            foreach (var worldLocation in worldLocations)
            {
                if (!T_PlacementUtilities.FindRegionIdForLocation(worldLocation, out var regionId, out var offsetPosition))
                {
                    Debug.Log($"Could not find region for {worldLocation} ({offsetPosition})");
                    continue;
                }

                if (!regionPlacementGroups.TryGetValue(regionId, out var spawns))
                {
                    spawns = new List<SmallHexTile>();
                    regionPlacementGroups.Add(regionId, spawns);
                }

                spawns.Add(offsetPosition);
            }

            if (!regionPlacementGroups.Any())
            {
                Debug.Log("No valid region placements found.");
                return true;
            }

            foreach (var kvp in regionPlacementGroups)
            {
                var count = kvp.Value.Count;
                _placementRequestsTotal += (count + batchSize - 1) / batchSize;
            }

            _placingInRegions = _placementRequestsTotal;
            OnPlacementProgress?.Invoke(0f);

            var dirRand = new Random(randomDirectionSeed);

            var buildingSpawnInfo = new BuildingSpawnInfo
            {
                Biomes = inputBiomes.Select(a => T_PlacementUtilities.GetBiomeIndex(allBiomes, a)).ToList(),
                BuildingDescriptionId = buildingId,
                ConstructionRecipeId = constructionRecipe != null ? constructionRecipe.id : null
            };

            foreach (var regionPlacement in regionPlacementGroups)
            {
                var regionId = regionPlacement.Key;
                var regionPlacements = regionPlacement.Value;

                Debug.Log($"Attempting to place {regionPlacements.Count} construction recipes in region {regionId} . . . (batchSize={batchSize})");

                if (!T_WorldControllerConnection.SpacetimeDbNetworkManager.TryGetRegionConnection(regionId, out var connMan))
                {
                    Debug.Log($"Could not find region for {regionId}");

                    var skippedRequests = (regionPlacements.Count + batchSize - 1) / batchSize;
                    _placingInRegions -= skippedRequests;
                    _placementRequestsCompleted += skippedRequests;

                    if (_placementRequestsTotal > 0)
                    {
                        OnPlacementProgress?.Invoke(Mathf.Clamp01((float)_placementRequestsCompleted / _placementRequestsTotal));
                    }

                    continue;
                }

                var regionConnDb = connMan.Connection as DbConnection;

                for (var start = 0; start < regionPlacements.Count; start += batchSize)
                {
                    var count = Math.Min(batchSize, regionPlacements.Count - start);

                    var placements = new List<BuildingPlacement>(count);
                    for (var i = 0; i < count; i++)
                    {
                        var spawnCoords = regionPlacements[start + i];
                        var dir = (int)T_PlacementUtilities.RandomFlatDirection(randomDirectionSeed, dirRand);

                        placements.Add(new BuildingPlacement
                        {
                            Coordinates = spawnCoords,
                            FacingDirection = dir
                        });
                    }

                    regionConnDb.Reducers.WorldPlaceBuilding(new WorldPlaceBuildingRequest
                    {
                        BuildingSpawnInfo = buildingSpawnInfo,
                        Buildings = placements,
                        DryRun = dryRun,
                        LogResults = logPlacementResults,
                        IgnoreClaims = ignoreClaims,
                        IgnoreDimensionRules = ignoreDimensionRules,
                        IgnoreEmpireChecks = ignoreEmpireChecks,
                        ClearAndLevelGround = clearAndLevelGround,
                        IgnoreBiomes = ignoreBiomes
                    });
                }
            }

            return true;
        }
    }
}