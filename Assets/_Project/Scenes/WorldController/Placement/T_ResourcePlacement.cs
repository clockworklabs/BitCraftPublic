using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Resources;
using SpacetimeDB;
using UnityEngine;
using Random = System.Random;

namespace BitCraft
{
    public static class T_ResourcePlacement
    {
        private static int _placingInRegions;
        public static event Action<float> OnPlacementProgress;

        public static bool Placing => _placingInRegions > 0;
        private static int _regionPlacementResultsApplied = 0;

        private static int _placementRequestsTotal;
        private static int _placementRequestsCompleted;

        public static void Init()
        {
            foreach (var connInfo in T_WorldControllerConnection.SpacetimeDbNetworkManager.RegionConnections)
            {
                (connInfo.Value.Connection as DbConnection).Reducers.OnWorldPlaceResource += ((ctx, request) =>
                    OnWorldPlaceResource(connInfo.Key, ctx, request));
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

            var resourcePlacements = row.Placements.Where(a => a.PlacementType == WorldPlacementType.Resource).ToList();
            if (!resourcePlacements.Any())
            {
                // Debug.Log("No resources were placed . . .");
                return;
            }

            Debug.Log($"Placed {resourcePlacements.Count} resources!");

            // additive if not first
            var additive = _regionPlacementResultsApplied != 0;
            T_SharedPreviewPoints.Instance.ApplyPlacementResults(
                resourcePlacements.Select(a => SmallHexTile.FromOffsetCoordinates(a.Coordinates)),
                true, additive);

            _regionPlacementResultsApplied++;
        }

        private static void OnWorldPlaceResource(int regionId, ReducerEventContext ev, WorldPlaceResourceRequest request)
        {
            if (!T_WorldControllerConnection.SpacetimeDbNetworkManager.IsTriggeredByMyIdentity(ev.Identity)) return;

            if (ev.Event.Status is Status.Failed(var message))
            {
                Debug.Log($"Failed to place resources {message}");
            }
            else
            {
                Debug.Log($"region {regionId} finished placing resources batch ({request.Resources.Count}) . . .");
            }

            _placementRequestsCompleted++;
            if (_placementRequestsTotal > 0)
            {
                OnPlacementProgress?.Invoke(Mathf.Clamp01((float)_placementRequestsCompleted / _placementRequestsTotal));
            }

            _placingInRegions--;
        }

        public static bool PlaceResourcesFromLocations(
            ResourceDefinition resourceDefinition,
            List<BiomeDefinition> biomes,
            IReadOnlyCollection<Vector3> worldLocations,
            int placementBatchSize,
            bool dryRun = false,
            bool addToResourcesLog = true,
            bool logPlacementResults = true,
            bool ignoreBiome = false,
            int randomDirectionSeed = 12345,
            float? chanceMultiplierIn = 1)
        {
            if (Placing) return false;

            _regionPlacementResultsApplied = 0;
            _placementRequestsCompleted = 0;
            _placementRequestsTotal = 0;

            Debug.Log($"Attempting to place {worldLocations.Count} resources . . . ");

            var batchSize = Math.Max(1, placementBatchSize);

            // separate positions into regions
            var regionSpawns = new Dictionary<int, List<SmallHexTile>>();
            foreach (var worldLocation in worldLocations)
            {
                if (!T_PlacementUtilities.FindRegionIdForLocation(worldLocation, out var regionId, out var offsetPosition))
                {
                    Debug.LogWarning($"Could not find region for {worldLocation} ({offsetPosition})");
                    continue;
                }

                if (!regionSpawns.TryGetValue(regionId, out var spawns))
                {
                    spawns = new List<SmallHexTile>();
                    regionSpawns.Add(regionId, spawns);
                }

                spawns.Add(offsetPosition);
            }

            if (!regionSpawns.Any())
            {
                Debug.Log("No valid region spawns found.");
                return true;
            }

            var dirRand = new Random(randomDirectionSeed);

            float? chanceMultiplier = null;
            if (chanceMultiplierIn != null)
            {
                chanceMultiplier = chanceMultiplierIn.Value;
            }

            // Create once (same clump + biome spawn rules reused across batches/regions)
            var resourceClumpInfo = CreateSpawnInfoFromResourceDefinition(resourceDefinition, biomes, chanceMultiplier);

            // Count total requests upfront so progress works
            foreach (var kvp in regionSpawns)
            {
                var count = kvp.Value.Count;
                _placementRequestsTotal += (count + batchSize - 1) / batchSize;
            }

            _placingInRegions = _placementRequestsTotal;
            OnPlacementProgress?.Invoke(0f);

            foreach (var regionSpawn in regionSpawns)
            {
                var regionId = regionSpawn.Key;
                var spawns = regionSpawn.Value;

                Debug.Log($"Attempting to place {spawns.Count} in region {regionId} . . . (batchSize={batchSize})");

                if (!T_WorldControllerConnection.SpacetimeDbNetworkManager.TryGetRegionConnection(regionId, out var connMan))
                {
                    Debug.Log($"Could not find region for {regionId}");
                    // Adjust inflight counts for the requests that will never be sent
                    var skippedRequests = (spawns.Count + batchSize - 1) / batchSize;
                    _placingInRegions -= skippedRequests;
                    _placementRequestsCompleted += skippedRequests;

                    if (_placementRequestsTotal > 0)
                    {
                        OnPlacementProgress?.Invoke(Mathf.Clamp01((float)_placementRequestsCompleted / _placementRequestsTotal));
                    }

                    continue;
                }

                var regionConnDb = connMan.Connection as DbConnection;

                for (var start = 0; start < spawns.Count; start += batchSize)
                {
                    var count = Math.Min(batchSize, spawns.Count - start);

                    var placements = new List<ResourcePlacement>(count);
                    for (var i = 0; i < count; i++)
                    {
                        var spawnCoords = spawns[start + i];
                        placements.Add(new ResourcePlacement
                        {
                            Coordinates = spawnCoords,
                            FacingDirection = (int)T_PlacementUtilities.RandomFlatDirection(randomDirectionSeed, dirRand)
                        });
                    }

                    regionConnDb.Reducers.WorldPlaceResource(new WorldPlaceResourceRequest
                    {
                        ResourceClumpInfo = resourceClumpInfo,
                        Resources = placements,
                        AddToResourcesLog = addToResourcesLog,
                        DryRun = dryRun,
                        LogResults = logPlacementResults,
                        IgnoreBiome = ignoreBiome
                    });
                }
            }

            return true;
        }

        private static ResourceClumpInfo CreateSpawnInfoFromResourceDefinition(
            ResourceDefinition resourceDefinition,
            List<BiomeDefinition> biomes,
            float? chanceMultiplier = null)
        {
            var resource = GetResource(resourceDefinition);
            var resourceClumpInfo = new ResourceClumpInfo
            {
                ClumpId = resourceDefinition.ResourceDetails.ClumpId,
                SpawnInfo = new List<SpawnInfo>()
            };

            foreach (var biome in resourceDefinition.Biomes)
            {
                if (biome.Chance <= 0f)
                {
                    continue;
                }

                var noiseOffset = biome.Noise.GetOffset(100000f);
                var chance = biome.Chance;

                // non-null means we use chance
                if (chanceMultiplier != null)
                {
                    chance *= chanceMultiplier.Value;
                }
                // otherwise we spawn always
                else
                {
                    chance = 1;
                }

                resourceClumpInfo.SpawnInfo.Add(new SpawnInfo
                {
                    BiomeIndex = (ulong)T_PlacementUtilities.GetBiomeIndex(biomes, biome.Biome),
                    Chance = chance,
                    NoiseOffsetX = noiseOffset.x,
                    NoiseOffsetY = noiseOffset.y,
                    NoiseThresholdBottom = biome.NoiseThreshold.x,
                    NoiseThresholdTop = biome.NoiseThreshold.y,
                    NoiseScale = biome.Noise.Scale,
                    NoiseOctaves = biome.Noise.Octaves,
                    NoisePersistance = biome.Noise.Persistance,
                    NoiseLacunarity = biome.Noise.Lacunarity,
                    SpawnsOnLand = resource.spawnsOnLand,
                    LandElevationMin = (short)resource.landElevationRange.x,
                    LandElevationMax = (short)resource.landElevationRange.y,
                    SpawnsInWater = resource.spawnsInWater,
                    WaterDepthMin = (short)resource.waterDepthRange.x,
                    WaterDepthMax = (short)resource.waterDepthRange.y,
                    MaxElevationDelta = resource.maxElevationDelta,
                });
            }

            return resourceClumpInfo;
        }

        private static StaticData.Resource GetResource(ResourceDefinition resourceDefinition)
        {
            var clumpId = resourceDefinition.ResourceDetails.ClumpId;
            return StaticData.StaticDataCache<StaticData.ResourceClump>.Get()
                .First(clump => clump.id == clumpId)
                .placements[0]
                .resource;
        }
    }
}