using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft.Json;
using BitCraft.Spacetime;
using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Resources;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public static class WorldUploader
    {
        #region Private Methods

        private static bool IsOceanBiome(Biome biome) => biome is Biome.Ocean or Biome.UnchartedOcean;

        private static TerrainChunkState CreateTerrainChunk(int chunkZ, int chunkX, WorldDefinition worldDefinition)
        {
            const int terrainCellCount = TerrainChunkState.Width * TerrainChunkState.Height;

            var terrainChunk = new TerrainChunkState
            {
                ChunkIndex = (ulong)(chunkZ * 1000 + chunkX + 1), // 1000 is over the maximum chunk size and will skip a table access at runtime
                ChunkX = chunkX,
                ChunkZ = chunkZ,
                Dimension = (int)DimensionType.Overworld,
                Biomes = new List<uint>(terrainCellCount),
                Elevations = new List<short>(terrainCellCount),
                WaterLevels = new List<short>(terrainCellCount),
                WaterBodyTypes = new byte[terrainCellCount].ToList(),
                ZoningTypes = new byte[terrainCellCount].ToList(),
                OriginalElevations = new List<short>(terrainCellCount),
                BiomeDensity = new List<uint>(terrainCellCount)
            };

            return terrainChunk;
        }

        private static int GetTerrainNodeIndex(WorldDefinition worldDefinition, int chunkX, int chunkZ, int x, int z)
        {
            var terrainWidth = worldDefinition.Size.x * TerrainChunkState.Width;
            var chunkOffsetX = chunkX * TerrainChunkState.Width;
            var chunkOffsetZ = chunkZ * TerrainChunkState.Height;
            var terrainNodeX = chunkOffsetX + x;
            var terrainNodeZ = chunkOffsetZ + z;

            return terrainNodeZ * terrainWidth + terrainNodeX;
        }

        private static void ExtractTerrainNodeData(X_WorldGenInfo worldGenInfo, BiomesMapDefinition biomesMapDefinition, TerrainChunkState terrainChunk, int terrainCellIndex, int terrainNodeIndex)
        {
            var terrainNode = worldGenInfo.TerrainNodes[terrainNodeIndex];
            var zoningType = terrainNode.Elevation > terrainNode.WaterLevel && biomesMapDefinition.IsSpawnAt(terrainNode.WorldPosition) ? ZoningTypes.PlayerStartCell : ZoningTypes.None;
            var depth = Mathf.Max(0, terrainNode.WaterLevel - terrainNode.Elevation);
            byte waterBodyType = (byte)SurfaceType.Ground;
            if (IsOceanBiome((Biome)(terrainNode.Biomes & 0xFF)))
            {
                waterBodyType = (byte)SurfaceType.OceanBiome;
            }
            else if ((terrainNode.Biomes & 0xFF) == (uint)Biome.Swamp && depth > 0)
            {
                waterBodyType = (byte)SurfaceType.Swamp;
            }
            else
            {
                switch (terrainNode.Type)
                {
                    case X_NodeType.Sea: waterBodyType = (byte)SurfaceType.Ocean; break;
                    case X_NodeType.Lake: waterBodyType = (byte)SurfaceType.Lake; break;
                    case X_NodeType.River: waterBodyType = (byte)SurfaceType.River; break;
                    default: break;
                }
            }

            terrainChunk.Biomes.Add(terrainNode.Biomes);
            terrainChunk.Elevations.Add(terrainNode.Elevation);
            terrainChunk.WaterLevels.Add(terrainNode.WaterLevel);
            terrainChunk.ZoningTypes[terrainCellIndex] = zoningType;
            terrainChunk.WaterBodyTypes[terrainCellIndex] = waterBodyType;
            terrainChunk.OriginalElevations.Add(terrainNode.Elevation);
            terrainChunk.BiomeDensity.Add(terrainNode.BiomeDensity);
        }

        private static void ExtractEntityData(X_WorldGenInfo worldGenInfo, int terrainNodeIndex, List<WorldGenGeneratedBuilding> buildings, List<WorldGenGeneratedResourceDeposit> resources, Dictionary<int, int> resourceCountById)
        {
            // EntitiesGraph has 3 times the width and 3 times the height of the TerrainGraph
            for (var i = 0; i < 9; i++)
            {
                var entity = worldGenInfo.EntityNodes[terrainNodeIndex * 9 + i];
                if (entity.HasBuilding &&
                    worldGenInfo.BuildingDatas.TryGetValue(entity.BuildingDataId, out var buildingData) &&
                    buildingData.IsCenter)
                {
                    var building = worldGenInfo.Buildings[buildingData.BuildingDefId];
                    var offsetCoordinates = entity.Coordinates.ToOffsetCoordinates();

                    buildings.Add(new WorldGenGeneratedBuilding()
                    {
                        X = offsetCoordinates.X,
                        Z = offsetCoordinates.Z,
                        Building = new BuildingState
                        {
                            DirectionIndex = (int)buildingData.Direction,
                            BuildingDescriptionId = building.BuildingDetails.Id,
                        },
                        Dimension = (uint)DimensionType.Overworld
                    });
                }
                else if (entity.HasResource &&
                         worldGenInfo.ResourceDatas.TryGetValue(entity.ResourceDataId, out var resourceData) &&
                         resourceData.IsCenter)
                {
                    var offsetCoordinates = entity.Coordinates.ToOffsetCoordinates();

                    resources.Add(new WorldGenGeneratedResourceDeposit()
                    {
                        X = offsetCoordinates.X,
                        Z = offsetCoordinates.Z,
                        Deposit = new ResourceState
                        {
                            ResourceId = resourceData.ResourceId,
                            DirectionIndex = (int)resourceData.Direction
                        },
                        Dimension = (uint)DimensionType.Overworld
                    });

                    if (resourceCountById.TryGetValue(resourceData.ResourceId, out var existing))
                    {
                        resourceCountById[resourceData.ResourceId] = existing + 1;
                        continue;
                    }

                    resourceCountById[resourceData.ResourceId] = 1;
                }
            }
        }

        private static ResourcesLog CreateResourcesLog(WorldDefinition worldDefinition, Dictionary<int, int> resourceCountById)
        {
            var result = new ResourcesLog
            {
                Version = 0,
                WorldWidth = (ulong)worldDefinition.Size.x,
                WorldHeight = (ulong)worldDefinition.Size.y,
                ResourceClumps = new List<ResourceClumpInfo>(),
                Resources = new List<ResourceInfo>(),
                Random = new BitCraft.Spacetime.CommonRng { Seed = (int)(System.DateTime.Now - System.DateTime.UnixEpoch).TotalMilliseconds }
            };

            foreach (var resourceDefinition in worldDefinition.ResourcesMap.Resources)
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

                    resourceClumpInfo.SpawnInfo.Add(new SpawnInfo
                    {
                        BiomeIndex = (ulong)worldDefinition.BiomesMap.GetBiomeIndex(biome.Biome),
                        Chance = biome.Chance,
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
                        MaxElevationDelta = resource.maxElevationDelta
                    });
                }

                result.ResourceClumps.Add(resourceClumpInfo);
            }

            foreach (var kvp in resourceCountById)
            {
                result.Resources.Add(new ResourceInfo
                {
                    ResourceId = kvp.Key,
                    WorldTarget = kvp.Value
                });
            }

            return result;
        }

        // Assets/_Project/Tools/WorldGeneration4.0/Resources
        public static string ToFilepath(string filename)
        {
            return Path.Combine(Application.dataPath, "_Project", "Tools", "WorldGeneration4.0", "Data", filename);
        }

        public static readonly JsonSerializerSettings JsonSettings = new()
        {
            Converters =
            {
                new ByteArrayConverter(),
                new EnumConverter()
            },
            ContractResolver = new JsonContractResolver()
        };

        /// <summary>
        /// Parameter filepath is string.Empty if world gen cache is disabled for this world gen
        /// </summary>
        public static void Record(string filepath, string reducer, params object[] args)
        {
            if (string.IsNullOrEmpty(filepath)) { return; }
            var value = new ReducerCallRequest
            {
                fn = reducer,
                args = args
            };

            string text = JsonConvert.SerializeObject(value, JsonSettings);

            File.AppendAllLines(filepath, new List<string>() { text });
        }

        public static void UploadWorldFromRecord(DbConnection connection, string filepath)
        {
            string[] lines = File.ReadAllLines(filepath);

            foreach (string json in lines)
            {
                Dictionary<string, object> line = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);

                string reducer = line["fn"] as string;
                JArray args = line["args"] as JArray;

                switch (reducer)
                {
                    case "start_generating_world":
                        var sizeX = (int)args[0];
                        var sizeZ = (int)args[1];
                        var regionIndex = (byte)args[2];
                        var regionCount = (byte)args[2];
                        Debug.Log($"StartGeneratingWorld: {sizeX} {sizeZ} {regionIndex} {regionCount}");
                        connection.Reducers.StartGeneratingWorld(sizeX, sizeZ, regionIndex, regionCount);
                        break;
                    case "insert_terrain_chunk":
                        var terrainChunk = JsonConvert.DeserializeObject<TerrainChunkState>(args[0].ToString(Formatting.None));
                        var buildings = JsonConvert.DeserializeObject<List<WorldGenGeneratedBuilding>>(args[1].ToString(Formatting.None));
                        var resources = JsonConvert.DeserializeObject<List<WorldGenGeneratedResourceDeposit>>(args[2].ToString(Formatting.None));
                        Debug.Log($"InsertTerrainChunk: {terrainChunk} {buildings} {resources}");
                        connection.Reducers.InsertTerrainChunk(terrainChunk, buildings, resources);
                        break;
                    case "insert_resources_log":
                        var resourcesLog = JsonConvert.DeserializeObject<ResourcesLog>(args[0].ToString(Formatting.None));
                        Debug.Log($"InsertResourcesLog: {resourcesLog}");
                        connection.Reducers.InsertResourcesLog(resourcesLog);
                        break;
                    default:
                        throw new Exception($"Unexpected reducer in world gen cache file: {reducer}");
                }
            }
        }

        private static StaticData.Resource GetResource(ResourceDefinition resourceDefinition)
        {
            var clumpId = resourceDefinition.ResourceDetails.ClumpId;
            return StaticData.StaticDataCache<StaticData.ResourceClump>.Get()
                .First(clump => clump.id == clumpId)
                .placements[0]
                .resource;
        }

        #endregion

        #region Public Methods

        public static void GenerateAndUploadWorld(WorldDefinition worldDefinition, DbConnection connection, string filepath, bool immediate = false)
        {
            var worldGenInfo = new X_WorldGenInfo(worldDefinition);

#if UNITY_EDITOR
            // FIXME: We don't call `FrameTick` on `connection` during `GenerateWorld`,
            // so if other updates are going out it won't process them, and may be dropped by the host.
            // When called by the `ServerSetupWindow`, we create the `connection`, pass it here, then throw it away after.
            // As such, we could instead create the connection within `GenerateAndUploadWorldCallback`,
            // rather than keeping it alive for the duration of the `GenerateWorld` call.
            X_WorldGeneration.Instance.GenerateWorld(worldGenInfo, X_WorldGenerator.DefaultWorldGenParameters, () =>
            {
                GenerateAndUploadWorldCallback(worldGenInfo, worldDefinition, connection, filepath);
            }, immediate);
#endif
        }

        private static void GenerateAndUploadWorldCallback(X_WorldGenInfo worldGenInfo, WorldDefinition worldDefinition,
            DbConnection connection, string filepath)
        {
            var buildings = new List<WorldGenGeneratedBuilding>();
            var resources = new List<WorldGenGeneratedResourceDeposit>();
            var resourceCountById = new Dictionary<int, int>();

            if (!string.IsNullOrEmpty(filepath))
            {
                File.Delete(filepath);
            }

            Debug.Log($"StartGeneratingWorld: {worldDefinition.Size.x} {worldDefinition.Size.y} {worldDefinition.RegionIndex} {worldDefinition.RegionCount}");
            connection.Reducers.StartGeneratingWorld(worldDefinition.Size.x, worldDefinition.Size.y, worldDefinition.RegionIndex, worldDefinition.RegionCount);
            Record(filepath, "start_generating_world", worldDefinition.Size.x, worldDefinition.Size.y, worldDefinition.RegionIndex, worldDefinition.RegionCount);

            // When submitting reducer requests through a connection, you *must* call `FrameTick` frequently!
            // Otherwise the connection will let its TCP buffer grow arbitrarily large,
            // and at some point SpacetimeDB will notice and drop the connection.
            // Normally in a game, this is called once per frame by the network manager,
            // but in editor scripts you must call it yourself.
            // The safest bet is to call it every time you issue a reducer request,
            // and also on every iteration of a loop where you do `Thread.Sleep` while waiting for an event.
            connection.FrameTick();

            var regionCoord = RegionCoordinates.FromRegionIndex(worldDefinition.RegionIndex, (byte)Mathf.Sqrt(worldDefinition.RegionCount));
            var regionOffsetX = regionCoord.X * worldDefinition.Size.x;
            var regionOffsetZ = regionCoord.Z * worldDefinition.Size.y;

            for (var chunkZ = 0; chunkZ < worldDefinition.Size.y; chunkZ++)
            {
                for (var chunkX = 0; chunkX < worldDefinition.Size.x; chunkX++)
                {
                    var terrainChunk = CreateTerrainChunk(chunkZ, chunkX, worldDefinition);
                    buildings.Clear();
                    resources.Clear();

                    for (var z = 0; z < TerrainChunkState.Height; z++)
                    {
                        for (var x = 0; x < TerrainChunkState.Width; x++)
                        {
                            var terrainCellIndex = z * TerrainChunkState.Width + x;
                            var terrainNodeIndex = GetTerrainNodeIndex(worldDefinition, chunkX, chunkZ, x, z);

                            ExtractTerrainNodeData(worldGenInfo, worldDefinition.BiomesMap, terrainChunk,
                                terrainCellIndex, terrainNodeIndex);
                            ExtractEntityData(worldGenInfo, terrainNodeIndex, buildings, resources, resourceCountById);
                        }
                    }

                    //Apply region offset
                    terrainChunk.ChunkX += regionOffsetX;
                    terrainChunk.ChunkZ += regionOffsetZ;
                    terrainChunk.ChunkIndex = TerrainChunkState.CalculateChunkIndex(terrainChunk.Coordinates);
                    foreach (var building in buildings)
                    {
                        building.X += regionOffsetX * TerrainChunkState.Width * 3;
                        building.Z += regionOffsetZ * TerrainChunkState.Height * 3;
                    }
                    foreach (var resource in resources)
                    {
                        resource.X += regionOffsetX * TerrainChunkState.Width * 3;
                        resource.Z += regionOffsetZ * TerrainChunkState.Height * 3;
                    }

                    Debug.Log($"InsertTerrainChunk: {terrainChunk} {buildings} {resources}");
                    connection.Reducers.InsertTerrainChunk(terrainChunk, buildings, resources);
                    Record(filepath, "insert_terrain_chunk", terrainChunk, buildings, resources);

                    // When submitting reducer requests through a connection, you *must* call `FrameTick` frequently!
                    // Otherwise the connection will let its TCP buffer grow arbitrarily large,
                    // and at some point SpacetimeDB will notice and drop the connection.
                    // Normally in a game, this is called once per frame by the network manager,
                    // but in editor scripts you must call it yourself.
                    // The safest bet is to call it every time you issue a reducer request,
                    // and also on every iteration of a loop where you do `Thread.Sleep` while waiting for an event.
                    connection.FrameTick();
                }
            }

            var resourcesLog = CreateResourcesLog(worldDefinition, resourceCountById);

            // Register a callback on our last request which sets a flag.
            // That way, we can wait for the request to finish before returning,
            // to ensure that SpacetimeDB doesn't drop any of our outstanding requests when we disappear.
            bool resourcesLogInserted = false;
            connection.Reducers.OnInsertResourcesLog += (ctx, resourcesLog) =>
            {
                Debug.Log($"OnInsertResourcesLog, setting resourcesLogInserted to true: {resourcesLog}");
                resourcesLogInserted = true;
            };

            Debug.Log($"Inserting resources log: {resourcesLog}");

            Debug.Log($"InsertResourcesLog: {resourcesLog}");
            connection.Reducers.InsertResourcesLog(resourcesLog);
            Record(filepath, "insert_resources_log", resourcesLog);

            // Wait for all of our requests to be completed (or rather, our last request)
            // before dropping our connection.
            while (!resourcesLogInserted && connection.IsActive)
            {
                // When submitting reducer requests through a connection, you *must* call `FrameTick` frequently!
                // Otherwise the connection will let its TCP buffer grow arbitrarily large,
                // and at some point SpacetimeDB will notice and drop the connection.
                // Normally in a game, this is called once per frame by the network manager,
                // but in editor scripts you must call it yourself.
                // The safest bet is to call it every time you issue a reducer request,
                // and also on every iteration of a loop where you do `Thread.Sleep` while waiting for an event.
                connection.FrameTick();

                System.Threading.Thread.Sleep(10);
            }

            worldGenInfo.Dispose();
        }

        #endregion
    }
}