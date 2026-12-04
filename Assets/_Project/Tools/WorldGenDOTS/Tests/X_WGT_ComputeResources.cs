using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft.WorldGeneration_4_0;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Tests
{
    public partial class X_WorldGenTests
    {
        public bool ComputeResources(bool externalTest = false)
        {
            // if (!ComputeBuildings(true)) return false;

            if (!ComputeNoiseBasedLakes(true)) return false;

            InitializeTest("Compute Resources");

            if (Generate_Managed)
            {
                //note this is just for consistency checking
                {
                    EntityGraph = new HexGraph<WorldGraph.EntityNode>(WorldGenInfo.EntityWidth, WorldGenInfo.EntityDepth);
                    WorldGraph.SetupEntitiesGraph(TerrainGraph, EntityGraph);
                }

                StartTest_Managed();

                WorldGraph.ComputeResources(WorldDefinition, EntityGraph);

                EndTest_Managed();
            }


            //note this is just for consistency checking
            {
                var takenGrid_Buildings = new NativeArray<bool>(WorldGenInfo.EntityWidthDepth, Allocator.TempJob);
                //note generate managed only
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
                takenGrid_Buildings.Dispose();
            }

            StartTest_DOTS();

            //for footprints
            var takenGrid_Resources = new NativeArray<bool>(WorldGenInfo.EntityWidthDepth, Allocator.TempJob);
            var resources = new NativeList<HexCoordinates>(Allocator.TempJob);

            new X_ComputeResourcesJobs.InitializeTakenGridJob()
            {
                TakenGrid = takenGrid_Resources,
                EntityNodes = WorldGenInfo.EntityNodes,
            }.Schedule(WorldGenInfo.EntityWidthDepth, ParallelForBatchSize).Complete();

            new X_ComputeResourcesJobs.ComputeResourcesJob()
            {
                TakenGrid = takenGrid_Resources,
                EntityNodes = WorldGenInfo.EntityNodes,
                ResourceClumpResources = WorldGenInfo.ResourceClumpResources,
                ResourceClumpResourceOffsets = WorldGenInfo.ResourceClumpOffsets,
                ResourceClumpResourceDirections = WorldGenInfo.ResourceClumpDirections,
                EntityWidth = WorldGenInfo.EntityWidth,
                EntityDepth = WorldGenInfo.EntityDepth,
                ResourceBiomes = WorldGenInfo.ResourceBiomes,
                BiomeCount = WorldGenInfo.BiomesCount,
                ResourceClumps = WorldGenInfo.ResourceClumps,
                ResourceDefinitions = WorldGenInfo.ResourceDefinitions,
                BiomeMultipliers = WorldGenInfo.BiomesMultipliers,
                ClumpResourceFootprints = WorldGenInfo.ClumpResourceFootprints,
                ResourceDatas = WorldGenInfo.ResourceDatas,
                SimplexNoise = X_Noise.NoiseHelperSimplexNoise,
                All = X_Noise.All,
                OctaveOffsets = X_Noise.NoiseHelperOctaveOffsets,
                Lookup2D = X_Noise.Lookup2D,
                EntityCount = WorldGenInfo.EntityWidthDepth,
                TerrainNodes = WorldGenInfo.TerrainNodes,
                HexDirectionsFlat = WorldGenInfo.HexDirectionsFlat,
                HexDirectionsFlatLength = WorldGenInfo.HexDirectionsFlatLength,
                HexDirectionsAllLength = WorldGenInfo.HexDirectionsAllLength,
                ResourceMapSeed = WorldGenInfo.ResourceMapSeed,
                ResourcesCount = WorldGenInfo.ResourcesCount,
                ResourceInfos = WorldGenInfo.ResourceInfos,
                ResourceFootprints = WorldGenInfo.ResourceFootprints,
                DebugIndex = -1,
            }.Schedule().Complete();

            takenGrid_Resources.Dispose();
            resources.Dispose();

            EndTest_DOTS();

            if (!externalTest && VerifyData)
            {
                for (int i = 0; i < WorldGenInfo.EntityWidthDepth; i++)
                {
                    var entityNode = EntityGraph.Get(i);
                    var xentityNode = WorldGenInfo.EntityNodes[i];

                    var clumpId = -1;
                    if (entityNode.Resource != null &&
                        entityNode.Resource.Details != null)
                    {
                        clumpId = entityNode.Resource.Details.ClumpId;
                    }

                    var xclumpId = -1;
                    if (xentityNode.HasResource)
                    {
                        var resourceIndex = WorldGenInfo.ResourceDatas[xentityNode.ResourceDataId].ResourceIndex;
                        if (resourceIndex >= 0)
                        {
                            xclumpId = WorldGenInfo.ResourceDefinitions[resourceIndex].ResourceDetails.ClumpId;
                        }
                    }

                    if (clumpId != xclumpId)
                    {
                        Debug.Log("[CLUMP] " + i + ": " + +clumpId + " != " + xclumpId);
                    }
                }
            }

            return true;
        }
    }
}