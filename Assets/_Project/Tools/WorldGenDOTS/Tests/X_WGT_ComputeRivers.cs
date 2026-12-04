using System.Linq;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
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
        /// <param name="externalTest"></param>
        /// <returns></returns>
        public bool ComputeRivers(bool externalTest = false)
        {
            if (!ComputeNoiseBasedLakes(true)) return false;

            InitializeTest("Compute Rivers");

            if (Generate_Managed)
            {
                //MANAGED
                StartTest_Managed();

                WorldGraph.ComputeRivers(WorldDefinition, TerrainGraph);

                EndTest_Managed();
            }

            //DOTS
            StartTest_DOTS();

            //todo instead of this, use a flood fill from WorldGenInfo.LakeDepthNodes since they've already been filtered
            var visited = new NativeParallelHashMap<int, byte>(WorldGenInfo.TerrainNodesLength, Allocator.TempJob);
            var lakeIds = new NativeList<int>(0, Allocator.TempJob);

            new X_ComputeRiversJobs.FindLakesJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                Lakes = WorldGenInfo.Lakes.AsParallelWriter(),
                Visited = visited.AsParallelWriter(),
                Biomes = WorldGenInfo.Biomes,
                LakeBorderNodes = WorldGenInfo.LakeBorderNodes.AsParallelWriter()
            }.Schedule(/*WorldGenInfo.TerrainNodesLength, ParallelForBatchSize*/).Complete();

            new X_ComputeRiversJobs.SortLakeIdsByIdJob()
            {
                Lakes = WorldGenInfo.Lakes,
                LakeIds = lakeIds,
            }.Schedule().Complete();

            new X_ComputeRiversJobs.GetLakeNodePathfindingCosts()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                Lakes = WorldGenInfo.Lakes,
                LakeBorderNodes = WorldGenInfo.LakeBorderNodes,
                LakeNodePathfindingCosts = WorldGenInfo.LakeNodePathfindingCosts,
                Biomes = WorldGenInfo.Biomes,
                RiverGenerationSettingsPathfindingCosts = WorldGenInfo.RiverGenerationSettingsPathfindingCosts,
                LakeIds = lakeIds,
            }.Schedule().Complete();

            //note: job creates river between each lake
            WorldGenInfo.Rivers.Capacity = (int)math.ceil(math.pow(WorldGenInfo.Lakes.Count(), 2));
            new X_ComputeRiversJobs.ComputeRiverCombinationsJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                Lakes = WorldGenInfo.Lakes,
                LakeBorderNodes = WorldGenInfo.LakeBorderNodes,
                LakeNodePathfindingCosts = WorldGenInfo.LakeNodePathfindingCosts,
                Rivers = WorldGenInfo.Rivers.AsParallelWriter(),
                LakeIds = lakeIds,
            }.Schedule(lakeIds, ParallelForBatchSize).Complete();

            var riverPathSum = new NativeArray<int>(1, Allocator.TempJob);
            new X_ComputeRiversJobs.FilterRiversJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                Biomes = WorldGenInfo.Biomes,
                Lakes = WorldGenInfo.Lakes,
                Rivers = WorldGenInfo.Rivers,
                LakeIds = lakeIds,
                RiverPathSum = riverPathSum,
            }.Schedule().Complete();

            WorldGenInfo.RiverPaths = new NativeParallelHashMap<int, int>(riverPathSum[0], Allocator.Persistent);

            var riversList = new NativeList<X_River>(Allocator.TempJob);
            new X_ComputeRiversJobs.SortRiversByLengthJob()
            {
                RiversList = riversList,
                Rivers = WorldGenInfo.Rivers
            }.Schedule().Complete();

            new X_ComputeRiversJobs.ComputeRiverPathsJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                Biomes = WorldGenInfo.Biomes,
                Rivers = WorldGenInfo.Rivers,
                RiverPaths = WorldGenInfo.RiverPaths,
                LakeNodePathfindingCosts = WorldGenInfo.RiverGenerationSettingsPathfindingCosts,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                RiversList = riversList,
            }.Schedule(riversList, ParallelForBatchSize).Complete();

            if (FixConsistency)
            {
                //update all xriver paths to river paths to verify next steps.
                //note: this assumes river and river path counts are the same
                var pathCountSum = 0;
                WorldGenInfo.RiverPaths.Dispose();
                WorldGenInfo.RiverPaths = new NativeParallelHashMap<int, int>(0, Allocator.Persistent);
                for (int i = 0; i < WorldGraph.Rivers.Count; i++)
                {
                    var river = WorldGraph.Rivers[i];
                    var riverIndex = new int2(river.SourceLakeId, river.LocalId);
                    var xriver = WorldGenInfo.Rivers[riverIndex];

                    xriver.SetRiverPathLength(river.Path.Count);
                    xriver.SetRiverPathStartIndex(pathCountSum);
                    xriver.SetSourceNode(TerrainGraph.GetIndex(river.SourceNode.Coordinates));
                    xriver.SetTargetNode(TerrainGraph.GetIndex(river.TargetNode.Coordinates));
                    WorldGenInfo.Rivers[riverIndex] = xriver;
                    for (int j = 0; j < river.Path.Count; j++)
                    {
                        var riverPathNode = river.Path[j];
                        var index = xriver.RiverPathStartIndex + j;
                        var riverPathNodeIndex = TerrainGraph.GetIndex(riverPathNode.Coordinates);
                        WorldGenInfo.RiverPaths.Add(index, riverPathNodeIndex);
                    }

                    pathCountSum += river.Path.Count;
                }
            }

            new X_ComputeRiversJobs.ApplyRiverSegmentsJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                Biomes = WorldGenInfo.Biomes,
                Rivers = WorldGenInfo.Rivers,
                RiverPaths = WorldGenInfo.RiverPaths,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                RiversList = riversList,
            }.Schedule().Complete();

            new X_ComputeRiversJobs.LowerLakeBordersJob()
            {
                TerrainNodes = WorldGenInfo.TerrainNodes,
                TerrainWidth = WorldGenInfo.TerrainWidth,
                TerrainDepth = WorldGenInfo.TerrainDepth,
                LakeBorderNodes = WorldGenInfo.LakeBorderNodes,
                Lakes = WorldGenInfo.Lakes,
                LakeIds = lakeIds,
            }.Schedule(/*WorldGenInfo.Lakes.Count(), ParallelForBatchSize*/).Complete();

            visited.Dispose();
            lakeIds.Dispose();
            riversList.Dispose();

            EndTest_DOTS();

            if (!externalTest && VerifyData)
            {
                var lakes = WorldGraph.Lakes;
                var lakeCount = lakes.Count();

                var xlakes = WorldGenInfo.Lakes.GetKeyArray(Allocator.Temp);
                var xlakeCount = xlakes.Length;

                //verify lake count
                if (lakeCount != xlakeCount)
                {
                    Debug.Log("[LKC] " + lakeCount + " != " + xlakeCount);
                }
                else
                {
                    for (int i = 0; i < lakeCount; i++)
                    {
                        var lake = lakes[i];
                        var xlakeId = lake.NodeId;
                        if (!WorldGenInfo.Lakes.TryGetValue(xlakeId, out var xlake))
                        {
                            Debug.Log("xlake for id " + lake.NodeId + " could not be found.");
                        }

                        var lakeBorderCount = lake.BorderNodes.Count();
                        var xlakeBorderCount = xlake.BorderCount;

                        //verify border counts
                        var borderCount = lakeBorderCount == xlakeBorderCount;
                        if (!borderCount)
                        {
                            Debug.Log("[LKBC] " + lakeBorderCount + " != " + xlakeBorderCount);
                        }
                        else
                        {
                            // Debug.Log("[LKBC] " + lakeBorderCount + " == " + xlakeBorderCount);

                            //verify nodes in border

                            for (int j = 0; j < xlake.BorderCount; j++)
                            {
                                var nodeId = WorldGenInfo.LakeBorderNodes[new int2(xlake.Id, j)];
                                if (!lake.BorderNodes.Any(a =>
                                        a.Coordinates.Equals(WorldGenInfo.TerrainNodes[nodeId].Coordinates)))
                                {
                                    Debug.Log("XLake has " + nodeId + " but standard lake does not.");
                                }
                            }
                        }
                    }
                }

                var rivers = WorldGraph.Rivers;
                var xriversHash = WorldGenInfo.Rivers;

                var riversCount = rivers.Count();
                var xriversCount = xriversHash.Count();

                var pathFindingCosts = WorldGraph.pathfindingCostsByLakeNode;
                var xpathFindingCosts = WorldGenInfo.LakeNodePathfindingCosts;

                var xpathfindingCosts = xpathFindingCosts.GetKeyValueArrays(Allocator.Temp);

                if (xpathfindingCosts.Length != pathFindingCosts.Count)
                {
                    Debug.Log("[PFCS] " + pathFindingCosts.Count + " != " + xpathfindingCosts.Length);
                }

                for (int i = 0; i < xpathfindingCosts.Length; i++)
                {
                    var nodeId = xpathfindingCosts.Keys[i];
                    var node = WorldGenInfo.TerrainNodes[nodeId];
                    var xpathfindingCost = xpathfindingCosts.Values[i];

                    var pathfindingCostKV =
                        pathFindingCosts.FirstOrDefault(a => a.Key.Coordinates.Equals(node.Coordinates));
                    var pathfindingCost = pathfindingCostKV.Value;

                    var equalPathfindingCost = math.abs(xpathfindingCost - pathfindingCost) < .001f;

                    if (!equalPathfindingCost)
                    {
                        Debug.Log("[PFC] " + nodeId + ": " + pathfindingCost + " != " + xpathfindingCost);
                    }
                    else
                    {
                        // Debug.Log("[PFC] " + nodeId + ": " + pathfindingCost + " == " + xpathfindingCost);
                    }
                }

                if (riversCount != xriversCount)
                {
                    Debug.Log("[RVC] " + riversCount + " != " + xriversCount);

                    // for (int i = 0; i < rivers.Count; i++)
                    // {
                    //     Debug.Log("MG : " + rivers[i].Id);
                    // }
                }
                else
                {
                    //check water level and elevation
                    //verify data
                    for (int i = 0; i < TerrainGraph.Count; i++)
                    {
                        var node = TerrainGraph.Get(i);
                        var xNode = WorldGenInfo.TerrainNodes[i];

                        //check elevation
                        var elevation = node.Elevation == xNode.Elevation;
                        if (!elevation)
                        {
                            var isSea = (xNode.Type == X_NodeType.Sea);
                            Debug.Log(i + " [ELE] (" + (node.Water + " | " + isSea) + " b: " + node.Biomes + ") " +
                                      node.Elevation + " != " + xNode.Elevation);
                        }

                        //check water level
                        var waterLevel = node.WaterLevel == xNode.WaterLevel;
                        if (!waterLevel)
                        {
                            Debug.Log(i + " [WLVL] (" + (xNode.Type == X_NodeType.Sea) + ") " +
                                      node.WaterLevel + " != " + xNode.WaterLevel);
                        }

                        //check node type
                        var nodeType = (int)node.Type == (int)xNode.Type;
                        if (!nodeType)
                        {
                            Debug.Log(i + " [TYP] " + node.Type + " != " + xNode.Type);
                        }

                        // if (!elevation ||
                        //     !waterLevel)
                        // {
                        //     break;
                        // }
                    }
                }

                var xrivers = xriversHash.GetValueArray(Allocator.Temp);
                xrivers.Sort(new X_SortRiversByLength_Descending());
                for (int i = 0; i < xrivers.Length - (xriversCount - riversCount); i++)
                {
                    if (!rivers.Any(a => a.SourceLakeId == xrivers[i].SourceLakeId &&
                                         a.LocalId == xrivers[i].LocalId))
                    {
                        Debug.Log("DOTS:  " + xrivers[i].LakeRiverId);
                    }
                    else
                    {
                        var river = rivers[i];

                        var xriver = xriversHash[new int2(river.SourceLakeId, river.LocalId)];
                        // Debug.Log("R: " + xriverId);

                        var riverLength = river.Length;
                        var xriverlength = xriver.Length;

                        var xriverSourceNode = WorldGenInfo.TerrainNodes[xriver.SourceNodeId];
                        var xriverTargetNode = WorldGenInfo.TerrainNodes[xriver.TargetNodeId];

                        if (river.SourceNode.Coordinates != xriverSourceNode.Coordinates)
                        {
                            Debug.Log("[RVS] " + river.SourceNode.Coordinates + " != " + xriverSourceNode.Coordinates);
                        }

                        if (river.TargetNode.Coordinates != xriverTargetNode.Coordinates)
                        {
                            Debug.Log("[RVT] " + river.TargetNode.Coordinates + " != " + xriverTargetNode.Coordinates);
                        }

                        if (riverLength != xriverlength)
                        {
                            Debug.Log("[RVL] " + riverLength + " != " + xriverlength);
                        }

                        var riverPathCount = river.Path != null ? river.Path.Count() : 0;
                        var xriverPathCount = xriver.RiverPathLength;

                        //verify border counts
                        var pathCount = riverPathCount == xriverPathCount;
                        if (!pathCount)
                        {
                            Debug.Log("[RVPC] " + river.Id + ": " + riverPathCount + " != " + xriverPathCount);
                        }
                        else
                        {
                            for (int j = 0; j < riverPathCount; j++)
                            {
                                var pathNode = river.Path[j];
                                var xpathNodeIndex = WorldGenInfo.RiverPaths[xriver.RiverPathStartIndex + j];
                                var xpathNode = WorldGenInfo.TerrainNodes[xpathNodeIndex];

                                if (pathNode.Coordinates != xpathNode.Coordinates)
                                {
                                    Debug.Log("[PTN] " + j + ": " + pathNode.Coordinates + " != " +
                                              xpathNode.Coordinates);
                                }
                            }
                        }
                    }
                }

                xrivers.Dispose();
                xlakes.Dispose();
            }

            if (DrawMap_DOTS)
            {
                var xrivers = WorldGenInfo.Rivers.GetValueArray(Allocator.Temp);
                for (int i = 0; i < xrivers.Length; i++)
                {
                    var xriver = xrivers[i];
                    for (int j = 0; j < xriver.RiverPathLength; j++)
                    {
                        var xpathNodeIndex = WorldGenInfo.RiverPaths[xriver.RiverPathStartIndex + j];
                        var xpathNode = WorldGenInfo.TerrainNodes[xpathNodeIndex];

                        if (j > 0)
                        {
                            var prevxPathNodeIndex =
                                WorldGenInfo.RiverPaths[xriver.RiverPathStartIndex + j - 1];
                            var prevxPathNodeWorld = WorldGenInfo.TerrainNodes[prevxPathNodeIndex].Coordinates.ToCenterPosition(true);
                            var xpathNodeWorld = xpathNode.Coordinates.ToCenterPosition(true);
                            Debug.DrawLine(prevxPathNodeWorld, xpathNodeWorld, Color.red, 10);
                        }
                    }
                }

                xrivers.Dispose();
            }

            if (DrawMap_Managed)
            {
                for (int i = 0; i < WorldGraph.Rivers.Count; i++)
                {
                    var river = WorldGraph.Rivers[i];
                    for (int j = 0; j < river.Path.Count; j++)
                    {
                        var pathNode = river.Path[j];
                        if (j > 0)
                        {
                            var prevPathNodeWorld = river.Path[j - 1].Coordinates.ToCenterPosition(true);
                            var pathNodeWorld = pathNode.Coordinates.ToCenterPosition(true);
                            Debug.DrawLine(prevPathNodeWorld, pathNodeWorld, Color.green, 10);
                        }
                    }
                }
            }

            return true;
        }
    }
}