using System;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building;
using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft.WorldGeneration_4_0;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Debug = UnityEngine.Debug;

namespace BitCraft._Project.Tools.WorldGenDOTS.Tests
{
    public partial class X_WorldGenTests
    {
        /// <summary>
        /// 
        /// </summary>
        public bool ComputeBuildings(bool externalTest = false)
        {
            // if (!ComputeRivers(true)) return false;

            //note: for consistency checking
            {
                if (!ComputeNoiseBasedLakes(true)) return false;
            }

            InitializeTest("Compute Buildings");
            ClearMapVisuals();

            if (Generate_Managed)
            {
                StartTest_Managed();
                WorldGraph.ComputeBiomeDensityAndEncodeBiomes(WorldDefinition, TerrainGraph);

                EntityGraph = new HexGraph<WorldGraph.EntityNode>(WorldGenInfo.EntityWidth, WorldGenInfo.EntityDepth);
                WorldGraph.SetupEntitiesGraph(TerrainGraph, EntityGraph);
                WorldGraph.SetBuildings(WorldDefinition, -1, EntityGraph);

                EndTest_Managed();
            }

            StartTest_DOTS();

            new X_TerrainGraphJobs.ComputeBiomeDensityAndEncodeBiomesJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                BiomeMultipliers = WorldGenInfo.BiomesMultipliers,
                BiomeCount = WorldGenInfo.BiomesCount
            }.Schedule(WorldGenInfo.TerrainNodesLength, ParallelForBatchSize).Complete();

            var takenGrid_Buildings = new NativeArray<bool>(WorldGenInfo.EntityWidthDepth, Allocator.TempJob);

            new X_EntityGraphJobs.InitializeEntityNodesJob()
            {
                EntityNodes = WorldGenInfo.EntityNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                EntityWidth = WorldGenInfo.EntityWidth,
                TerrainNodes = WorldGenInfo.TerrainNodes,
                TakenGrid_Buildings = takenGrid_Buildings,
                EntityCount = WorldGenInfo.EntityWidthDepth,
            }.Schedule(WorldGenInfo.EntityWidthDepth, ParallelForBatchSize).Complete();

            var buildingCoords = new NativeList<HexCoordinates>(WorldGenInfo.EntityWidthDepth, Allocator.TempJob);
            var maxCap = Int32.MaxValue / 65;

            for (int i = 0; i < WorldGenInfo.BiomesCount; i++)
            {
                var buildingsToGen = new NativeList<int>(Allocator.TempJob);
                var buildingGens = new NativeParallelHashMap<int, X_BuildingGen>(WorldGenInfo.BuildingsCount * WorldGenInfo.BiomesCount, Allocator.TempJob);
                var indexedBuildingsToGen =
                    new NativeParallelHashMap<int2, byte>(WorldGenInfo.BuildingsCount * WorldGenInfo.BiomesCount, Allocator.TempJob);

                new X_ComputeBuildingsJobs.FindBiomeBuildingsToGenerateJob()
                {
                    IndexedBuildingBiomes = WorldGenInfo.IndexedBuildingBiomes,
                    BiomeIndex = i,
                    BuildingsCount = WorldGenInfo.BuildingsCount,
                    IndexedBuildingsToGen = indexedBuildingsToGen.AsParallelWriter(),
                    BuildingGens = buildingGens.AsParallelWriter(),
                    BuildingBiomes = WorldGenInfo.BuildingBiomes,
                    DebugIndexEnd = -1,
                }.Schedule(WorldGenInfo.BuildingsCount, ParallelForBatchSize).Complete();

                new X_ComputeBuildingsJobs.CopyBuildingsToGenToListJob()
                {
                    IndexedBuildingsToGen = indexedBuildingsToGen,
                    BuildingsToGenList = buildingsToGen,
                    UseOptimizations = UseOptimizations
                }.Schedule().Complete();

                if (!UseOptimizations)
                {
                    var validOrigins = new NativeParallelHashMap<int, int>(WorldGenInfo.EntityWidthDepth, Allocator.TempJob);
                    var validGrid = new NativeParallelHashMap<int, bool>(WorldGenInfo.EntityWidthDepth, Allocator.TempJob);
                    new X_ComputeBuildingsJobs_C.SetCapacityOfOriginsGridJob()
                    {
                        BuildingsToGenList = buildingsToGen,
                        ValidOrigins = validOrigins,
                        ValidGrid = validGrid,
                        EntityCount = WorldGenInfo.EntityWidthDepth,
                        MaxCap = maxCap,
                    }.Schedule().Complete();

                    new X_ComputeBuildingsJobs_C.FindValidOriginsJob()
                    {
                        EntityNodes = WorldGenInfo.EntityNodes,
                        TakenGrid = takenGrid_Buildings,
                        BiomeMultipliers = WorldGenInfo.BiomesMultipliers,
                        BuildingBiomes = WorldGenInfo.BuildingBiomes,
                        BiomeCount = WorldGenInfo.BiomesCount,
                        EntityCount = WorldGenInfo.EntityWidthDepth,
                        BiomeIndex = i,
                        BuildingCoords = buildingCoords,
                        ValidOrigins = validOrigins.AsParallelWriter(),
                        BuildingGens = buildingGens,
                        ValidGrid = validGrid.AsParallelWriter(),
                        BuildingsToGen = buildingsToGen,
                    }.Schedule(buildingsToGen.Length, ParallelForBatchSize).Complete();

                    new X_ComputeBuildingsJobs_C.PlaceBuildingsJob()
                    {
                        EntityNodes = WorldGenInfo.EntityNodes,
                        BuildingDefinitions = WorldGenInfo.Buildings,
                        TakenGrid = takenGrid_Buildings,
                        BiomeMultipliers = WorldGenInfo.BiomesMultipliers,
                        BuildingBiomes = WorldGenInfo.BuildingBiomes,
                        TerrainNodes = WorldGenInfo.TerrainNodes,
                        BuildingFootprints = WorldGenInfo.BuildingFootprints,
                        IgnoredBuildings = WorldGenInfo.IgnoredBuildings,
                        BuildingDatas = WorldGenInfo.BuildingDatas,
                        EntityWidth = WorldGenInfo.EntityWidth,
                        EntityDepth = WorldGenInfo.EntityDepth,
                        HexDirectionsFlat = WorldGenInfo.HexDirectionsFlat,
                        BuildingCoords = buildingCoords,
                        ValidOrigins = validOrigins,
                        BuildingGens = buildingGens,
                        ValidGrid = validGrid,
                        BuildingsToGen = buildingsToGen,
                        EntityCount = WorldGenInfo.EntityWidthDepth,
                    }.Schedule().Complete();

                    validOrigins.Dispose();
                    validGrid.Dispose();
                }
                else
                {
                    var validOrigins = new NativeList<int>(WorldGenInfo.EntityWidthDepth, Allocator.TempJob);
                    var validGrid = new NativeArray<bool>(WorldGenInfo.EntityWidthDepth, Allocator.TempJob);

                    new X_ComputeBuildingsJobs.FindValidOriginsJob()
                    {
                        EntityNodes = WorldGenInfo.EntityNodes,
                        TakenGrid = takenGrid_Buildings,
                        BiomeMultipliers = WorldGenInfo.BiomesMultipliers,
                        BiomeCount = WorldGenInfo.BiomesCount,
                        BiomeIndex = i,
                        ValidOrigins = validOrigins,
                        ValidGrid = validGrid,
                        EntityCount = WorldGenInfo.EntityWidthDepth
                    }.Schedule().Complete();

                    new X_ComputeBuildingsJobs.PlaceBuildingsJob()
                    {
                        EntityNodes = WorldGenInfo.EntityNodes,
                        BuildingDefinitions = WorldGenInfo.Buildings,
                        TakenGrid = takenGrid_Buildings,
                        BiomeMultipliers = WorldGenInfo.BiomesMultipliers,
                        BuildingBiomes = WorldGenInfo.BuildingBiomes,
                        TerrainNodes = WorldGenInfo.TerrainNodes,
                        BuildingFootprints = WorldGenInfo.BuildingFootprints,
                        IgnoredBuildings = WorldGenInfo.IgnoredBuildings,
                        BuildingDatas = WorldGenInfo.BuildingDatas,
                        EntityWidth = WorldGenInfo.EntityWidth,
                        EntityDepth = WorldGenInfo.EntityDepth,
                        HexDirectionsFlat = WorldGenInfo.HexDirectionsFlat,
                        HexDirectionsFlatLength = WorldGenInfo.HexDirectionsFlatLength,
                        BuildingCoords = buildingCoords,
                        ValidOrigins = validOrigins,
                        BuildingGens = buildingGens,
                        ValidGrid = validGrid,
                        UseOptimizations = UseOptimizations,
                        BuildingsToGen = buildingsToGen,
                        RNG = WorldGenInfo.Rand_BuildingPlacement_ValidOrigins,
                        BiomeCount = WorldGenInfo.BiomesCount,
                        DebugIndexEnd = -1,
                    }.Schedule().Complete();

                    validOrigins.Dispose();
                    validGrid.Dispose();
                }

                buildingsToGen.Dispose();
                buildingGens.Dispose();
            }

            //remove all buildings that violate another building
            if (UseOptimizations)
            {
                //remove all buildings that violate another building
                var buildingDatasKeysList = new NativeList<int>(Allocator.TempJob);
                new X_ComputeBuildingsJobs.GetBuildingDatasAsList()
                {
                    BuildingDatas = WorldGenInfo.BuildingDatas,
                    BuildingDatasList = buildingDatasKeysList,
                }.Schedule().Complete();

                var buildingsToRemove =
                    new NativeParallelHashMap<int, byte>(WorldGenInfo.EntityWidthDepth, Allocator.TempJob);

                new X_ComputeBuildingsJobs.FindInvalidBuildingsJob()
                {
                    BuildingDatas = WorldGenInfo.BuildingDatas,
                    BuildingBiomes = WorldGenInfo.BuildingBiomes,
                    EntityNodes = WorldGenInfo.EntityNodes,
                    BuildingDatasKeysList = buildingDatasKeysList,
                    BuildingsToRemove = buildingsToRemove.AsParallelWriter(),
                }.Schedule(buildingDatasKeysList, ParallelForBatchSize).Complete();

                new X_ComputeBuildingsJobs.RemoveInvalidBuildingsJob()
                {
                    EntityNodes = WorldGenInfo.EntityNodes,
                    BuildingDatasToRemove = buildingsToRemove,
                    BuildingDatas = WorldGenInfo.BuildingDatas,
                }.Schedule().Complete();

                buildingDatasKeysList.Dispose();
                buildingsToRemove.Dispose();
            }

            buildingCoords.Dispose();

            //dispose collections
            takenGrid_Buildings.Dispose();

            EndTest_DOTS();

            if (!externalTest)
            {
                CompleteTest();
            }

            if (!externalTest && VerifyData)
            {
                var xbuildingCount = 0;
                var buildingCount = 0;
                // Debug.Log("building data count " + WorldGenInfo.BuildingDatas.Count());

                for (int i = 0; i < WorldGenInfo.EntityWidthDepth; i++)
                {
                    var entityNode = EntityGraph.Get(i);
                    var xentityNode = WorldGenInfo.EntityNodes[i];

                    var xbuildingId = -1;
                    if (xentityNode.BuildingDataId >= 0)
                    {
                        var xbuildingData = WorldGenInfo.BuildingDatas[xentityNode.BuildingDataId];
                        if (xbuildingData.BuildingDefId >= 0)
                        {
                            var xbuilding = WorldGenInfo.Buildings[xbuildingData.BuildingDefId];
                            xbuildingId = xbuilding.BuildingDetails.Id;
                            xbuildingCount++;
                        }
                    }

                    var buildingId = -1;
                    if (entityNode.Building != null)
                    {
                        buildingId = entityNode.Building.Details?.Id ?? -1;
                        if (buildingId >= 0)
                        {
                            buildingCount++;
                        }
                    }

                    var building = buildingId == xbuildingId;
                    if (!building)
                    {
                        Debug.Log("[BID] " + i + "(b:" + entityNode.TerrainNodes.Item1.Biomes + "): " + buildingId + " != " + xbuildingId);
                    }
                    // else if (buildingId != -1)
                    // {
                    //     Debug.Log("[BID] " + i + "(b:"+entityNode.TerrainNodes.Item1.Biomes + "): " + buildingId + " == " + xbuildingId);
                    // }
                }

                for (int i = 0; i < TerrainGraph.Count; i++)
                {
                    var node = TerrainGraph.Get(i);
                    var xnode = WorldGenInfo.TerrainNodes[i];

                    var biomes = node.Biomes;
                    var xbiomes = xnode.Biomes;

                    if (biomes != xbiomes)
                    {
                        Debug.Log("[BIOMES] " + i + " " + biomes + " != " + xbiomes);
                    }

                    var offset = node.Coordinates.ToOffsetCoordinates();
                    var xoffset = xnode.Coordinates.ToOffsetCoordinates();

                    if (offset.X != xoffset.X ||
                        offset.Z != xoffset.Z)
                    {
                        Debug.Log("[OFFSET] " + i + " (" + offset.X + "," + offset.Z + ")" + " != " + " (" + xoffset.X +
                                  "," + xoffset.Z + ")");
                    }
                }

                Debug.Log("MG building count: " + buildingCount);
                Debug.Log("DOTS building count: " + xbuildingCount);
            }

            SpawnBuildingObjects(DrawMap_Managed, DrawMap_DOTS);
            return true;
        }


    }
}