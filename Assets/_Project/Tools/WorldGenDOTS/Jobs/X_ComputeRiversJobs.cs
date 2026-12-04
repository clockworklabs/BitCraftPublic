using System.Collections.Generic;
using BitCraft._Project.Tools.WorldGenDOTS.Data.AnimationCurve;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Pathfinding;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_ComputeRiversJobs
    {
        /// <summary>
        /// note: shared visited so can't parallelize
        /// </summary>
        [BurstCompile]
        public struct FindLakesJob : IJob//ParallelFor
        {
            [ReadOnly] public NativeArray<X_TerrainNode> TerrainNodes;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, byte>.ParallelWriter Visited;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, X_Lake>.ParallelWriter Lakes;

            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int2, int>.ParallelWriter LakeBorderNodes;

            public int TerrainWidth;
            public int TerrainDepth;

            public void Execute()
            {
                for (int i = 0; i < TerrainNodes.Length; i++)
                {
                    Execute(i);
                }
            }

            public void Execute(int nodeIndex)
            {
                if (!ValidNode(nodeIndex, out var minLakeCircumference)) return;

                var lake = new X_Lake();
                lake.SetId(nodeIndex);
                lake.SetMinCircumference(minLakeCircumference);

                LakeBorderNodes.TryAdd(new int2(lake.Id, 0), nodeIndex);

                var open = new NativeQueue<int>(Allocator.Temp);
                open.Enqueue(nodeIndex);

                var openCount = 1;
                var lakeBorderCount = 1;

                while (openCount > 0)
                {
                    openCount--;
                    var oNodeIndex = open.Dequeue();

                    //flood fill neighbors
                    for (var j = 0; j < 6; j++)
                    {
                        //make sure neighbor exists
                        if (!X_HexCoordinates.GetNeighbor_Immediate(oNodeIndex, j, TerrainNodes, TerrainWidth,
                                TerrainDepth, out var neighborIndex))
                        {
                            continue;
                        }

                        //ignore if not valid for border
                        if (!ValidNode(neighborIndex, out var minLakeCircumferenceN)) continue;

                        LakeBorderNodes.TryAdd(new int2(lake.Id, lakeBorderCount), neighborIndex);
                        lakeBorderCount++;

                        lake.SetMinCircumference(math.min(lake.MinCircumference,
                            minLakeCircumferenceN));

                        open.Enqueue(neighborIndex);
                        openCount++;
                    }
                }

                open.Dispose();

                //don't add if border count is less than min circ
                if (lakeBorderCount >= lake.MinCircumference)
                {
                    lake.SetBorderCount(lakeBorderCount);
                    //add lake
                    Lakes.TryAdd(nodeIndex, lake);
                }
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="nodeIndex"></param>
            /// <param name="minLakeCircumference"></param>
            /// <returns></returns>
            private bool ValidNode(int nodeIndex, out int minLakeCircumference)
            {
                minLakeCircumference = int.MaxValue;
                if (!Visited.TryAdd(nodeIndex, 0)) return false;

                var node = TerrainNodes[nodeIndex];
                var biome = Biomes[(int)node.Biomes];
                var riverGenerationSettings = biome.RiverGenerationSettings;

                if (riverGenerationSettings.IsNull ||
                    !IsLakeBorder(nodeIndex, node)) return false;

                minLakeCircumference = riverGenerationSettings.MinLakeCircumference;
                return true;
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="index"></param>
            /// <param name="node"></param>
            /// <returns></returns>
            private bool IsLakeBorder(int index, X_TerrainNode node)
            {
                // Whenever we decide what to do with existing lakes, this should become NodeType.Lake
                if (node.LakeDepth == 0)
                {
                    return false;
                }

                //look at each neighbor and check if it doesn't have a lake depth.
                for (var j = 0; j < 6; j++)
                {
                    //make sure neighbor exists
                    if (!X_HexCoordinates.GetNeighbor_Immediate(index, j, TerrainNodes, TerrainWidth,
                            TerrainDepth, out var neighborIndex))
                    {
                        continue;
                    }

                    //not lake
                    var neighbor = TerrainNodes[neighborIndex];
                    if (neighbor.LakeDepth == 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct GetLakeNodePathfindingCosts : IJob
        {
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, float> LakeNodePathfindingCosts;
            [ReadOnly] public NativeParallelHashMap<int2, int> LakeBorderNodes;
            [ReadOnly] public NativeArray<X_TerrainNode> TerrainNodes;
            public int TerrainWidth;
            public int TerrainDepth;
            [ReadOnly] public NativeParallelHashMap<int, X_Lake> Lakes;
            [ReadOnly] public NativeList<int> LakeIds;

            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;

            [ReadOnly]
            public NativeList<X_PathfindingCostByElevationDifferenceRange> RiverGenerationSettingsPathfindingCosts;

            public void Execute()
            {
                for (int i = 0; i < LakeIds.Length; i++)
                {
                    Execute(i);
                }
            }

            private void Execute(int i)
            {
                var lakeId = LakeIds[i];
                var lake = Lakes[lakeId];

                for (int bi = 0; bi < lake.BorderCount; bi++)
                {
                    //get node
                    var nodeId = LakeBorderNodes[new int2(lake.Id, bi)];
                    var node = TerrainNodes[nodeId];
                    var biome = Biomes[(int)node.Biomes];
                    var riverGenerationSettings = biome.RiverGenerationSettings;

                    //look at each neighbor and get elevation difference and check against existing and river gen pathfinding costs
                    for (var j = 0; j < 6; j++)
                    {
                        //make sure neighbor exists
                        if (!X_HexCoordinates.GetNeighbor_Immediate(nodeId, j, TerrainNodes, TerrainWidth,
                                TerrainDepth, out var neighborIndex))
                        {
                            continue;
                        }

                        var neighbor = TerrainNodes[neighborIndex];

                        //ignore water
                        if (neighbor.Type != X_NodeType.Land)
                        {
                            continue;
                        }

                        var elevationDifference = neighbor.Elevation - node.Elevation;

                        //get river gen pathfinding cost
                        var pathfindingCosts = math.max(1f,
                            X_RiverGenerationUtilities.GetPathfindingCosts(RiverGenerationSettingsPathfindingCosts,
                                elevationDifference, riverGenerationSettings.PathfindingCostsStartIndex,
                                riverGenerationSettings.PathfindingCostsLength));

                        //add or update pathfinding cost
                        //note: would need to rework this to parallelize
                        if (LakeNodePathfindingCosts.TryGetValue(nodeId, out var existingCost))
                        {
                            pathfindingCosts = math.min(pathfindingCosts, existingCost);
                            LakeNodePathfindingCosts[nodeId] = pathfindingCosts;
                        }
                        else
                        {
                            LakeNodePathfindingCosts.Add(nodeId, pathfindingCosts);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct ComputeRiverCombinationsJob : IJobParallelForDefer
        {
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, float> LakeNodePathfindingCosts;
            [ReadOnly] public NativeParallelHashMap<int2, int> LakeBorderNodes;
            [ReadOnly] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeParallelHashMap<int, X_Lake> Lakes;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int2, X_River>.ParallelWriter Rivers;
            [ReadOnly] public NativeList<int> LakeIds;
            public void Execute()
            {
                for (int i = 0; i < LakeIds.Length; i++)
                {
                    Execute(i);
                }
            }

            public void Execute(int i)
            {
                var riverId = 0;

                //get lake i
                var lakeIdi = LakeIds[i];
                var lakei = Lakes[lakeIdi];

                for (var j = i + 1; j < LakeIds.Length; j++)
                {
                    var lowestCosts = float.MaxValue;

                    //get lake j
                    var lakeIdj = LakeIds[j];
                    var lakej = Lakes[lakeIdj];

                    var river = new X_River(riverId, lakeIdi, lakeIdj, int.MaxValue);

                    for (var bI = 0; bI < lakei.BorderCount; bI++)
                    {
                        var borderNodeIdI = LakeBorderNodes[new int2(lakei.Id, bI)];
                        for (var bJ = 0; bJ < lakej.BorderCount; bJ++)
                        {
                            var borderNodeIdJ = LakeBorderNodes[new int2(lakej.Id, bJ)];
                            GetLowestCost(borderNodeIdI, borderNodeIdJ, ref river, ref lowestCosts);
                        }
                    }

                    //add river
                    Rivers.TryAdd(new int2(river.SourceLakeId, riverId), river);
                    riverId++;
                }
            }


            /// <summary>
            /// Determine if distance between two nodes is lower than existing river length.
            /// </summary>
            /// <param name="sourceLakeNodeId"></param>
            /// <param name="targetLakeNodeId"></param>
            /// <param name="river"></param>
            /// <param name="lowestCosts"></param>
            private void GetLowestCost(int sourceLakeNodeId, int targetLakeNodeId, ref X_River river,
                ref float lowestCosts)
            {
                if (!LakeNodePathfindingCosts.TryGetValue(sourceLakeNodeId, out var sourcePathfindingCosts) ||
                    !LakeNodePathfindingCosts.TryGetValue(targetLakeNodeId, out var targetPathfindingCosts))
                {
                    return;
                }

                var sourceLakeNode = TerrainNodes[sourceLakeNodeId];
                var targetNode = TerrainNodes[targetLakeNodeId];

                var distance = sourceLakeNode.Coordinates.DistanceTo(targetNode.Coordinates);
                var totalCosts = sourcePathfindingCosts + targetPathfindingCosts + distance;

                if (totalCosts >= lowestCosts)
                {
                    return;
                }

                lowestCosts = totalCosts;
                river.SetSourceNode(sourceLakeNodeId);
                river.SetTargetNode(targetLakeNodeId);
                river.SetLength(distance);
            }
        }

        [BurstCompile]
        public struct FilterRiversJob : IJob
        {
            [ReadOnly] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;
            [ReadOnly] public NativeParallelHashMap<int, X_Lake> Lakes;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int2, X_River> Rivers;
            [ReadOnly] public NativeList<int> LakeIds;
            [NativeDisableParallelForRestriction] public NativeArray<int> RiverPathSum;

            public void Execute()
            {
                var lakeCount = Lakes.Count();
                var hierarchy = new NativeHashMap<int, int>(lakeCount, Allocator.Temp);

                for (int i = 0; i < lakeCount; i++)
                {
                    var lakeId = LakeIds[i];
                    hierarchy.Add(lakeId, lakeId);
                }

                var riversArray = Rivers.GetValueArray(Allocator.Temp);
                riversArray.Sort(new X_SortRiversByLength_Descending());
                var riverPathSum = 0;

                //Using Kruskal's algorithm for calculating a minimum-spanning-tree
                for (var i = riversArray.Length - 1; i >= 0; i--)
                {
                    var river = riversArray[i];
                    var sourceRoot = FindHierarchyRoot(hierarchy, river.SourceLakeId);
                    var targetRoot = FindHierarchyRoot(hierarchy, river.TargetLakeId);

                    if (sourceRoot == targetRoot)
                    {
                        Rivers.Remove(river.LakeRiverId);
                        continue;
                    }

                    //update in hierarchy
                    hierarchy[sourceRoot] = targetRoot;

                    //set river path node limit
                    var sourceNode = TerrainNodes[river.SourceNodeId];
                    var targetNode = TerrainNodes[river.TargetNodeId];

                    var sourceNodeBiome = Biomes[(int)sourceNode.Biomes];
                    var targetNodeBiome = Biomes[(int)targetNode.Biomes];

                    var nodeLimit = math.max(sourceNodeBiome.RiverGenerationSettings.PathfindingNodeLimit,
                        targetNodeBiome.RiverGenerationSettings.PathfindingNodeLimit);

                    river.SetPathNodeLimit(nodeLimit);
                    river.SetRiverPathStartIndex(riverPathSum);
                    Rivers[river.LakeRiverId] = river;

                    riverPathSum += nodeLimit;
                }

                RiverPathSum[0] = riverPathSum;

                riversArray.Dispose();
                hierarchy.Dispose();
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="hierarchy"></param>
            /// <param name="lakeIndex"></param>
            /// <returns></returns>
            private int FindHierarchyRoot(NativeHashMap<int, int> hierarchy, int lakeIndex)
            {
                while (lakeIndex != hierarchy[lakeIndex])
                {
                    lakeIndex = hierarchy[lakeIndex];
                }

                return lakeIndex;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct ComputeRiverPathsJob : IJobParallelForDefer
        {
            [ReadOnly] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int2, X_River> Rivers;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, int> RiverPaths;
            [ReadOnly] public NativeList<X_PathfindingCostByElevationDifferenceRange> LakeNodePathfindingCosts;

            public int TerrainWidth;
            public int TerrainDepth;

            [ReadOnly] public NativeList<X_River> RiversList;
            public void Execute()
            {
                for (var i = RiversList.Length - 1; i >= 0; i--)
                {
                    Execute(i);
                }
            }

            public void Execute(int i)
            {
                var river = RiversList[i];
                var nodeLimit = river.PathNodeLimit;

                //find path
                if (ShortestPathToTarget(river.SourceNodeId, river.TargetNodeId, nodeLimit,
                        out var path, false))
                {
                    var length = path.Length;
                    river.SetRiverPathLength(length);
                    Rivers[river.LakeRiverId] = river;

                    for (int j = 0; j < length; j++)
                    {
                        var index = river.RiverPathStartIndex + j;
                        if (!RiverPaths.TryAdd(index, path[j]))
                        {
                            RiverPaths[index] = path[j];
                        }
                    }
                }
                else
                {
                    Rivers.Remove(river.LakeRiverId);
                }

                path.Dispose();
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="sourceNodeIndex"></param>
            /// <param name="targetNodeIndex"></param>
            /// <param name="nodeLimit"></param>
            /// <param name="path"></param>
            /// <param name="returnPathToClosest"></param>
            /// <returns></returns>
            private bool ShortestPathToTarget(int sourceNodeIndex, int targetNodeIndex, int nodeLimit,
                out NativeArray<int> path,
                bool returnPathToClosest = true)
            {
                var sourceNode = TerrainNodes[sourceNodeIndex];
                var targetNode = TerrainNodes[targetNodeIndex];
                var closedDict = X_Pathfinder.Walk(sourceNodeIndex, targetNodeIndex, TerrainNodes, nodeLimit,
                    TerrainWidth, TerrainDepth, Biomes, LakeNodePathfindingCosts);

                //walk from source to target
                var targetPNode = new X_PathNode(X_Pathfinder.GetHScore(sourceNode, targetNode), sourceNodeIndex);
                if (!closedDict.ContainsKey(targetNodeIndex))
                {
                    if (returnPathToClosest)
                    {
                        var minGScore = float.MaxValue;
                        var nodePathValues = closedDict.GetValueArray(Allocator.Temp);

                        for (int i = 0; i < nodePathValues.Length; i++)
                        {
                            var node = nodePathValues[i];
                            var equal = math.abs(node.HScore - targetPNode.HScore) <
                                        .001f; //Mathf.Approximately(node.HScore, targetPNode.HScore);
                            if (node.HScore < targetPNode.HScore || equal)
                            {
                                if (equal)
                                {
                                    if (node.GScore < minGScore)
                                    {
                                        targetPNode = node;
                                        minGScore = targetPNode.GScore;
                                    }
                                }
                                else
                                {
                                    targetPNode = node;
                                    minGScore = targetPNode.GScore;
                                }
                            }
                        }

                        nodePathValues.Dispose();
                    }
                    else
                    {
                        path = new NativeArray<int>(0, Allocator.Temp);
                        return false;
                    }
                }
                else
                {
                    targetPNode = closedDict[targetNodeIndex];
                }

                path = X_Pathfinder.PathToNode(sourceNodeIndex, targetPNode, closedDict);
                // Debug.Log("DOTS path count " + path.Length);

                return true;
                // return path.Length > 1;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct ApplyRiverSegmentsJob : IJob
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;
            [ReadOnly] public NativeParallelHashMap<int2, X_River> Rivers;
            [ReadOnly] public NativeParallelHashMap<int, int> RiverPaths;

            public int TerrainWidth;
            public int TerrainDepth;

            [ReadOnly] public NativeList<X_River> RiversList;
            public void Execute()
            {
                for (int i = 0; i < RiversList.Length; i++)
                {
                    var river = RiversList[i];

                    //note: river could have been removed in path job
                    //important: rivers list does not have the most up-to-date river data
                    if (!Rivers.TryGetValue(river.LakeRiverId, out river)) continue;

                    ComputeElevationAndWaterLevel(river,
                        out var addedNodes,
                        out NativeParallelHashMap<int, short> riverPathNodeElevations,
                        out NativeParallelHashMap<int, short> riverPathNodeWaterLevels);
                    ApplyElevationAndWaterLevel(river, addedNodes, riverPathNodeElevations, riverPathNodeWaterLevels);
                    SetSurroundingWaterLevel(river);

                    addedNodes.Dispose();
                    riverPathNodeElevations.Dispose();
                    riverPathNodeWaterLevels.Dispose();
                }
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="river"></param>
            /// <param name="addedNodes"></param>
            /// <param name="riverPathNodeElevations"></param>
            /// <param name="riverPathNodeWaterLevels"></param>
            private void ComputeElevationAndWaterLevel(X_River river, out NativeList<int> addedNodes,
                out NativeParallelHashMap<int, short> riverPathNodeElevations, out NativeParallelHashMap<int, short> riverPathNodeWaterLevels)
            {
                addedNodes = new NativeList<int>(river.RiverPathLength, Allocator.Temp);
                riverPathNodeElevations = new NativeParallelHashMap<int, short>(river.RiverPathLength, Allocator.Temp);
                riverPathNodeWaterLevels = new NativeParallelHashMap<int, short>(river.RiverPathLength, Allocator.Temp);

                if (river.RiverPathLength <= 2) return;

                for (int i = 1; i < river.RiverPathLength - 1; i++)
                {
                    //get node
                    var index = river.RiverPathStartIndex + i;
                    if (!RiverPaths.TryGetValue(index, out var pathNodeIndex)) break;
                    // var pathNodeIndex = RiverPaths[index];
                    var pathNode = TerrainNodes[pathNodeIndex];

                    //get river generation settings
                    var biome = Biomes[(int)pathNode.Biomes];
                    var riverGenerationSettings = biome.RiverGenerationSettings;

                    //get path t-value
                    var radius = riverGenerationSettings.Radius;
                    var pathT = i / (float)(river.RiverPathLength - 2);

                    //get source and target nodes
                    var riverSourceNode = TerrainNodes[river.SourceNodeId];
                    var riverTargetNode = TerrainNodes[river.TargetNodeId];

                    //get lerped value of elevation and water level between source and target
                    var linearElevation = math.lerp(riverSourceNode.Elevation, riverTargetNode.Elevation, pathT);
                    var linearWaterLevel = math.lerp(riverSourceNode.WaterLevel, riverTargetNode.WaterLevel, pathT);
                    var surfaceElevation = float.MaxValue;

                    var ring1 = X_HexCoordinates.Ring(pathNode.Coordinates, radius + 1);
                    // Nodes around river affect surface elevation
                    for (int j = 0; j < ring1.Length; j++)
                    {
                        var hexCoordinates = ring1[j];

                        //ignore if doesn't exist
                        var nodeIndex = X_HexCoordinates.GetIndex(hexCoordinates, TerrainWidth, TerrainDepth);
                        if (nodeIndex == -1)
                        {
                            continue;
                        }

                        //ignore if not land
                        var node = TerrainNodes[nodeIndex];
                        if (node.Type != X_NodeType.Land)
                        {
                            continue;
                        }

                        surfaceElevation = math.min(surfaceElevation, node.Elevation);
                    }
                    ring1.Dispose();

                    // Compute water level and elevation for all river nodes
                    for (var j = radius; j >= 0; j--)
                    {
                        var curveT = 1f - j / (float)radius;
                        var depthCurve = riverGenerationSettings.DepthCurve;
                        var depthFromCurve = depthCurve.Evaluate(curveT);

                        var ringJ = X_HexCoordinates.Ring(pathNode.Coordinates, j);
                        for (int k = 0; k < ringJ.Length; k++)
                        {
                            var hexCoordinates = ringJ[k];

                            //get node index in ring
                            var nodeIndex = X_HexCoordinates.GetIndex(hexCoordinates, TerrainWidth, TerrainDepth);
                            if (nodeIndex == -1)
                            {
                                continue;
                            }

                            //ignore if not land
                            var node = TerrainNodes[nodeIndex];
                            if (node.Type != X_NodeType.Land)
                            {
                                continue;
                            }

                            //update elevation
                            var addedElevation = AddOrUpdateElevation(riverPathNodeElevations, nodeIndex,
                                linearElevation, surfaceElevation, depthFromCurve, riverGenerationSettings.Erosion);

                            //update water level
                            var addedWaterLevel = AddOrUpdateWaterLevel(riverPathNodeWaterLevels, nodeIndex,
                                linearWaterLevel, surfaceElevation, riverGenerationSettings.Erosion);

                            if (addedElevation || addedWaterLevel)
                            {
                                addedNodes.Add(nodeIndex);
                            }
                        }

                        ringJ.Dispose();
                    }
                }
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="riverPathNodeElevations"></param>
            /// <param name="nodeIndex"></param>
            /// <param name="linearElevation"></param>
            /// <param name="surfaceElevation"></param>
            /// <param name="depthFromCurve"></param>
            /// <param name="erosion"></param>
            /// <returns></returns>
            public bool AddOrUpdateElevation(NativeParallelHashMap<int, short> riverPathNodeElevations,
                 int nodeIndex, float linearElevation, float surfaceElevation, float depthFromCurve, float erosion)
            {
                var elevationF = math.lerp(surfaceElevation, linearElevation, erosion);
                elevationF = math.min(elevationF, surfaceElevation);
                elevationF += depthFromCurve;
                elevationF = math.round(elevationF);
                var elevation = (short)elevationF;

                if (riverPathNodeElevations.TryGetValue(nodeIndex, out var existingElevation))
                {
                    riverPathNodeElevations[nodeIndex] = elevation < existingElevation ? elevation : existingElevation;
                    return false;
                }

                //return true if add new 
                riverPathNodeElevations.Add(nodeIndex, elevation);
                return true;
            }

            /// <summary>
            ///  
            /// </summary>
            /// <param name="riverPathNodeWaterLevels"></param>
            /// <param name="nodeIndex"></param>
            /// <param name="linearWaterLevel"></param>
            /// <param name="surfaceElevation"></param>
            /// <param name="erosion"></param>
            /// <returns></returns>
            public bool AddOrUpdateWaterLevel(NativeParallelHashMap<int, short> riverPathNodeWaterLevels,
                int nodeIndex, float linearWaterLevel, float surfaceElevation, float erosion)
            {
                var waterLevelF = math.lerp(surfaceElevation, linearWaterLevel, erosion);
                waterLevelF = math.min(waterLevelF, surfaceElevation);
                waterLevelF = math.round(waterLevelF);
                var waterLevel = (short)waterLevelF;
                var riverNodeIndex = nodeIndex;
                if (riverPathNodeWaterLevels.TryGetValue(riverNodeIndex, out var existingWaterLevel))
                {
                    riverPathNodeWaterLevels[riverNodeIndex] =
                        waterLevel > existingWaterLevel ? waterLevel : existingWaterLevel;
                    return false;
                }

                //return true if add new
                riverPathNodeWaterLevels.Add(riverNodeIndex, waterLevel);
                return true;
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="river"></param>
            /// <param name="addedNodes"></param>
            /// <param name="riverPathNodeElevations"></param>
            /// <param name="riverPathNodeWaterLevels"></param>
            public void ApplyElevationAndWaterLevel(X_River river, NativeList<int> addedNodes,
                NativeParallelHashMap<int, short> riverPathNodeElevations,
                NativeParallelHashMap<int, short> riverPathNodeWaterLevels)
            {
                for (int i = 0; i < addedNodes.Length; i++)
                {
                    var nodeIndex = addedNodes[i];
                    var node = TerrainNodes[nodeIndex];
                    var riverNodeIndex = nodeIndex;
                    if (riverPathNodeElevations.TryGetValue(riverNodeIndex, out var elevation))
                    {
                        node.Elevation = elevation;
                    }

                    if (riverPathNodeWaterLevels.TryGetValue(riverNodeIndex, out var waterLevel))
                    {
                        node.WaterLevel = waterLevel;
                    }

                    node.Type = X_NodeType.River;
                    TerrainNodes[nodeIndex] = node;
                }
            }

            //Water shader requires the WaterLevel of neighbors to be equal or a seam will be visible (an artifact due to how water shader renders columns of water)
            void SetSurroundingWaterLevel(X_River river)
            {
                if (river.RiverPathLength <= 2) return;

                for (var i = 1; i < river.RiverPathLength - 1; i++)
                {
                    //get node
                    var index = river.RiverPathStartIndex + i;
                    if (!RiverPaths.TryGetValue(index, out var pathNodeIndex)) break;
                    // var pathNodeIndex = RiverPaths[index];
                    var pathNode = TerrainNodes[pathNodeIndex];
                    var waterLevel = pathNode.WaterLevel;

                    //get river gen settings
                    var biome = Biomes[(int)pathNode.Biomes];
                    var riverGenSettings = biome.RiverGenerationSettings;
                    var radius = riverGenSettings.Radius;

                    var ring = X_HexCoordinates.Ring(pathNode.Coordinates, radius + 1);
                    for (int j = 0; j < ring.Length; j++)
                    {
                        var hexCoordinates = ring[j];
                        var nodeIndex = X_HexCoordinates.GetIndex(hexCoordinates, TerrainWidth, TerrainDepth);
                        if (nodeIndex == -1)
                        {
                            continue;
                        }

                        var node = TerrainNodes[nodeIndex];

                        //Skip nodes that are part of the path or already have their water-level set
                        if (node.Type != X_NodeType.Land ||
                            node.WaterLevel != 0)
                        {
                            continue;
                        }

                        node.WaterLevel = (short)math.min(node.Elevation, waterLevel);
                        TerrainNodes[nodeIndex] = node;
                    }

                    ring.Dispose();
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct LowerLakeBordersJob : IJob/*ParallelFor*/
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;

            public int TerrainWidth;
            public int TerrainDepth;
            [ReadOnly] public NativeParallelHashMap<int2, int> LakeBorderNodes;
            [ReadOnly] public NativeParallelHashMap<int, X_Lake> Lakes;
            [ReadOnly] public NativeList<int> LakeIds;

            public void Execute()
            {
                for (int i = 0; i < LakeIds.Length; i++)
                {
                    var lakeId = LakeIds[i];
                    Execute(lakeId);
                }
            }

            public void Execute(int lakeId)
            {
                var lake = Lakes[lakeId];

                for (int i = 0; i < lake.BorderCount; i++)
                {
                    LowerLakeBorderNode(new int2(lake.Id, i));
                }
            }

            public void LowerLakeBorderNode(int2 index)
            {
                var borderNodeIndex = LakeBorderNodes[index];
                var lakeBorderNode = TerrainNodes[borderNodeIndex];

                for (var j = 0; j < 6; j++)
                {
                    //make sure neighbor exists
                    if (!X_HexCoordinates.GetNeighbor_Immediate(borderNodeIndex, j, TerrainNodes, TerrainWidth,
                            TerrainDepth, out var neighborIndex))
                    {
                        continue;
                    }

                    var neighbor = TerrainNodes[neighborIndex];
                    if (neighbor.Type == X_NodeType.River &&
                        neighbor.WaterLevel > lakeBorderNode.WaterLevel)
                    {
                        neighbor.Elevation = lakeBorderNode.Elevation;
                        TerrainNodes[neighborIndex] = neighbor;
                    }
                }
            }
        }

        [BurstCompile]
        public struct SortRiversByLengthJob : IJob
        {
            [WriteOnly] public NativeList<X_River> RiversList;
            public NativeParallelHashMap<int2, X_River> Rivers;

            public void Execute()
            {
                var riversArray = Rivers.GetValueArray(Allocator.Temp);
                riversArray.Sort(new X_SortRiversByLength_Descending());

                for (int i = 0; i < riversArray.Length; i++)
                {
                    RiversList.Add(riversArray[i]);
                }

                riversArray.Dispose();
            }
        }

        [BurstCompile]
        public struct SortLakeIdsByIdJob : IJob
        {
            public NativeParallelHashMap<int, X_Lake> Lakes;
            public NativeList<int> LakeIds;

            public void Execute()
            {
                //after filters
                var lakeIdsArray = Lakes.GetKeyArray(Allocator.Temp);
                lakeIdsArray.Sort(new X_SortIntAscending());
                LakeIds.Capacity = lakeIdsArray.Length;

                for (int i = 0; i < lakeIdsArray.Length; i++)
                {
                    LakeIds.Add(lakeIdsArray[i]);
                }

                lakeIdsArray.Dispose();
            }
        }

        [BurstCompile]
        public struct SetCapacityOfRiverPathsJob : IJob
        {
            public NativeParallelHashMap<int, int> RiverPaths;
            [ReadOnly] public NativeArray<int> RiverPathSum;

            public void Execute()
            {
                var cap = RiverPathSum[0];
                if (cap > RiverPaths.Capacity)
                {
                    RiverPaths.Capacity = RiverPathSum[0];
                }
            }
        }

        [BurstCompile]
        public struct SetCapacityOfRiversJob : IJob
        {
            public NativeParallelHashMap<int, X_Lake> Lakes;
            public NativeParallelHashMap<int2, X_River> Rivers;

            public void Execute()
            {
                Rivers.Capacity = (int)math.ceil(math.pow(Lakes.Count(), 2));
            }
        }
    }

    public struct X_SortRiversByLength_Descending : IComparer<X_River>
    {
        public int Compare(X_River x, X_River y)
        {
            if (x.Length > y.Length) return -1;
            if (x.Length < y.Length) return 1;

            if (x.SourceLakeId < y.SourceLakeId)
            {
                return -1;
            }

            if (x.SourceLakeId > y.SourceLakeId)
            {
                return 1;
            }

            //source lake is equal

            //if len is equal, use id (lower comes first)
            if (x.LocalId < y.LocalId) return -1;
            if (x.LocalId > y.LocalId) return 1;

            //id should never be equal
            return 0;
        }
    }

    // public struct X_SortLakesIndexes : IComparer<X_Lake>
    // {
    //     public int Compare(X_Lake x, X_Lake y)
    //     {
    //         if (x.Id < y.Id) return -1;
    //         return x.Id > y.Id ? 1 : 0;
    //     }
    // }

    public struct X_SortIntAscending : IComparer<int>
    {
        public int Compare(int x, int y)
        {
            if (x < y) return -1;
            return x > y ? 1 : 0;
        }
    }
}