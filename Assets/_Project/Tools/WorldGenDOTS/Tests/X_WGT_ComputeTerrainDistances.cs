using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft.WorldGeneration_4_0;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Tests
{
    public partial class X_WorldGenTests
    {
        /// <summary>
        /// 
        /// </summary>
        public bool ComputeTerrainDistances(bool externalTest = false)
        {
            //start with previous steps
            if (!ComputeTerrainTypes(true)) return false;
            InitializeTest("Compute Terrain Distances");

            if (Generate_Managed)
            {
                //MANAGED
                StartTest_Managed();

                WorldGraph.ComputeTerrainDistances(WorldDefinition, TerrainGraph);

                EndTest_Managed();
            }

            //DOTS
            StartTest_DOTS();

            //find outlines
            new X_ComputeTerrainDistanceJobs.GetWaterSeaNeighborOutlineJob()
            {
                WaterNeighbors = WorldGenInfo.WaterNeighbors.AsParallelWriter(),
                SeaNeighbors = WorldGenInfo.SeaNeighbors.AsParallelWriter(),
                TerrainNodes = WorldGenInfo.TerrainNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
            }.Schedule(WorldGenInfo.TerrainNodesLength, ParallelForBatchSize).Complete();

            //determine distance values for sea and water
            new X_ComputeTerrainDistanceJobs.SetTerrainNodeDistancesFill_SeaWater()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                MaxValues = WorldGenInfo.MaxDistanceValues,
                MaxValuesOneOver = WorldGenInfo.MaxDistanceValuesOneOver,
                SeaNeighbors = WorldGenInfo.SeaNeighbors,
                WaterNeighbors = WorldGenInfo.WaterNeighbors,
            }.Schedule().Complete();

            for (int biomeIndex = 0; biomeIndex < WorldGenInfo.BiomesCount; biomeIndex++)
            {
                var biomeNeighbors =
                    new NativeParallelHashMap<int, byte>(WorldGenInfo.TerrainNodesLength, Allocator.TempJob);
                new X_ComputeTerrainDistanceJobs.GetBiomeNeighborOutlineJob()
                {
                    BiomeIndex = biomeIndex,
                    BiomeNeighbors = biomeNeighbors.AsParallelWriter(),
                    TerrainNodes = WorldGenInfo.TerrainNodes,
                    TerrainWidth = WorldGenInfo.TerrainWidth,
                    TerrainDepth = WorldGenInfo.TerrainDepth,
                    BiomeCount = WorldGenInfo.BiomesCount,
                    TerrainNodeDistancesToDifferentBiomes = WorldGenInfo.TerrainNodeDistancesToDifferentBiomes,
                }.Schedule(WorldGenInfo.TerrainNodesLength, ParallelForBatchSize).Complete();

                //determine distance values for and biomes
                new X_ComputeTerrainDistanceJobs.SetTerrainNodeDistancesFill_Biomes()
                {
                    BiomeIndex = biomeIndex,
                    TerrainNodes = WorldGenInfo.TerrainNodes,
                    TerrainWidth = WorldGenInfo.TerrainWidth,
                    TerrainDepth = WorldGenInfo.TerrainDepth,
                    BiomeNeighbors = biomeNeighbors,
                    TerrainNodeDistancesToDifferentBiomes = WorldGenInfo.TerrainNodeDistancesToDifferentBiomes,
                    BiomeCount = WorldGenInfo.BiomesCount,
                }.Schedule().Complete();

                biomeNeighbors.Dispose();
            }

            //determine max values for each node
            new X_ComputeTerrainDistanceJobs.FindMaxValueFromMinDistanceToDifferentBiomes()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                MaxValues = WorldGenInfo.MaxDistanceValues,
                MaxValuesOneOver = WorldGenInfo.MaxDistanceValuesOneOver,
            }.Schedule().Complete();

            new X_ComputeTerrainDistanceJobs.SetTerrainNodeDistanceRelativeJob()
            {
                MaxValuesOneOver = WorldGenInfo.MaxDistanceValuesOneOver,
                TerrainNodes = WorldGenInfo.TerrainNodes,
                Biomes = WorldGenInfo.Biomes,
                TerrainNodeBiomeMultipliers = WorldGenInfo.BiomesMultipliers,
                TerrainNodeDistancesToDifferentBiomes = WorldGenInfo.TerrainNodeDistancesToDifferentBiomes,
                BiomeCount = WorldGenInfo.BiomesCount,
            }.Schedule(WorldGenInfo.TerrainNodesLength, ParallelForBatchSize).Complete();

            EndTest_DOTS();

            //not testing anymore
            if (!externalTest)
            {
                CompleteTest();
            }

            if (!externalTest && VerifyData)
            {
                //verify data
                for (int nodeIndex = 0; nodeIndex < TerrainGraph.Count; nodeIndex++)
                {
                    var node = TerrainGraph.Get(nodeIndex);
                    var xNode = WorldGenInfo.TerrainNodes[nodeIndex];

                    //check biomes
                    var biomes = (int)node.Biomes == xNode.Biomes;
                    if (!biomes)
                    {
                        Debug.Log("[BIOME] " + node.Biomes + " != " + xNode.Biomes);
                    }

                    //check dist to sea
                    var distToSea = node.DistanceToSea == xNode.DistanceToSea;
                    if (!distToSea)
                    {
                        Debug.Log("[DTS] " + node.DistanceToSea + " != " + xNode.DistanceToSea);
                    }

                    //check dist to sea relative
                    var distToSeaRelative = math.abs(node.DistanceToSeaRelative - xNode.DistanceToSeaRelative) < .001f;
                    if (!distToSeaRelative)
                    {
                        Debug.Log("[DTSR] " + node.DistanceToSeaRelative + " != " + xNode.DistanceToSeaRelative);
                    }

                    //check dist to water
                    var distToWater = node.DistanceToWater == xNode.DistanceToWater;
                    if (!distToWater)
                    {
                        Debug.Log("[DTW] " + node.DistanceToWater + " != " + xNode.DistanceToWater);
                    }

                    //check dist to water relative
                    var distToWaterRelative =
                        math.abs(node.DistanceToWaterRelative - xNode.DistanceToWaterRelative) < .001f;
                    if (!distToWaterRelative)
                    {
                        Debug.Log("[DTWR] " + node.DistanceToWaterRelative + " != " + xNode.DistanceToWaterRelative);
                    }

                    //check dist to different biomes
                    var distToDiffBiomes = node.DistanceToDifferentBiomes == xNode.DistanceToDifferentBiomes;
                    if (!distToDiffBiomes)
                    {
                        Debug.Log("[DTDB] " + node.DistanceToDifferentBiomes + " != " + xNode.DistanceToDifferentBiomes);
                    }

                    var distToDiffBiomesRelative = true;
                    //ignore if nan (note: this is a problem, isn't it?)
                    if (!double.IsNaN(node.DistanceToDifferentBiomesRelative))
                    {
                        //check dist to different biomes
                        distToDiffBiomesRelative =
                            math.abs(node.DistanceToDifferentBiomesRelative - xNode.DistanceToDifferentBiomesRelative) <
                            .001f;
                        if (!distToDiffBiomesRelative)
                        {
                            Debug.Log("[DTDBR] " + node.DistanceToDifferentBiomesRelative + " != " + xNode.DistanceToDifferentBiomesRelative);
                        }
                    }

                    //check distances to different biomes
                    for (int biomeIndex = 0; biomeIndex < WorldGenInfo.BiomesCount; biomeIndex++)
                    {
                        var nodeDistDiffBiome = node.DistancesToBiomes[biomeIndex];
                        var nodeBiomeIndex = (nodeIndex * WorldGenInfo.BiomesCount) + biomeIndex;

                        //check distances to different biomes
                        var xNodeDiffBiome =
                            WorldGenInfo.TerrainNodeDistancesToDifferentBiomes[nodeBiomeIndex];
                        var distToBiome = nodeDistDiffBiome == xNodeDiffBiome;
                        if (!distToBiome && biomeIndex == 0)
                        {
                            Debug.Log("[DTB (" + nodeIndex + ", " + biomeIndex + ")] " + nodeDistDiffBiome + " != " + xNodeDiffBiome);
                        }

                        //check biome multipliers
                        var nodeBiomeMultiplier = node.BiomesMultipliers[biomeIndex];
                        var xnodeBiomeMultiplier = WorldGenInfo.BiomesMultipliers[nodeBiomeIndex];
                        var biomeMultiplier = math.abs(nodeBiomeMultiplier - xnodeBiomeMultiplier) < .001f;
                        if (!biomeMultiplier)
                        {
                            Debug.Log("[BM] " + nodeBiomeMultiplier + " != " + xnodeBiomeMultiplier);
                        }
                    }

                    if (!biomes ||
                        !distToSea ||
                        !distToSeaRelative ||
                        !distToWater ||
                        !distToWaterRelative ||
                        !distToDiffBiomes ||
                        !distToDiffBiomesRelative)
                    {
                        break;
                    }

                    // Debug.Assert(biomes, "[BIOME] " + node.Biomes + " != " + xNode.Biomes);
                    // Debug.Assert(distToSea, "[DTS] " + node.DistanceToSea + " != " + xNode.DistanceToSea);
                    // Debug.Assert(distToSeaRelative, "[DTSR] " + node.DistanceToSeaRelative + " != " + xNode.DistanceToSeaRelative);
                    // Debug.Assert(distToWater, "[DTW] " + node.DistanceToWater + " != " + xNode.DistanceToWater);
                    // Debug.Assert(distToWaterRelative, "[DTWR] " + node.DistanceToWaterRelative + " != " + xNode.DistanceToWaterRelative);
                    // Debug.Assert(distToDiffBiomes, "[DTDB] " + node.DistanceToDifferentBiomes + " != " + xNode.DistanceToDifferentBiomes);
                    // Debug.Assert(distToDiffBiomesRelative, "[DTDBR] " + node.DistanceToDifferentBiomesRelative + " != " + xNode.DistanceToDifferentBiomesRelative);
                }
            }

            return true;
        }
    }
}