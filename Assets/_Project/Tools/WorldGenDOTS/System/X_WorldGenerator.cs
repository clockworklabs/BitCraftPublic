using BitCraft._Project.Tools.WorldGenDOTS.Data;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft.WorldGeneration_4_0;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.System
{
    public class X_WorldGenerator
    {
        public static X_WorldGenParameters DefaultWorldGenParameters =
            new X_WorldGenParameters(WorldDefinition.Step, 1) { };

        private static JobHandle _jobDependency;
        private static X_WorldGenInfo _worldGenInfo;
        private static X_WorldGenParameters _worldGenParameters;

        private static int ParallelForBatchSize => _worldGenParameters.ParallelForBatchSize;
        private static int WorldDefinitionStep => _worldGenParameters.WorldDefinitionStep;
        private static int BiomesMapDefinitionStep => WorldDefinitionStep * 6;

        public static bool GeneratingWorld => !_jobDependency.IsCompleted;


        /// <summary>
        /// 
        /// </summary>
        /// <param name="genInfo"></param>
        /// <param name="worldGenParameters"></param>
        public static void GenerateWorld(X_WorldGenInfo genInfo, X_WorldGenParameters worldGenParameters)
        {
            //INITIALIZE
            _worldGenInfo = genInfo;
            _worldGenParameters = worldGenParameters;
            _worldGenInfo.Initialize(worldGenParameters.WorldDefinitionStep);
            X_Noise.Initialize();

            //JOBS
            switch (worldGenParameters.FilterCode)
            {
                default:
                case X_WorldGenFilterCode.All:
                case X_WorldGenFilterCode.AllExceptResources:
                case X_WorldGenFilterCode.AllExceptBuildingsResources:
                    {
                        InitializeNoise();
                        ComputeTerrainTypes();
                        ComputeTerrainDistances();
                        SetElevation();
                        ComputeNoiseBasedLakes();
                        ComputeRivers();
                        ComputeBiomeDensityAndEncodeBiomes();

                        if (worldGenParameters.FilterCode != X_WorldGenFilterCode.AllExceptBuildingsResources)
                        {
                            ComputeBuildings();

                            if (worldGenParameters.FilterCode != X_WorldGenFilterCode.AllExceptResources)
                            { ComputeResources(); }
                        }
                        break;
                    }
                case X_WorldGenFilterCode.EntitiesOnly:
                    {
                        ComputeBuildings();
                        ComputeResources();
                        break;
                    }
                case X_WorldGenFilterCode.BuildingsOnly:
                    {
                        ComputeBuildings();
                        break;
                    }
                case X_WorldGenFilterCode.ResourcesOnly:
                    {
                        ComputeResources();
                        break;
                    }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        private static void InitializeNoise()
        {
            if (!X_Noise.InitializedViaJobs)
            {
                X_Noise.MarkInitializedViaJobs();

                //initialize simplex
                _jobDependency = new X_OpenSimplexJobs.InitializeOpenSimplexJob()
                {
                    Gradients2D = X_Noise.Gradients2D,
                    All = X_Noise.All,
                    Lookup2D = X_Noise.Lookup2D,
                }.Schedule(_jobDependency);

                //create noise helper simplex noise
                _jobDependency = new X_OpenSimplexJobs.CreateOpenSimplexJob()
                {
                    SimplexNoise = X_Noise.NoiseHelperSimplexNoise,
                    Gradients2D = X_Noise.Gradients2D,
                    Seed = X_Noise.Seed,
                }.Schedule(_jobDependency);
            }

            //create land shape simplexes
            _jobDependency = new X_OpenSimplexJobs.CreateOpenSimplexesJob()
            {
                SimplexNoise = _worldGenInfo.SimplexNoise,
                Gradients2D = X_Noise.Gradients2D,
                Seeds = _worldGenInfo.LandShapeSeeds,
            }.Schedule(_worldGenInfo.LandShapesLength, ParallelForBatchSize, _jobDependency);
        }

        /// <summary>
        /// 
        /// </summary>
        private static void ComputeTerrainTypes()
        {
            var terrainNodesLength = _worldGenInfo.TerrainNodesLength;
            var landShapeLength = _worldGenInfo.LandShapesLength;

            //populate noise maps
            _jobDependency = new X_TerrainGraphJobs.GetLandShapeNoiseMapJob()
            {
                LandShapeDefinitions = _worldGenInfo.LandShapeDefinitions,
                NoiseMaps = _worldGenInfo.NoiseMaps,
                SimplexNoise = _worldGenInfo.SimplexNoise,
                All = X_Noise.All,
                Lookup2D = X_Noise.Lookup2D,
                Step = WorldDefinitionStep,
            }.Schedule(landShapeLength, ParallelForBatchSize, _jobDependency);

            //populate land shape terrain types
            _jobDependency = new X_ComputeTerrainTypeJobs.PopulateLandShapeMapsWithTerrainTypes()
            {
                LandShapeDefinitions = _worldGenInfo.LandShapeDefinitions,
                NoiseMaps = _worldGenInfo.NoiseMaps,
                LandShapeWaterMaps = _worldGenInfo.LandShapeWaterMaps,
                LandShapeNoiseMaps = _worldGenInfo.LandShapeNoiseMaps,
            }.Schedule(landShapeLength, ParallelForBatchSize, _jobDependency);

            //initialize terrain nodes
            _jobDependency = new X_TerrainGraphJobs.InitializeTerrainNodes()
            {
                Step = WorldDefinitionStep,
                LandShapeWaterMaps = _worldGenInfo.LandShapeWaterMaps,
                TerrainNodes = _worldGenInfo.TerrainNodes,
                LandShapes = _worldGenInfo.LandShapeDefinitions,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                LandShapeAreaSum = _worldGenInfo.LandShapeAreaSum,
                LandShapesLength = _worldGenInfo.LandShapesLength,
                BiomesMapStep = BiomesMapDefinitionStep,
                BiomesMapValues = _worldGenInfo.BiomesMapValues,
            }.Schedule(terrainNodesLength, ParallelForBatchSize, _jobDependency);

            //start at 0 and floodfill sea
            _jobDependency = new X_ComputeTerrainTypeJobs.FloodFillSetTerrainNodeTypeJob()
            {
                Type_Filter = X_NodeType.Lake,
                Type_Set = X_NodeType.Sea,
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                OriginIndex = 0,
                TerrainNodesLength = _worldGenInfo.TerrainNodesLength
            }.Schedule(_jobDependency);
        }

        /// <summary>
        /// 
        /// </summary>
        private static void ComputeTerrainDistances()
        {
            //find outlines
            _jobDependency = new X_ComputeTerrainDistanceJobs.GetWaterSeaNeighborOutlineJob()
            {
                WaterNeighbors = _worldGenInfo.WaterNeighbors.AsParallelWriter(),
                SeaNeighbors = _worldGenInfo.SeaNeighbors.AsParallelWriter(),
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
            }.Schedule(_worldGenInfo.TerrainNodesLength, ParallelForBatchSize, _jobDependency);

            //determine distance values for sea and water
            _jobDependency = new X_ComputeTerrainDistanceJobs.SetTerrainNodeDistancesFill_SeaWater()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                MaxValues = _worldGenInfo.MaxDistanceValues,
                MaxValuesOneOver = _worldGenInfo.MaxDistanceValuesOneOver,
                SeaNeighbors = _worldGenInfo.SeaNeighbors,
                WaterNeighbors = _worldGenInfo.WaterNeighbors,
            }.Schedule(_jobDependency);

            for (int biomeIndex = 0; biomeIndex < _worldGenInfo.BiomesCount; biomeIndex++)
            {
                var biomeNeighbors =
                    new NativeParallelHashMap<int, byte>(_worldGenInfo.TerrainNodesLength, Allocator.TempJob);
                _jobDependency = new X_ComputeTerrainDistanceJobs.GetBiomeNeighborOutlineJob()
                {
                    BiomeIndex = biomeIndex,
                    BiomeNeighbors = biomeNeighbors.AsParallelWriter(),
                    TerrainNodes = _worldGenInfo.TerrainNodes,
                    TerrainWidth = _worldGenInfo.TerrainWidth,
                    TerrainDepth = _worldGenInfo.TerrainDepth,
                    BiomeCount = _worldGenInfo.BiomesCount,
                    TerrainNodeDistancesToDifferentBiomes = _worldGenInfo.TerrainNodeDistancesToDifferentBiomes,
                }.Schedule(_worldGenInfo.TerrainNodesLength, ParallelForBatchSize, _jobDependency);

                //determine distance values for biome
                _jobDependency = new X_ComputeTerrainDistanceJobs.SetTerrainNodeDistancesFill_Biomes()
                {
                    BiomeIndex = biomeIndex,
                    TerrainNodes = _worldGenInfo.TerrainNodes,
                    TerrainWidth = _worldGenInfo.TerrainWidth,
                    TerrainDepth = _worldGenInfo.TerrainDepth,
                    BiomeNeighbors = biomeNeighbors,
                    TerrainNodeDistancesToDifferentBiomes = _worldGenInfo.TerrainNodeDistancesToDifferentBiomes,
                    BiomeCount = _worldGenInfo.BiomesCount,
                }.Schedule(_jobDependency);

                biomeNeighbors.Dispose(_jobDependency);
            }

            //determine max values for each node
            _jobDependency = new X_ComputeTerrainDistanceJobs.FindMaxValueFromMinDistanceToDifferentBiomes()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                MaxValues = _worldGenInfo.MaxDistanceValues,
                MaxValuesOneOver = _worldGenInfo.MaxDistanceValuesOneOver,
            }.Schedule(_jobDependency);

            _jobDependency = new X_ComputeTerrainDistanceJobs.SetTerrainNodeDistanceRelativeJob()
            {
                MaxValuesOneOver = _worldGenInfo.MaxDistanceValuesOneOver,
                TerrainNodes = _worldGenInfo.TerrainNodes,
                Biomes = _worldGenInfo.Biomes,
                TerrainNodeBiomeMultipliers = _worldGenInfo.BiomesMultipliers,
                TerrainNodeDistancesToDifferentBiomes = _worldGenInfo.TerrainNodeDistancesToDifferentBiomes,
                BiomeCount = _worldGenInfo.BiomesCount,
            }.Schedule(_worldGenInfo.TerrainNodesLength, ParallelForBatchSize, _jobDependency);
        }

        /// <summary>
        /// 
        /// </summary>
        private static void SetElevation()
        {
            //calculate land elevation
            _jobDependency = new X_SetElevationJobs.CalculateLandElevationJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                Biomes = _worldGenInfo.Biomes,
                LandShapeWaterMaps = _worldGenInfo.LandShapeWaterMaps,
                LandShapeNoiseMaps = _worldGenInfo.LandShapeNoiseMaps,
                Mountains = _worldGenInfo.Mountains,
                LandShapeDefinitions = _worldGenInfo.LandShapeDefinitions,
                TerrainNodeBiomeMultipliers = _worldGenInfo.BiomesMultipliers,
                BiomeNoiseBasedElevationLayers = _worldGenInfo.BiomeNoiseBasedElevationLayers,
                NoiseHelperSimplexNoise = X_Noise.NoiseHelperSimplexNoise,
                Lookup2D = X_Noise.Lookup2D,
                All = X_Noise.All,
                OctaveOffsets = X_Noise.NoiseHelperOctaveOffsets,
                LandCurve = _worldGenInfo.LandCurve,
                NoiseInfluence = _worldGenInfo.WorldDefinition.NoiseInfluence,
                Step = WorldDefinitionStep,
                LandShapeAreaSum = _worldGenInfo.LandShapeAreaSum,
                BiomeCount = _worldGenInfo.BiomesCount,
                MountainsCount = _worldGenInfo.MountainsCount,
                SeaLevel = _worldGenInfo.WorldDefinition.SeaLevel,
            }.Schedule(_worldGenInfo.TerrainNodesLength, ParallelForBatchSize, _jobDependency);

            //calculate water level
            _jobDependency = new X_SetElevationJobs.CalculateWaterLevelJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                SeaLevel = _worldGenInfo.WorldDefinition.SeaLevel,
                LakeNodes = _worldGenInfo.LakeNodes.AsParallelWriter(),
            }.Schedule(_worldGenInfo.TerrainNodesLength, ParallelForBatchSize, _jobDependency);

            _jobDependency = new X_SetElevationJobs.FloodFillMinJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                FilteredNodes = _worldGenInfo.LakeNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                NodeParameterCode = X_NodeParameterCode.WaterLevel,
            }.Schedule(_jobDependency);

            //extend water level
            _jobDependency = new X_SetElevationJobs.ExtendWaterLevelJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
            }.Schedule(_worldGenInfo.TerrainNodesLength, ParallelForBatchSize, _jobDependency);

            //calculate water elevation
            _jobDependency = new X_SetElevationJobs.CalculateWaterElevationOrLakeDepthJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                LandShapeDefinitions = _worldGenInfo.LandShapeDefinitions,
                LandShapeNoiseMaps = _worldGenInfo.LandShapeNoiseMaps,
                LandShapeWaterMaps = _worldGenInfo.LandShapeWaterMaps,
                Biomes = _worldGenInfo.Biomes,
                SeaLevel = _worldGenInfo.WorldDefinition.SeaLevel,
                LandShapeAreaSum = _worldGenInfo.LandShapeAreaSum,
                BiomeCount = _worldGenInfo.BiomesCount,
                Step = WorldDefinitionStep,
                BiomeMultipliers = _worldGenInfo.BiomesMultipliers,
                Lookup2D = X_Noise.Lookup2D,
                All = X_Noise.All,
                OctaveOffsets = X_Noise.NoiseHelperOctaveOffsets,
                SimplexNoise_NH = X_Noise.NoiseHelperSimplexNoise,
                LakeDepthNodes = _worldGenInfo.LakeDepthNodes.AsParallelWriter(),
            }.Schedule(_worldGenInfo.TerrainNodesLength, ParallelForBatchSize, _jobDependency);
        }

        /// <summary>
        /// 
        /// </summary>
        private static void ComputeNoiseBasedLakes()
        {
            //note: Compute Depth translation is located in Set Elevation
            _jobDependency = new X_SetElevationJobs.FloodFillMinJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                FilteredNodes = _worldGenInfo.LakeDepthNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                NodeParameterCode = X_NodeParameterCode.Elevation,
            }.Schedule(_jobDependency);

            _jobDependency = new X_SetElevationJobs.ApplyDepthAndSetWaterLevelJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                Biomes = _worldGenInfo.Biomes,
                BiomesMultipliers = _worldGenInfo.BiomesMultipliers,
                BiomeCount = _worldGenInfo.BiomesCount,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
            }.Schedule(/*WorldGenInfo.TerrainNodesLength, ParallelForBatchSize*/_jobDependency);
        }

        /// <summary>
        /// 
        /// </summary>
        private static void ComputeRivers()
        {
            //todo instead of this, use a flood fill from WorldGenInfo.LakeDepthNodes since they've already been filtered

            var visited = new NativeParallelHashMap<int, byte>(_worldGenInfo.TerrainNodesLength, Allocator.TempJob);
            _jobDependency = new X_ComputeRiversJobs.FindLakesJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                Lakes = _worldGenInfo.Lakes.AsParallelWriter(),
                Visited = visited.AsParallelWriter(),
                Biomes = _worldGenInfo.Biomes,
                LakeBorderNodes = _worldGenInfo.LakeBorderNodes.AsParallelWriter()
            }.Schedule(/*WorldGenInfo.TerrainNodesLength, ParallelForBatchSize*/_jobDependency);
            visited.Dispose(_jobDependency);

            var lakeIds = new NativeList<int>(0, Allocator.TempJob);
            _jobDependency = new X_ComputeRiversJobs.SortLakeIdsByIdJob()
            {
                Lakes = _worldGenInfo.Lakes,
                LakeIds = lakeIds,
            }.Schedule(_jobDependency);

            _jobDependency = new X_ComputeRiversJobs.GetLakeNodePathfindingCosts()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                Lakes = _worldGenInfo.Lakes,
                LakeBorderNodes = _worldGenInfo.LakeBorderNodes,
                LakeNodePathfindingCosts = _worldGenInfo.LakeNodePathfindingCosts,
                Biomes = _worldGenInfo.Biomes,
                RiverGenerationSettingsPathfindingCosts = _worldGenInfo.RiverGenerationSettingsPathfindingCosts,
                LakeIds = lakeIds,
            }.Schedule(_jobDependency);

            _jobDependency = new X_ComputeRiversJobs.SetCapacityOfRiversJob()
            {
                Lakes = _worldGenInfo.Lakes,
                Rivers = _worldGenInfo.Rivers,
            }.Schedule(_jobDependency);

            _jobDependency = new X_ComputeRiversJobs.ComputeRiverCombinationsJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                Lakes = _worldGenInfo.Lakes,
                LakeBorderNodes = _worldGenInfo.LakeBorderNodes,
                LakeNodePathfindingCosts = _worldGenInfo.LakeNodePathfindingCosts,
                Rivers = _worldGenInfo.Rivers.AsParallelWriter(),
                LakeIds = lakeIds,
            }.Schedule(lakeIds, ParallelForBatchSize, _jobDependency);

            var riverPathSum = new NativeArray<int>(1, Allocator.TempJob);
            _jobDependency = new X_ComputeRiversJobs.FilterRiversJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                Biomes = _worldGenInfo.Biomes,
                Lakes = _worldGenInfo.Lakes,
                Rivers = _worldGenInfo.Rivers,
                LakeIds = lakeIds,
                RiverPathSum = riverPathSum,
            }.Schedule(_jobDependency);

            _worldGenInfo.RiverPaths = new NativeParallelHashMap<int, int>(0, Allocator.Persistent);
            _jobDependency = new X_ComputeRiversJobs.SetCapacityOfRiverPathsJob()
            {
                RiverPaths = _worldGenInfo.RiverPaths,
                RiverPathSum = riverPathSum,
            }.Schedule(_jobDependency);

            //dispose path sum
            riverPathSum.Dispose(_jobDependency);

            var riversList = new NativeList<X_River>(Allocator.TempJob);
            _jobDependency = new X_ComputeRiversJobs.SortRiversByLengthJob()
            {
                Rivers = _worldGenInfo.Rivers,
                RiversList = riversList,
            }.Schedule(_jobDependency);

            _jobDependency = new X_ComputeRiversJobs.ComputeRiverPathsJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                Biomes = _worldGenInfo.Biomes,
                Rivers = _worldGenInfo.Rivers,
                RiverPaths = _worldGenInfo.RiverPaths,
                LakeNodePathfindingCosts = _worldGenInfo.RiverGenerationSettingsPathfindingCosts,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                RiversList = riversList,
            }.Schedule(riversList, ParallelForBatchSize, _jobDependency);

            _jobDependency = new X_ComputeRiversJobs.ApplyRiverSegmentsJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                Biomes = _worldGenInfo.Biomes,
                Rivers = _worldGenInfo.Rivers,
                RiverPaths = _worldGenInfo.RiverPaths,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                RiversList = riversList,
            }.Schedule(_jobDependency);

            //dispose rivers list
            riversList.Dispose(_jobDependency);

            _jobDependency = new X_ComputeRiversJobs.LowerLakeBordersJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                LakeBorderNodes = _worldGenInfo.LakeBorderNodes,
                Lakes = _worldGenInfo.Lakes,
                LakeIds = lakeIds,
            }.Schedule( /*WorldGenInfo.Lakes.Count(), ParallelForBatchSize*/ _jobDependency);

            //dispose temp collections
            lakeIds.Dispose(_jobDependency);
        }

        /// <summary>
        /// 
        /// </summary>
        private static void ComputeBiomeDensityAndEncodeBiomes()
        {
            _jobDependency = new X_TerrainGraphJobs.ComputeBiomeDensityAndEncodeBiomesJob()
            {
                TerrainNodes = _worldGenInfo.TerrainNodes,
                BiomeMultipliers = _worldGenInfo.BiomesMultipliers,
                BiomeCount = _worldGenInfo.BiomesCount
            }.Schedule(_worldGenInfo.TerrainNodesLength, ParallelForBatchSize, _jobDependency);
        }

        /// <summary>
        /// 
        /// </summary>
        private static void ComputeBuildings()
        {
            var takenGrid_Buildings = new NativeArray<bool>(_worldGenInfo.EntityWidthDepth, Allocator.TempJob);

            var buildingsToRemove =
                new NativeParallelHashMap<int, byte>(_worldGenInfo.BuildingDatas.Capacity, Allocator.TempJob);

            _jobDependency = new X_EntityGraphJobs.InitializeEntityNodesJob()
            {
                EntityNodes = _worldGenInfo.EntityNodes,
                TerrainWidth = _worldGenInfo.TerrainWidth,
                TerrainDepth = _worldGenInfo.TerrainDepth,
                EntityWidth = _worldGenInfo.EntityWidth,
                TerrainNodes = _worldGenInfo.TerrainNodes,
                TakenGrid_Buildings = takenGrid_Buildings,
                EntityCount = _worldGenInfo.EntityWidthDepth,
            }.Schedule(_worldGenInfo.EntityWidthDepth, ParallelForBatchSize, _jobDependency);

            var buildingCoords = new NativeList<HexCoordinates>(_worldGenInfo.EntityWidthDepth, Allocator.TempJob);

            for (int i = 0; i < _worldGenInfo.BiomesCount; i++)
            {
                var buildingGens =
                    new NativeParallelHashMap<int, X_BuildingGen>(
                        _worldGenInfo.BuildingsCount * _worldGenInfo.BiomesCount, Allocator.TempJob);
                var indexedBuildingsToGen =
                    new NativeParallelHashMap<int2, byte>(_worldGenInfo.BuildingsCount * _worldGenInfo.BiomesCount,
                        Allocator.TempJob);

                _jobDependency = new X_ComputeBuildingsJobs.FindBiomeBuildingsToGenerateJob()
                {
                    IndexedBuildingBiomes = _worldGenInfo.IndexedBuildingBiomes,
                    BiomeIndex = i,
                    BuildingsCount = _worldGenInfo.BuildingsCount,
                    IndexedBuildingsToGen = indexedBuildingsToGen.AsParallelWriter(),
                    BuildingGens = buildingGens.AsParallelWriter(),
                    BuildingBiomes = _worldGenInfo.BuildingBiomes,
                    DebugIndexEnd = _worldGenParameters.DebugIndexEnd,
                }.Schedule(_worldGenInfo.BuildingsCount, ParallelForBatchSize, _jobDependency);

                var buildingsToGen = new NativeList<int>(Allocator.TempJob);
                _jobDependency = new X_ComputeBuildingsJobs.CopyBuildingsToGenToListJob()
                {
                    IndexedBuildingsToGen = indexedBuildingsToGen,
                    BuildingsToGenList = buildingsToGen,
                    UseOptimizations = true
                }.Schedule(_jobDependency);
                indexedBuildingsToGen.Dispose(_jobDependency);

                var validOrigins = new NativeList<int>(_worldGenInfo.EntityWidthDepth, Allocator.TempJob);
                var validGrid = new NativeArray<bool>(_worldGenInfo.EntityWidthDepth, Allocator.TempJob);
                _jobDependency = new X_ComputeBuildingsJobs.FindValidOriginsJob()
                {
                    EntityNodes = _worldGenInfo.EntityNodes,
                    TakenGrid = takenGrid_Buildings,
                    BiomeMultipliers = _worldGenInfo.BiomesMultipliers,
                    BiomeCount = _worldGenInfo.BiomesCount,
                    BiomeIndex = i,
                    ValidOrigins = validOrigins,
                    ValidGrid = validGrid,
                    EntityCount = _worldGenInfo.EntityWidthDepth
                }.Schedule(_jobDependency);

                _jobDependency = new X_ComputeBuildingsJobs.PlaceBuildingsJob()
                {
                    EntityNodes = _worldGenInfo.EntityNodes,
                    BuildingDefinitions = _worldGenInfo.Buildings,
                    TakenGrid = takenGrid_Buildings,
                    BiomeMultipliers = _worldGenInfo.BiomesMultipliers,
                    BuildingBiomes = _worldGenInfo.BuildingBiomes,
                    TerrainNodes = _worldGenInfo.TerrainNodes,
                    BuildingFootprints = _worldGenInfo.BuildingFootprints,
                    IgnoredBuildings = _worldGenInfo.IgnoredBuildings,
                    BuildingDatas = _worldGenInfo.BuildingDatas,
                    EntityWidth = _worldGenInfo.EntityWidth,
                    EntityDepth = _worldGenInfo.EntityDepth,
                    HexDirectionsFlat = _worldGenInfo.HexDirectionsFlat,
                    HexDirectionsFlatLength = _worldGenInfo.HexDirectionsFlatLength,
                    BuildingCoords = buildingCoords,
                    ValidOrigins = validOrigins,
                    BuildingGens = buildingGens,
                    ValidGrid = validGrid,
                    UseOptimizations = true,
                    BuildingsToGen = buildingsToGen,
                    RNG = _worldGenInfo.Rand_BuildingPlacement_ValidOrigins,
                    BiomeCount = _worldGenInfo.BiomesCount,
                    DebugIndexEnd = _worldGenParameters.DebugIndexEnd
                }.Schedule(_jobDependency);

                //dispose containers
                buildingsToGen.Dispose(_jobDependency);
                buildingGens.Dispose(_jobDependency);
                validOrigins.Dispose(_jobDependency);
                validGrid.Dispose(_jobDependency);
            }
            buildingCoords.Dispose(_jobDependency);
            takenGrid_Buildings.Dispose(_jobDependency);

            //remove all buildings that violate another building
            var buildingDatasKeysList = new NativeList<int>(Allocator.TempJob);
            _jobDependency = new X_ComputeBuildingsJobs.GetBuildingDatasAsList()
            {
                BuildingDatas = _worldGenInfo.BuildingDatas,
                BuildingDatasList = buildingDatasKeysList,
            }.Schedule(_jobDependency);

            _jobDependency = new X_ComputeBuildingsJobs.FindInvalidBuildingsJob()
            {
                BuildingDatas = _worldGenInfo.BuildingDatas,
                BuildingBiomes = _worldGenInfo.BuildingBiomes,
                EntityNodes = _worldGenInfo.EntityNodes,
                BuildingDatasKeysList = buildingDatasKeysList,
                BuildingsToRemove = buildingsToRemove.AsParallelWriter(),
            }.Schedule(buildingDatasKeysList, ParallelForBatchSize, _jobDependency);
            buildingDatasKeysList.Dispose(_jobDependency);

            _jobDependency = new X_ComputeBuildingsJobs.RemoveInvalidBuildingsJob()
            {
                EntityNodes = _worldGenInfo.EntityNodes,
                BuildingDatasToRemove = buildingsToRemove,
                BuildingDatas = _worldGenInfo.BuildingDatas,
            }.Schedule(_jobDependency);

            //dispose collections
            buildingsToRemove.Dispose(_jobDependency);
        }

        /// <summary>
        /// 
        /// </summary>
        private static void ComputeResources()
        {
            //for footprints
            var takenGrid_Resources = new NativeArray<bool>(_worldGenInfo.EntityWidthDepth, Allocator.TempJob);

            _jobDependency = new X_ComputeResourcesJobs.InitializeTakenGridJob()
            {
                TakenGrid = takenGrid_Resources,
                EntityNodes = _worldGenInfo.EntityNodes,
            }.Schedule(_worldGenInfo.EntityWidthDepth, ParallelForBatchSize, _jobDependency);

            _jobDependency = new X_ComputeResourcesJobs.ComputeResourcesJob()
            {
                TakenGrid = takenGrid_Resources,
                EntityNodes = _worldGenInfo.EntityNodes,
                ResourceClumpResources = _worldGenInfo.ResourceClumpResources,
                ResourceClumpResourceOffsets = _worldGenInfo.ResourceClumpOffsets,
                ResourceClumpResourceDirections = _worldGenInfo.ResourceClumpDirections,
                EntityWidth = _worldGenInfo.EntityWidth,
                EntityDepth = _worldGenInfo.EntityDepth,
                ResourceBiomes = _worldGenInfo.ResourceBiomes,
                BiomeCount = _worldGenInfo.BiomesCount,
                ResourceClumps = _worldGenInfo.ResourceClumps,
                ResourceDefinitions = _worldGenInfo.ResourceDefinitions,
                BiomeMultipliers = _worldGenInfo.BiomesMultipliers,
                ClumpResourceFootprints = _worldGenInfo.ClumpResourceFootprints,
                ResourceDatas = _worldGenInfo.ResourceDatas,
                SimplexNoise = X_Noise.NoiseHelperSimplexNoise,
                All = X_Noise.All,
                OctaveOffsets = X_Noise.NoiseHelperOctaveOffsets,
                Lookup2D = X_Noise.Lookup2D,
                EntityCount = _worldGenInfo.EntityWidthDepth,
                TerrainNodes = _worldGenInfo.TerrainNodes,
                HexDirectionsFlat = _worldGenInfo.HexDirectionsFlat,
                HexDirectionsFlatLength = _worldGenInfo.HexDirectionsFlatLength,
                HexDirectionsAllLength = _worldGenInfo.HexDirectionsAllLength,
                ResourceMapSeed = _worldGenInfo.ResourceMapSeed,
                ResourcesCount = _worldGenInfo.ResourcesCount,
                ResourceInfos = _worldGenInfo.ResourceInfos,
                ResourceFootprints = _worldGenInfo.ResourceFootprints,
                DebugIndex = _worldGenParameters.DebugIndexEnd,
                HexDirectionsAll = _worldGenInfo.HexDirectionsAll,
            }.Schedule(_jobDependency);

            takenGrid_Resources.Dispose(_jobDependency);
        }

        /// <summary>
        /// 
        /// </summary>
        public static void Complete()
        {
            _jobDependency.Complete();
        }
    }

}