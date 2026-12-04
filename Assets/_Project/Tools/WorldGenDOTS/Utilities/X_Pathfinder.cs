using System;
using System.Runtime.CompilerServices;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Pathfinding;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using Unity.Collections;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Utilities
{
    public class X_Pathfinder
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="sourceNodeId"></param>
        /// <param name="targetNodeId"></param>
        /// <param name="terrainNodes"></param>
        /// <param name="maxNodes"></param>
        /// <param name="terrainWidth"></param>
        /// <param name="terrainDepth"></param>
        /// <param name="biomes"></param>
        /// <param name="pathFindingCosts"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static NativeHashMap<int, X_PathNode> Walk(int sourceNodeId, int targetNodeId, NativeArray<X_TerrainNode> terrainNodes, int maxNodes,
            int terrainWidth, int terrainDepth, NativeArray<X_BiomeDefinition> biomes, NativeList<X_PathfindingCostByElevationDifferenceRange> pathFindingCosts)
        {
            var sourceNode = terrainNodes[sourceNodeId];
            var targetNode = terrainNodes[targetNodeId];

            // var openQueue = new NativeList<int>(Allocator.Temp);
            var openQueue = new X_FasterHeapOpenList();
            openQueue.Initialize(10000, int.MinValue, int.MaxValue);

            var openDict = new NativeHashMap<int, X_PathNode>(0, Allocator.Temp);
            var closedDict = new NativeHashMap<int, X_PathNode>(0, Allocator.Temp);

            var hScoreSourceTarget = GetHScore(sourceNode, targetNode);
            var sourcePNode = new X_PathNode(hScoreSourceTarget, sourceNodeId);
            sourcePNode.GScore = 0;

            //issue with start/end nodes
            if (!ShouldContinue(sourceNode, targetNode))
            {
                closedDict.TryAdd(sourceNodeId, sourcePNode);
                return closedDict;
            }

            // openQueue.Add(ref sourceNode.Handle, sourceNode);
            // openQueue.Add(sourceNodeId);
            openQueue.Enqueue_Impl(sourcePNode.FScore, sourceNodeId);
            openDict.Add(sourceNodeId, sourcePNode);
            // Debug.Log("Computing Path: " + sourceNodeId + " -> " + targetNodeId);
            //set max nodes if not set
            if (maxNodes < 0)
            {
                maxNodes = int.MaxValue;
            }

            var visited = 0;
            while (openQueue.Length > 0)
            {
                if (visited > maxNodes)
                {
                    return closedDict;
                }

                // var current = openQueue.DeleteMin();
                // var openQueueIndex = -1;
                // var minFScore = float.MaxValue;
                // for (int i = 0; i < openQueue.Length; i++)
                // {
                //     var openId = openQueue[i];
                //     if (openDict.TryGetValue(openId, out var openNode) &&
                //         openNode.FScore < minFScore)
                //     {
                //         openQueueIndex = i;
                //         minFScore = openNode.FScore;
                //     }
                // }
                //
                // //no valid index on queue
                // if (openQueueIndex < 0)
                // {
                //     break;
                // }

                // var currentNodeId = openQueue[openQueueIndex];
                // openQueue.RemoveAt(openQueueIndex);

                var currentNodeId = openQueue.Dequeue_Impl();
                // Debug.Log("current node id " + currentNodeId);

                if (!openDict.TryGetValue(currentNodeId, out var currentPathNode)) continue;
                //get path and terrain node
                // var currentPathNode = openDict[currentNodeId];
                var currentTerrainNode = terrainNodes[currentNodeId];

                visited++;

                if (closedDict.ContainsKey(currentNodeId))
                {
                    closedDict[currentNodeId] = currentPathNode;
                }
                else
                {
                    closedDict.TryAdd(currentNodeId, currentPathNode);
                }

                var edges = GetEdges(currentNodeId, targetNodeId, terrainNodes, terrainWidth, terrainDepth, biomes,
                    pathFindingCosts);
                for (int i = 0; i < edges.Length; i++)
                {
                    var edge = edges[i];
                    var neighborIndex = edge.Value;
                    var neighbor = terrainNodes[neighborIndex];
                    var distance = edge.Distance;

                    // Negative edge weights not allowed
                    if (distance < 0)
                    {
                        continue;
                    }

                    var proposedGScore = currentPathNode.GScore + distance;
                    if (!openDict.TryGetValue(neighborIndex, out var neighborPathNodeE))
                    {
                        var hScore = GetHScore(neighbor, targetNode);
                        var neighborPathNode = new X_PathNode(hScore, neighborIndex);
                        neighborPathNode.GScore = proposedGScore;
                        neighborPathNode.FScore = neighborPathNode.GScore + neighborPathNode.HScore;
                        neighborPathNode.ParentCoord = currentPathNode.Coord;

                        openQueue.Enqueue_Impl(neighborPathNode.FScore, neighborIndex);
                        // openQueue.Add(neighborIndex);
                        // openQueue.Add(ref neighborNode.Handle, neighborNode);
                        openDict.Add(neighborIndex, neighborPathNode);
                        continue;
                    }

                    var prevNeighborGScore = neighborPathNodeE.GScore;

                    // Don't update anything if proposed g score is higher than existing
                    if (proposedGScore >= prevNeighborGScore - 0.000001f)
                    {
                        continue;
                    }

                    var newNode = new X_PathNode(neighborPathNodeE.HScore, neighborPathNodeE.Coord);
                    // newNode.Handle = oldNode.Handle;
                    newNode.GScore = proposedGScore;
                    newNode.FScore = newNode.GScore + newNode.HScore;
                    newNode.ParentCoord = currentPathNode.Coord;

                    if (!closedDict.ContainsKey(newNode.Coord))
                    {
                        // openQueue.Replace(newNode.Coord, newNode.FScore);
                        openQueue.Enqueue_Impl(newNode.FScore, newNode.Coord);
                        // openQueue.Add(neighborIndex);
                        // openQueue.Replace(newNode.Handle, newNode);
                    }
                    else
                    {
                        closedDict[newNode.Coord] = newNode;
                    }

                    openDict[neighborIndex] = newNode;
                }

                edges.Dispose();

                //after, since the target may be added above
                if (!ShouldContinue(currentTerrainNode, targetNode))
                {
                    break;
                }
            }

            openQueue.Dispose();
            openDict.Dispose();

            return closedDict;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="currentId"></param>
        /// <param name="targetId"></param>
        /// <param name="terrainNodes"></param>
        /// <param name="terrainWidth"></param>
        /// <param name="terrainDepth"></param>
        /// <param name="biomes"></param>
        /// <param name="pathfindingCostsList"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static NativeList<X_PathNodeEdge> GetEdges(int currentId, int targetId, NativeArray<X_TerrainNode> terrainNodes,
            int terrainWidth, int terrainDepth, NativeArray<X_BiomeDefinition> biomes,
            NativeList<X_PathfindingCostByElevationDifferenceRange> pathfindingCostsList)
        {
            var edges = new NativeList<X_PathNodeEdge>(Allocator.Temp);
            var current = terrainNodes[currentId];

            for (var j = 0; j < 6; j++)
            {
                //make sure neighbor exists
                if (!X_HexCoordinates.GetNeighbor_Immediate(currentId, j, terrainNodes, terrainWidth,
                        terrainDepth, out var neighborIndex))
                {
                    continue;
                }

                //ignore if neighbor is target or not land
                var neighbor = terrainNodes[neighborIndex];
                if (neighborIndex != targetId &&
                    neighbor.Type != X_NodeType.Land)
                {
                    continue;
                }

                //ignore if no river gen settings
                var neighborBiome = biomes[(int)neighbor.Biomes];
                var neighborRiverGenSettings = neighborBiome.RiverGenerationSettings;
                if (neighborRiverGenSettings.IsNull)
                {
                    continue;
                }

                //find path edge cost
                var elevationDifference = neighbor.Elevation - current.Elevation;

                var pathFindingCostsRiver = X_RiverGenerationUtilities.GetPathfindingCosts(pathfindingCostsList,
                    elevationDifference, neighborRiverGenSettings.PathfindingCostsStartIndex,
                    neighborRiverGenSettings.PathfindingCostsLength);
                var pathfindingCosts = (int)math.max(1f, pathFindingCostsRiver);

                edges.Add(new X_PathNodeEdge(pathfindingCosts, neighborIndex));
            }

            return edges;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="current"></param>
        /// <param name="target"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool ShouldContinue(X_TerrainNode current, X_TerrainNode target)
        {
            return !current.Coordinates.Equals(target.Coordinates);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="source"></param>
        /// <param name="target"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetHScore(X_TerrainNode source, X_TerrainNode target)
        {
            return source.Coordinates.DistanceTo(target.Coordinates);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="sourceIndex"></param>
        /// <param name="targetNode"></param>
        /// <param name="closedDict"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static NativeArray<int> PathToNode(int sourceIndex, X_PathNode targetNode, NativeHashMap<int, X_PathNode> closedDict)
        {
            var path = new NativeList<int>(32, Allocator.Temp);
            path.Add(targetNode.Coord);
            X_PathNode parent;
            var pathCount = 1;
            while (closedDict.TryGetValue(targetNode.ParentCoord, out parent))
            {
                path.Add(parent.Coord);
                pathCount++;

                if (parent.Coord == sourceIndex)
                {
                    break;
                }

                targetNode = parent;
                if (pathCount > 10000)
                {
                    throw new Exception("PathToNode stuck in infinite loop");//Otherwise it will take a while to run out of memory
                }
            }

            //reverse path to get from source -> target
            var reversedPath = new NativeArray<int>(pathCount, Allocator.Temp);
            for (int i = 0; i < pathCount; i++)
            {
                reversedPath[pathCount - i - 1] = path[i];
            }


            path.Dispose();

            return reversedPath;
        }
    }
}