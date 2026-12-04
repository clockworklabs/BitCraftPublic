using System;
using System.Linq;
using BitCraft._Project.Tools.WorldGenDOTS.Data.AnimationCurve;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Pathfinding;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Managed
{
    /// <summary>
    /// Container for definitions and collections, which are passed to jobs. Replaces <see cref="WorldGraph"/>
    /// </summary>
    public class X_WorldGenInfo : IDisposable
    {
        #region Managed

        private bool _locked;
        public bool Locked => _locked;

        public readonly WorldDefinition WorldDefinition;

        #endregion

        #region Jobs

        public NativeArray<X_LandShapeDefinition> LandShapeDefinitions;
        public NativeArray<bool> LandShapeWaterMaps;
        public NativeArray<float> LandShapeNoiseMaps;

        public NativeArray<X_TerrainNode> TerrainNodes;
        public NativeArray<X_EntityNode> EntityNodes;

        public NativeArray<X_NoiseData> SimplexNoise;
        public NativeArray<float> NoiseMaps;

        public NativeArray<long> LandShapeSeeds;
        public NativeArray<int> LandShapeAreaIndexStarts;

        public NativeArray<byte> BiomesMapValues;

        public NativeArray<int> MaxDistanceValues;
        public NativeArray<float> MaxDistanceValuesOneOver;

        public NativeArray<X_BiomeDefinition> Biomes;
        public NativeArray<X_Mountain> Mountains;
        public NativeArray<float> BiomesMultipliers;
        public NativeList<X_NoiseBasedElevationLayer> BiomeNoiseBasedElevationLayers;
        public NativeArray<int> TerrainNodeDistancesToDifferentBiomes;

        public NativeParallelHashMap<int, byte> SeaNeighbors;
        public NativeParallelHashMap<int, byte> WaterNeighbors;

        public BlobAssetReference<X_BlobCurve> LandCurve;
        public NativeParallelHashMap<int, byte> LakeDepthNodes;
        public NativeParallelHashMap<int, X_Lake> Lakes;
        public NativeParallelHashMap<int, byte> LakeNodes;
        public NativeParallelHashMap<int2, int> LakeBorderNodes;
        public NativeParallelHashMap<int, float> LakeNodePathfindingCosts;

        public NativeParallelHashMap<int2, X_River> Rivers;
        public NativeParallelHashMap<int, int> RiverPaths;

        public NativeList<X_PathfindingCostByElevationDifferenceRange> RiverGenerationSettingsPathfindingCosts;

        public NativeList<X_BuildingBiome> BuildingBiomes;
        public NativeArray<X_BuildingDefinition> Buildings;
        public NativeParallelHashMap<int2, int> IndexedBuildingBiomes;
        public NativeParallelHashMap<int, X_BuildingData> BuildingDatas;
        public NativeList<HexCoordinates> BuildingFootprints;
        public NativeArray<int> IgnoredBuildings;
        public NativeArray<HexDirection> HexDirectionsFlat;
        public NativeArray<HexDirection> HexDirectionsAll;
        public NativeArray<X_ResourceDefinition> ResourceDefinitions;
        public NativeList<X_ResourceBiome> ResourceBiomes;
        public NativeParallelHashMap<int2, int> IndexedResourceBiomes;
        public NativeList<HexCoordinates> ClumpResourceFootprints;
        public NativeList<HexCoordinates> ResourceFootprints;
        public NativeParallelHashMap<int, X_ResourceClump> ResourceClumps;
        public NativeList<X_ClumpResource> ResourceClumpResources;
        public NativeList<int2> ResourceClumpOffsets;
        public NativeList<int> ResourceClumpDirections;

        #endregion

        //todo world def details struct

        public Vector2Int WorldSize;

        public int TerrainWidth;
        public int TerrainDepth;
        public int TerrainWidthDepth;

        public int LandShapeAreaSum;
        public int LandShapesLength;

        public int TerrainNodesLength;

        public int BiomesMapValuesLength;
        public int BiomesCount;

        public int MountainsCount;

        public int EntityWidth;
        public int EntityDepth;
        public int EntityWidthDepth;

        public int BuildingsCount;
        public int HexDirectionsFlatLength;
        public int HexDirectionsAllLength;
        public Random Rand_BuildingPlacement_ValidOrigins;
        public int ResourcesCount;
        public Seed ResourceMapSeed;
        public NativeParallelHashMap<int, X_ResourceData> ResourceDatas;
        public NativeParallelHashMap<int, X_ResourceInfo> ResourceInfos;

        private X_WorldGenInitializationCode _initializedCode;
        public bool HasInitialized => _initializedCode != X_WorldGenInitializationCode.Uninitialized;

        public int Step;

        public NativeParallelHashMap<int, int> ResourceCounts;
        public NativeParallelHashMap<int, int> BuildingCounts;

        public X_WorldGenInfo(WorldDefinition worldDefinition)
        {
            WorldDefinition = worldDefinition;
        }

        /// <summary>
        /// 
        /// </summary>
        public void Initialize(int step, X_WorldGenInitializationCode initializationCode = X_WorldGenInitializationCode.Full)
        {
            var initialized = _initializedCode >= initializationCode;
            if (initialized &&
                step == Step) return;

            _initializedCode = initializationCode;

            //already initialized, dispose first
            if (_initializedCode > X_WorldGenInitializationCode.Uninitialized)
            {
                Dispose();
            }

            InitializeCollections();
            PopulateCollections(step, initializationCode);
        }

        /// <summary>
        /// 
        /// </summary>
        private void InitializeCollections()
        {
            var worldMapDef = WorldDefinition.WorldMap;
            WorldSize = WorldDefinition.Size;

            TerrainWidth = WorldDefinition.TerrainChunkWidth * WorldDefinition.Size.x;
            TerrainDepth = WorldDefinition.TerrainChunkHeight * WorldDefinition.Size.y;
            TerrainWidthDepth = TerrainWidth * TerrainDepth;

            LandShapeDefinitions =
                new NativeArray<X_LandShapeDefinition>(worldMapDef.Shapes.Length,
                    Allocator.Persistent);

            TerrainNodes = new NativeArray<X_TerrainNode>(TerrainWidthDepth, Allocator.Persistent);
            LakeDepthNodes = new NativeParallelHashMap<int, byte>(TerrainWidthDepth, Allocator.Persistent);

            //note: capacity suggestion?
            Lakes = new NativeParallelHashMap<int, X_Lake>(TerrainWidthDepth, Allocator.Persistent);
            LakeNodes = new NativeParallelHashMap<int, byte>(TerrainWidthDepth, Allocator.Persistent);

            //note: unsafe capacity?
            LakeBorderNodes = new NativeParallelHashMap<int2, int>(TerrainWidthDepth, Allocator.Persistent);

            //initialize
            EntityWidth = TerrainWidth * 3;
            EntityDepth = TerrainDepth * 3;
            EntityWidthDepth = EntityWidth * EntityDepth;
            EntityNodes = new NativeArray<X_EntityNode>(EntityWidthDepth, Allocator.Persistent);

            //RESULTS
            ResourceCounts = new NativeParallelHashMap<int, int>(WorldDefinition.ResourcesMap.Count, Allocator.Persistent);
            BuildingCounts = new NativeParallelHashMap<int, int>(WorldDefinition.BuildingsMap.Count, Allocator.Persistent);

            Rivers = new NativeParallelHashMap<int2, X_River>(0, Allocator.Persistent);
            // RiverPaths = new NativeList<int>(0, Allocator.Persistent);

            var maxValCount = 2 + WorldDefinition.BiomesMap.Count;
            MaxDistanceValues = new NativeArray<int>(maxValCount, Allocator.Persistent);
            MaxDistanceValuesOneOver = new NativeArray<float>(maxValCount, Allocator.Persistent);

            LandCurve = X_BlobCurve.Create(WorldDefinition.LandCurve, Allocator.Persistent);

            HexDirectionsFlatLength = 6;
            HexDirectionsFlat = new NativeArray<HexDirection>(HexDirectionsFlatLength, Allocator.Persistent);
            HexDirectionsFlat[0] = HexDirection.Ne;
            HexDirectionsFlat[1] = HexDirection.E;
            HexDirectionsFlat[2] = HexDirection.Se;
            HexDirectionsFlat[3] = HexDirection.Sw;
            HexDirectionsFlat[4] = HexDirection.W;
            HexDirectionsFlat[5] = HexDirection.Nw;

            HexDirectionsAllLength = 12;
            HexDirectionsAll = new NativeArray<HexDirection>(HexDirectionsAllLength, Allocator.Persistent);
            HexDirectionsAll[0] = HexDirection.Ne;
            HexDirectionsAll[1] = HexDirection.Ene;
            HexDirectionsAll[2] = HexDirection.E;
            HexDirectionsAll[3] = HexDirection.Ese;
            HexDirectionsAll[4] = HexDirection.Se;
            HexDirectionsAll[5] = HexDirection.S;
            HexDirectionsAll[6] = HexDirection.Sw;
            HexDirectionsAll[7] = HexDirection.Wsw;
            HexDirectionsAll[8] = HexDirection.W;
            HexDirectionsAll[9] = HexDirection.Wnw;
            HexDirectionsAll[10] = HexDirection.Nw;
            HexDirectionsAll[11] = HexDirection.N;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="step"></param>
        /// <param name="initializationCode"></param>
        public void PopulateCollections(int step, X_WorldGenInitializationCode initializationCode = X_WorldGenInitializationCode.Full)
        {
            var full = initializationCode == X_WorldGenInitializationCode.Full;
            if (full)
            {
                WorldGenStaticDataCache.GenerateCache();
            }

            Step = step;
            TerrainNodesLength = TerrainNodes.Length;

            //todo maybe not necessary; possibly faster iteration in jobs 
            //but then again, do we want to iterate once on main thread, or multiple times in jobs...?
            //And, do we care about generalizing the simplex job? Or is it fine for just shapes?
            //And, how many shapes are we actually going to have?
            RefreshLandShapes();

            //set biome map
            BiomesMapValuesLength = WorldDefinition.BiomesMap.Values.Length;
            BiomesMapValues = new NativeArray<byte>(BiomesMapValuesLength, Allocator.Persistent);
            for (int i = 0; i < BiomesMapValuesLength; i++)
            {
                var biome = WorldDefinition.BiomesMap.Values[i];
                BiomesMapValues[i] = biome;
            }

            RefreshBiomes(full);

            //set mountains
            MountainsCount = WorldDefinition.MountainsMap.Count;
            Mountains = new NativeArray<X_Mountain>(MountainsCount, Allocator.Persistent);
            if (full)
            {
                for (int i = 0; i < MountainsCount; i++)
                {
                    var mountain = WorldDefinition.MountainsMap[i];
                    var xMountain = new X_Mountain(mountain);

                    Mountains[i] = xMountain;
                }
            }

            //BUILDINGS
            //set buildings
            Rand_BuildingPlacement_ValidOrigins = X_MathUtils.CreateRandom(WorldDefinition.BuildingsMap.Seed.Value);

            BuildingsCount = WorldDefinition.BuildingsMap.Count;
            Buildings = new NativeArray<X_BuildingDefinition>(BuildingsCount, Allocator.Persistent);
            BuildingBiomes = new NativeList<X_BuildingBiome>(0, Allocator.Persistent);
            BuildingFootprints = new NativeList<HexCoordinates>(0, Allocator.Persistent);
            IndexedBuildingBiomes = new NativeParallelHashMap<int2, int>(0, Allocator.Persistent);
            IgnoredBuildings = new NativeArray<int>(WorldDefinition.BuildingsMap.Ignored.Length, Allocator.Persistent);

            if (full)
            {
                //set ignored
                for (int i = 0; i < WorldDefinition.BuildingsMap.Ignored.Length; i++)
                {
                    IgnoredBuildings[i] = WorldDefinition.BuildingsMap.Ignored[i];
                }
            }

            var buildingBiomeIndex = 0;
            var buildingBiomeSum = 0;
            var buildingFootprintSum = 0;

            if (full)
            {
                //initialize buildings
                for (int i = 0; i < BuildingsCount; i++)
                {
                    var building = WorldDefinition.BuildingsMap.GetBuilding(i);
                    var xBuilding = new X_BuildingDefinition(i, building, buildingBiomeSum, buildingFootprintSum);
                    Buildings[i] = xBuilding;

                    //add building biomes
                    for (int j = 0; j < building.BiomesCount; j++)
                    {
                        var buildingBiome = building.GetBiome(j);

                        //todo: better managed way to get biome index?
                        var biomeIndex = WorldDefinition.BiomesMap.GetBiomeIndex(buildingBiome.Biome);
                        BuildingBiomes.Add(new X_BuildingBiome(i, biomeIndex, buildingBiome));
                        IndexedBuildingBiomes.Add(new int2(i, biomeIndex), buildingBiomeIndex);
                        buildingBiomeIndex++;
                    }

                    //add footprints
                    for (int j = 0; j < building.BuildingDetails.Footprint.Length; j++)
                    {
                        var footprintPos = building.BuildingDetails.Footprint[j];
                        BuildingFootprints.Add(footprintPos);
                    }

                    buildingBiomeSum += building.BiomesCount;
                    buildingFootprintSum += building.BuildingDetails.Footprint.Length;
                }
            }

            //note arbitrary: assumes max is each building placed in each biome at most 50 times.

            var buildingDatasCap = math.min(EntityWidthDepth,
                50 * buildingBiomeSum * (buildingFootprintSum > 0 ? buildingFootprintSum : 1));
            BuildingDatas = new NativeParallelHashMap<int, X_BuildingData>(buildingDatasCap, Allocator.Persistent);

            //RESOURCES
            ResourcesCount = WorldDefinition.ResourcesMap.Count;
            ResourceDefinitions = new NativeArray<X_ResourceDefinition>(ResourcesCount, Allocator.Persistent);

            //note: cap is arbitrary and extended in proceeding loop
            ResourceBiomes = new NativeList<X_ResourceBiome>(ResourcesCount, Allocator.Persistent);
            IndexedResourceBiomes = new NativeParallelHashMap<int2, int>(ResourcesCount, Allocator.Persistent);
            ResourceMapSeed = WorldDefinition.ResourcesMap.Seed;

            ClumpResourceFootprints = new NativeList<HexCoordinates>(Allocator.Persistent);

            ResourceClumps = new NativeParallelHashMap<int, X_ResourceClump>(ResourcesCount, Allocator.Persistent);
            ResourceClumpResources = new NativeList<X_ClumpResource>(Allocator.Persistent);
            ResourceClumpOffsets = new NativeList<int2>(Allocator.Persistent);
            ResourceClumpDirections = new NativeList<int>(Allocator.Persistent);
            ResourceInfos = new NativeParallelHashMap<int, X_ResourceInfo>(0, Allocator.Persistent);
            ResourceFootprints = new NativeList<HexCoordinates>(0, Allocator.Persistent);

            var clumpfootprintCountSum = 0;
            var resourceIdCountSum = 0;
            var resourceFootprintCountSum = 0;
            var resourceBiomeCountSum = 0;
            var clumpResourceFootprintSum = 0;

            for (int i = 0; i < ResourcesCount; i++)
            {
                var resource = WorldDefinition.ResourcesMap.GetResource(i);
                var biomeCount = resource.Count;
                ResourceDefinitions[i] = new X_ResourceDefinition(i, resource, resourceBiomeCountSum, biomeCount);
                if (resource.ResourceDetails.ClumpId <= 0) continue;

                for (int j = 0; j < biomeCount; j++)
                {
                    var resourceBiome = resource.GetBiome(j);

                    //todo: better managed way to get biome index?
                    var biomeIndex = WorldDefinition.BiomesMap.GetBiomeIndex(resourceBiome.Biome);
                    ResourceBiomes.Add(new X_ResourceBiome(i, biomeIndex, resourceBiome));
                    IndexedResourceBiomes.TryAdd(new int2(i, biomeIndex), j);
                }
                resourceBiomeCountSum += biomeCount;

                if (full)
                {
                    var clump = StaticDataCache<ResourceClump>.Get()
                        .First(c => c.id == resource.ResourceDetails.ClumpId);

                    //add resource clump
                    if (!ResourceClumps.ContainsKey(resource.ResourceDetails.ClumpId))
                    {
                        var resourceIdCount = clump.placements.Count;

                        var clumpFootprints =
                            WorldGenStaticDataCache.ResourceClumpFootprints[resource.ResourceDetails.ClumpId];
                        var clumpFootprintCount = clumpFootprints.Length;

                        //add footprints
                        for (int j = 0; j < clumpFootprintCount; j++)
                        {
                            var footprintPos = clumpFootprints[j];
                            ClumpResourceFootprints.Add(footprintPos);
                        }

                        //add resource ids
                        for (int j = 0; j < resourceIdCount; j++)
                        {
                            var resourceId = clump.placements[j].resource.id;
                            var resourceFootprints = WorldGenStaticDataCache.ResourceFootprints[resourceId];

                            //1 because clump adds 0,0 if length == 0
                            var clumpResourceFootprintCount = math.max(1, resourceFootprints.Length);

                            ResourceClumpResources.Add(new X_ClumpResource(resourceId, clumpResourceFootprintSum));
                            clumpResourceFootprintSum += clumpResourceFootprintCount;

                            ResourceClumpOffsets.Add(new int2(clump.placements[j].xz.x, clump.placements[j].xz.z));
                            ResourceClumpDirections.Add(clump.placements[j].direction);

                            if (!ResourceInfos.ContainsKey(resourceId))
                            {
                                var resourceFootprintCount = resourceFootprints.Length;
                                for (int k = 0; k < resourceFootprintCount; k++)
                                {
                                    ResourceFootprints.Add(resourceFootprints[k]);
                                }

                                var resourceInfo =
                                    new X_ResourceInfo(resourceFootprintCountSum, resourceFootprintCount);
                                ResourceInfos.Add(resourceId, resourceInfo);

                                resourceFootprintCountSum += resourceFootprintCount;
                            }
                        }

                        //add clump
                        var xclump = new X_ResourceClump(resourceIdCountSum, resourceIdCount, clumpfootprintCountSum,
                            clumpFootprintCount);
                        ResourceClumps.TryAdd(resource.ResourceDetails.ClumpId, xclump);

                        resourceIdCountSum += resourceIdCount;
                        clumpfootprintCountSum += clumpFootprintCount;
                    }
                }
            }

            // Resource data is keyed by entity node index, so it cannot exceed the entity grid.
            // Use long arithmetic before clamping: the content-based estimate can otherwise
            // overflow, or make NativeParallelHashMap's internal byte-size calculation overflow.
            var predictedResourceDatasCap = 10L * ResourcesCount * BiomesCount *
                                            math.max(1, clumpfootprintCountSum);
            var resourceDatasCap = (int)Math.Min(EntityWidthDepth,
                Math.Max(TerrainNodesLength, predictedResourceDatasCap));
            ResourceDatas = new NativeParallelHashMap<int, X_ResourceData>(resourceDatasCap, Allocator.Persistent);

            SeaNeighbors = new NativeParallelHashMap<int, byte>(TerrainNodesLength, Allocator.Persistent);
            WaterNeighbors = new NativeParallelHashMap<int, byte>(TerrainNodesLength, Allocator.Persistent);

            //resize collections
            //todo might want to move to a job if scheduling/cap is unknown until job finishes
            SimplexNoise = new NativeArray<X_NoiseData>(LandShapesLength * X_Noise.PSIZE, Allocator.Persistent);

            NoiseMaps = new NativeArray<float>(LandShapeAreaSum, Allocator.Persistent);
            LandShapeNoiseMaps = new NativeArray<float>(LandShapeAreaSum, Allocator.Persistent);
            LandShapeWaterMaps = new NativeArray<bool>(LandShapeAreaSum, Allocator.Persistent);
            LakeNodePathfindingCosts = new NativeParallelHashMap<int, float>(TerrainNodesLength, Allocator.Persistent);
        }

        /// <summary>
        /// 
        /// </summary>
        public void Dispose()
        {
            if (LandShapeDefinitions.IsCreated) LandShapeDefinitions.Dispose();
            if (LandShapeWaterMaps.IsCreated) LandShapeWaterMaps.Dispose();
            if (LandShapeNoiseMaps.IsCreated) LandShapeNoiseMaps.Dispose();

            if (TerrainNodes.IsCreated) TerrainNodes.Dispose();

            if (EntityNodes.IsCreated) EntityNodes.Dispose();

            if (SimplexNoise.IsCreated) SimplexNoise.Dispose();
            if (NoiseMaps.IsCreated) NoiseMaps.Dispose();

            if (LandShapeSeeds.IsCreated) LandShapeSeeds.Dispose();
            if (LandShapeAreaIndexStarts.IsCreated) LandShapeAreaIndexStarts.Dispose();

            if (BiomesMapValues.IsCreated) BiomesMapValues.Dispose();

            if (MaxDistanceValues.IsCreated) MaxDistanceValues.Dispose();
            if (MaxDistanceValuesOneOver.IsCreated) MaxDistanceValuesOneOver.Dispose();

            if (Biomes.IsCreated)
            {
                for (int i = 0; i < Biomes.Length; i++)
                {
                    Biomes[i].Dispose();
                }
                Biomes.Dispose();
            }

            if (Mountains.IsCreated)
            {
                for (int i = 0; i < Mountains.Length; i++)
                {
                    Mountains[i].Dispose();
                }
                Mountains.Dispose();
            }

            if (TerrainNodeDistancesToDifferentBiomes.IsCreated) TerrainNodeDistancesToDifferentBiomes.Dispose();
            if (SeaNeighbors.IsCreated) SeaNeighbors.Dispose();
            if (WaterNeighbors.IsCreated) WaterNeighbors.Dispose();
            if (BiomesMultipliers.IsCreated) BiomesMultipliers.Dispose();
            if (LandCurve.IsCreated) LandCurve.Dispose();
            if (LakeDepthNodes.IsCreated) LakeDepthNodes.Dispose();
            if (LakeNodes.IsCreated) LakeNodes.Dispose();
            if (LakeBorderNodes.IsCreated) LakeBorderNodes.Dispose();
            if (Lakes.IsCreated) Lakes.Dispose();
            if (LakeNodePathfindingCosts.IsCreated) LakeNodePathfindingCosts.Dispose();
            if (RiverGenerationSettingsPathfindingCosts.IsCreated) RiverGenerationSettingsPathfindingCosts.Dispose();

            if (Rivers.IsCreated) Rivers.Dispose();
            if (RiverPaths.IsCreated) RiverPaths.Dispose();

            if (BuildingBiomes.IsCreated) BuildingBiomes.Dispose();
            if (Buildings.IsCreated) Buildings.Dispose();
            if (IndexedBuildingBiomes.IsCreated) IndexedBuildingBiomes.Dispose();
            if (BuildingFootprints.IsCreated) BuildingFootprints.Dispose();
            if (IgnoredBuildings.IsCreated) IgnoredBuildings.Dispose();
            if (BuildingDatas.IsCreated) BuildingDatas.Dispose();
            if (HexDirectionsFlat.IsCreated) HexDirectionsFlat.Dispose();
            if (ResourceDefinitions.IsCreated) ResourceDefinitions.Dispose();
            if (ResourceBiomes.IsCreated) ResourceBiomes.Dispose();
            if (IndexedResourceBiomes.IsCreated) IndexedResourceBiomes.Dispose();
            if (ClumpResourceFootprints.IsCreated) ClumpResourceFootprints.Dispose();
            if (ResourceClumps.IsCreated) ResourceClumps.Dispose();
            if (ResourceClumpResources.IsCreated) ResourceClumpResources.Dispose();
            if (ResourceClumpOffsets.IsCreated) ResourceClumpOffsets.Dispose();
            if (ResourceClumpDirections.IsCreated) ResourceClumpDirections.Dispose();
            if (ResourceDatas.IsCreated) ResourceDatas.Dispose();
            if (ResourceInfos.IsCreated) ResourceInfos.Dispose();
            if (ResourceFootprints.IsCreated) ResourceFootprints.Dispose();

            if (HexDirectionsAll.IsCreated) HexDirectionsAll.Dispose();
            if (HexDirectionsFlat.IsCreated) HexDirectionsFlat.Dispose();
            if (BiomeNoiseBasedElevationLayers.IsCreated) BiomeNoiseBasedElevationLayers.Dispose();

            if (ResourceCounts.IsCreated) ResourceCounts.Dispose();
            if (BuildingCounts.IsCreated) BuildingCounts.Dispose();
        }

        public void Lock()
        {
            _locked = true;
        }

        public void Unlock()
        {
            _locked = false;
        }

        public void ResetBiomeMap()
        {
            BiomesMapValuesLength = 0;
            if (BiomesMapValues.IsCreated)
            {
                BiomesMapValues.Dispose();
            }

            BiomesMapValues = new NativeArray<byte>(BiomesMapValuesLength, Allocator.Persistent);
        }

        public void FillWithBiome(int biomeIndex)
        {
            if (!Biomes.IsCreated || !BiomesMapValues.IsCreated || biomeIndex >= Biomes.Length)
            {
                return;
            }

            for (var i = 0; i < BiomesMapValues.Length; i++)
            {
                BiomesMapValues[i] = (byte)biomeIndex;
            }
        }

        public NativeArray<byte> GetBiomeMapValues(int index)
        {
            var values = BiomesMapValues;
            if (index >= BiomesMapValuesLength)
            {
                var size = Mathf.CeilToInt(Mathf.Sqrt(index));

                var length = (size * size) + 1;
                var newMap = new NativeArray<byte>(length, Allocator.Persistent);
                NativeArray<byte>.Copy(values, newMap, values.Length);
                values.Dispose();
                values = newMap;
                BiomesMapValuesLength = length;
                BiomesMapValues = newMap;
            }

            // Debug.Log($"biome value length {BiomesMapValues.Length}");

            return values;
        }

        public void RefreshBiomes(bool full)
        {
            BiomesCount = WorldDefinition.BiomesMap.Count;

            if (Biomes.IsCreated) Biomes.Dispose();
            Biomes = new NativeArray<X_BiomeDefinition>(BiomesCount, Allocator.Persistent);

            var biomesTerrainNodeCount = TerrainNodesLength * BiomesCount;

            if (TerrainNodeDistancesToDifferentBiomes.IsCreated) TerrainNodeDistancesToDifferentBiomes.Dispose();
            TerrainNodeDistancesToDifferentBiomes =
                new NativeArray<int>(biomesTerrainNodeCount, Allocator.Persistent);

            if (BiomesMultipliers.IsCreated) BiomesMultipliers.Dispose();
            BiomesMultipliers =
                new NativeArray<float>(biomesTerrainNodeCount, Allocator.Persistent);

            //set biomes
            var biomeNoiseElevationSum = 0;
            var riverGenerationPathfindingCostsSum = 0;

            if (BiomeNoiseBasedElevationLayers.IsCreated) BiomeNoiseBasedElevationLayers.Dispose();
            BiomeNoiseBasedElevationLayers = new NativeList<X_NoiseBasedElevationLayer>(Allocator.Persistent);

            if (RiverGenerationSettingsPathfindingCosts.IsCreated) RiverGenerationSettingsPathfindingCosts.Dispose();
            RiverGenerationSettingsPathfindingCosts =
                new NativeList<X_PathfindingCostByElevationDifferenceRange>(Allocator.Persistent);
            for (int i = 0; i < BiomesCount; i++)
            {
                var biome = WorldDefinition.BiomesMap.Biomes[i];
                var xBiome = new X_BiomeDefinition(biome, biomeNoiseElevationSum, riverGenerationPathfindingCostsSum);

                Biomes[i] = xBiome;

                //add noise based layer
                for (int j = 0; j < biome.NoiseBasedElevationLayers.Length; j++)
                {
                    var noiseBasedElevationLayer = biome.NoiseBasedElevationLayers[j];
                    BiomeNoiseBasedElevationLayers.Add(new X_NoiseBasedElevationLayer(noiseBasedElevationLayer));
                }

                if (full)
                {
                    if (biome.RiverGenerationSettings != null)
                    {
                        //add pathfinding cost for river generation settings
                        for (int j = 0; j < biome.RiverGenerationSettings.PathfindingCosts.Length; j++)
                        {
                            var pathfindingCost = biome.RiverGenerationSettings.PathfindingCosts[j];
                            RiverGenerationSettingsPathfindingCosts.Add(
                                new X_PathfindingCostByElevationDifferenceRange(pathfindingCost));
                        }

                        riverGenerationPathfindingCostsSum += biome.RiverGenerationSettings.PathfindingCosts.Length;
                    }
                }

                //increment sums to keep track of length and start indexes
                biomeNoiseElevationSum += biome.NoiseBasedElevationLayers.Length;
            }
        }


        public void RefreshLandShapes()
        {
            LandShapesLength = WorldDefinition.WorldMap.Shapes.Length;

            if (LandShapeSeeds.IsCreated) LandShapeSeeds.Dispose();
            LandShapeSeeds = new NativeArray<long>(LandShapesLength, Allocator.Persistent);

            if (LandShapeAreaIndexStarts.IsCreated) LandShapeAreaIndexStarts.Dispose();
            LandShapeAreaIndexStarts = new NativeArray<int>(LandShapesLength, Allocator.Persistent);
            LandShapeAreaSum = 0;

            //set shapes
            for (int i = 0; i < WorldDefinition.WorldMap.Shapes.Length; i++)
            {
                var landShape = WorldDefinition.WorldMap.Shapes[i];

                var landShapeX = new X_LandShapeDefinition(LandShapeAreaSum, landShape, Step);

                LandShapeDefinitions[i] = landShapeX;

                LandShapeSeeds[i] = landShapeX.Noise.Seed;

                // Debug.Log("Seed " + landShapeX.Noise.Seed + " =?= " + landShape.Noise.Seed);
                LandShapeAreaIndexStarts[i] = LandShapeAreaSum;
                LandShapeAreaSum += landShapeX.WidthStep * landShapeX.HeightStep;
            }
        }
    }
}