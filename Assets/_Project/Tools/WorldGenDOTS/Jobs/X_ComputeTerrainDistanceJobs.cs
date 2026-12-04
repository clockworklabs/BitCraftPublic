using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.WorldGeneration_4_0;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_ComputeTerrainDistanceJobs
    {
        /// <summary>
        /// DOTS translation of part of <see cref="HexGraph{T}"/> DistanceTo() and <see cref="WorldGraph"/> ComputeTerrainDistances().
        /// Finds outlines (neighbors) of sea, water, and biomes.
        /// </summary>
        [BurstCompile]
        public struct GetWaterSeaNeighborOutlineJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;

            /// <summary>
            /// Key: node
            /// </summary>
            [WriteOnly] public NativeParallelHashMap<int, byte>.ParallelWriter SeaNeighbors;

            /// <summary>
            /// Key: node
            /// </summary>
            [WriteOnly] public NativeParallelHashMap<int, byte>.ParallelWriter WaterNeighbors;

            /// <summary>
            /// Width of terrain
            /// </summary>
            public int TerrainWidth;
            public int TerrainDepth;

            public void Execute(int index)
            {
                var node = TerrainNodes[index];
                node.DistanceToSea = node.Type == X_NodeType.Sea ? 0 : -1;
                node.DistanceToWater = node.Water ? 0 : -1;

                //update in collection
                TerrainNodes[index] = node;

                //add neighbors
                AddNeighborsOutline(index, node);
            }

            /// <summary>
            /// Extends area outline by checking non-area neighbors.
            /// </summary>
            /// <param name="nodeIndex"></param>
            /// <param name="node"></param>
            private void AddNeighborsOutline(int nodeIndex, X_TerrainNode node)
            {
                var isSea = node.Type == X_NodeType.Sea;
                var isWater = node.Water;

                for (var j = 0; j < 6; j++)
                {
                    //make sure neighbor exists
                    if (!X_HexCoordinates.GetNeighbor(nodeIndex, j, TerrainNodes,
                            TerrainWidth, TerrainDepth, out var neighborIndex))
                    {
                        continue;
                    }

                    //get neighbor
                    var neighbor = TerrainNodes[neighborIndex];

                    //check sea outline
                    if (isSea &&
                        neighbor.Type != X_NodeType.Sea)
                    {
                        SeaNeighbors.TryAdd(neighborIndex, 0);
                    }

                    //check water outline
                    if (isWater &&
                        !neighbor.Water)
                    {
                        WaterNeighbors.TryAdd(neighborIndex, 0);
                    }
                }
            }

        }

        /// <summary>
        /// DOTS translation of part of <see cref="HexGraph{T}"/> DistanceTo() and <see cref="WorldGraph"/> ComputeTerrainDistances().
        /// Finds outlines (neighbors) of sea, water, and biomes.
        /// </summary>
        [BurstCompile]
        public struct GetBiomeNeighborOutlineJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [NativeDisableParallelForRestriction] public NativeArray<int> TerrainNodeDistancesToDifferentBiomes;

            public int BiomeIndex;
            public int BiomeCount;

            [WriteOnly] public NativeParallelHashMap<int, byte>.ParallelWriter BiomeNeighbors;

            /// <summary>
            /// Width of terrain
            /// </summary>
            public int TerrainWidth;
            public int TerrainDepth;

            public void Execute(int index)
            {
                var node = TerrainNodes[index];
                var nodeBiomeIndex = (index * BiomeCount) + BiomeIndex;

                if ((int)node.Biomes != BiomeIndex)
                {
                    TerrainNodeDistancesToDifferentBiomes[nodeBiomeIndex] = -1;
                    return;
                }
                // var biomeDist = (int)node.Biomes == BiomeIndex ? 0 : -1;

                //only get neighbors of in-biome nodes (to look for outline)
                // if ((int)node.Biomes != BiomeIndex) return;

                for (var j = 0; j < 6; j++)
                {
                    //make sure neighbor exists
                    if (!X_HexCoordinates.GetNeighbor(index, j, TerrainNodes,
                            TerrainWidth, TerrainDepth, out var neighborIndex))
                    {
                        continue;
                    }

                    //ignore if in biome (we're getting outline)
                    var neighbor = TerrainNodes[neighborIndex];
                    if ((int)neighbor.Biomes == BiomeIndex) continue;

                    BiomeNeighbors.TryAdd(neighborIndex, 0);
                }
            }
        }

        /// <summary>
        /// Fill each non-area with distances to each area.
        /// </summary>
        [BurstCompile]
        public struct SetTerrainNodeDistancesFill_SeaWater : IJob
        {
            public NativeArray<X_TerrainNode> TerrainNodes;
            public NativeParallelHashMap<int, byte> SeaNeighbors;
            public NativeParallelHashMap<int, byte> WaterNeighbors;


            public int TerrainWidth;
            public int TerrainDepth;

            /// <summary>
            /// 0: sea,
            /// 1: water
            /// 2+: biomes
            /// </summary>
            public NativeArray<int> MaxValues;
            public NativeArray<float> MaxValuesOneOver;

            public void Execute()
            {
                //initialize to min
                for (int i = 0; i < MaxValues.Length; i++)
                {
                    MaxValues[i] = int.MinValue;
                }

                FillDistancesFromNeighbors(SeaNeighbors, X_DistanceToTypeCode.Sea);
                FillDistancesFromNeighbors(WaterNeighbors, X_DistanceToTypeCode.Water);

                //0 is sea 1 is water
                for (int i = 0; i < 2; i++)
                {
                    var maxVal = MaxValues[i];
                    MaxValuesOneOver[i] = 1f / maxVal;
                }
            }

            /// <summary>
            /// Determine distance for each node to water or sea, if it's not a part of it.
            /// </summary>
            /// <param name="neighborOutline"></param>
            /// <param name="distanceType"></param>
            private void FillDistancesFromNeighbors(NativeParallelHashMap<int, byte> neighborOutline,
                X_DistanceToTypeCode distanceType)
            {
                var neighborLength = neighborOutline.Count();
                var neighborsIndex = 0;

                var neighborsArray = neighborOutline.GetKeyArray(Allocator.Temp);
                var pending = new NativeQueue<int>(Allocator.Temp);
                var isSea = distanceType == X_DistanceToTypeCode.Sea;
                var pendingCount = 0;
                while (neighborsIndex < neighborLength ||
                       pendingCount > 0)
                {
                    int nodeIndex;
                    //use initial neighbors first
                    if (neighborsIndex < neighborLength)
                    {
                        nodeIndex = neighborsArray[neighborsIndex];
                        neighborsIndex++;
                    }
                    else
                    {
                        nodeIndex = pending.Dequeue();
                        pendingCount--;
                    }

                    var node = TerrainNodes[nodeIndex];

                    var min = int.MaxValue;
                    //get min distance value of all valid neighbors
                    for (var i = 0; i < 6; i++)
                    {
                        //make sure neighbor exists
                        if (!X_HexCoordinates.GetNeighbor(nodeIndex, i, TerrainNodes, TerrainWidth,
                                TerrainDepth, out var neighborIndex))
                        {
                            continue;
                        }

                        //get neighbor
                        var neighborNode = TerrainNodes[neighborIndex];

                        //find distance based on type
                        var distance = isSea ? neighborNode.DistanceToSea : neighborNode.DistanceToWater;

                        //greater equal is explored
                        if (distance >= 0)
                        {
                            if (distance < min)
                            {
                                min = distance;
                            }
                        }
                        //unexplored, add
                        else if (neighborOutline.TryAdd(neighborIndex, 0))
                        {
                            pending.Enqueue(neighborIndex);
                            pendingCount++;
                        }
                    }

                    //set distance based on type
                    var nodeDist = min + 1;
                    var maxValIndex = isSea ? 0 : 1;

                    if (isSea)
                    {
                        node.DistanceToSea = nodeDist;

                        //note: initialize at sea (see WorldGraph 1195)
                        node.DistanceToDifferentBiomes = nodeDist;
                    }
                    else
                    {
                        node.DistanceToWater = nodeDist;
                    }

                    //update node
                    TerrainNodes[nodeIndex] = node;

                    //update max value
                    var max = MaxValues[maxValIndex];
                    if (nodeDist > max)
                    {
                        MaxValues[maxValIndex] = nodeDist;
                    }
                }

                neighborsArray.Dispose();
                pending.Dispose();
            }
        }


        /// <summary>
        /// Fill each non-area with distances to each area.
        /// </summary>
        [BurstCompile]
        public struct SetTerrainNodeDistancesFill_Biomes : IJob
        {
            public NativeArray<X_TerrainNode> TerrainNodes;
            public NativeParallelHashMap<int, byte> BiomeNeighbors;

            public NativeArray<int> TerrainNodeDistancesToDifferentBiomes;

            public int TerrainWidth;
            public int TerrainDepth;

            public int BiomeCount;
            public int BiomeIndex;

            public void Execute()
            {
                if (BiomeNeighbors.Count() == 0) return;

                var biomeNeighborsArray = BiomeNeighbors.GetKeyArray(Allocator.Temp);
                var neighborLengthInitial = biomeNeighborsArray.Length;
                var usedNeighborOutlineIndex = 0;

                var pending = new NativeQueue<int>(Allocator.Temp);
                var pendingCount = 0;

                while (usedNeighborOutlineIndex < neighborLengthInitial ||
                       pendingCount > 0)
                {
                    int nodeIndex;

                    //use initial neighbor outline first
                    if (usedNeighborOutlineIndex < neighborLengthInitial)
                    {
                        nodeIndex = biomeNeighborsArray[usedNeighborOutlineIndex];
                        usedNeighborOutlineIndex++;
                    }
                    else
                    {
                        pendingCount--;

                        if (!pending.TryDequeue(out nodeIndex))
                        {
                            continue;
                        }
                    }

                    var node = TerrainNodes[nodeIndex];

                    var min = int.MaxValue;
                    for (var lni = 0; lni < 6; lni++)
                    {
                        //make sure neighbor exists
                        if (!X_HexCoordinates.GetNeighbor(nodeIndex, lni, TerrainNodes, TerrainWidth,
                                TerrainDepth, out var neighborIndex))
                        {
                            continue;
                        }

                        //get biome neighbor
                        var neighborNodeBiomeIndex = (neighborIndex * BiomeCount) + BiomeIndex;
                        var neighborToBiomeDistance = TerrainNodeDistancesToDifferentBiomes[neighborNodeBiomeIndex];

                        //negative means unexplored; 0 means in biome
                        if (neighborToBiomeDistance >= 0)
                        {
                            if (neighborToBiomeDistance < min)
                            {
                                min = neighborToBiomeDistance;
                            }
                        }
                        //only add if negative (unexplored and not in biome)
                        else if (BiomeNeighbors.TryAdd(neighborIndex, 0))
                        {
                            pending.Enqueue(neighborIndex);
                            pendingCount++;
                        }
                    }

                    var nodeDistToBiome = min + 1;

                    var nodeBiomeIndex = (nodeIndex * BiomeCount) + BiomeIndex;
                    TerrainNodeDistancesToDifferentBiomes[nodeBiomeIndex] = nodeDistToBiome;

                    //update min distance to different biomes
                    //note: dist to sea is set in previous method

                    //note: since we only care about node not in biome, we don't
                    // are about the nodes we aren't filling (in-biome nodes)
                    //note: we already can assume the node is not in the biome.
                    if (nodeDistToBiome >= 0 &&
                        nodeDistToBiome < node.DistanceToDifferentBiomes)
                    {
                        //set dist and update node
                        node.DistanceToDifferentBiomes = nodeDistToBiome;
                        TerrainNodes[nodeIndex] = node;
                    }
                }

                biomeNeighborsArray.Dispose();
                pending.Dispose();
            }
        }

        /// <summary>
        /// Find max value of each biome to other biomes based on the min distances of each node
        /// to other biomes.
        /// </summary>
        [BurstCompile]
        public struct FindMaxValueFromMinDistanceToDifferentBiomes : IJob
        {
            public NativeArray<X_TerrainNode> TerrainNodes;

            /// <summary>
            /// 0: sea,
            /// 1: water
            /// 2+: biomes
            /// </summary>
            public NativeArray<int> MaxValues;
            public NativeArray<float> MaxValuesOneOver;

            public void Execute()
            {
                for (int i = 0; i < TerrainNodes.Length; i++)
                {
                    var terrainNode = TerrainNodes[i];
                    var maxValueBiomeIndex = 2 + (int)terrainNode.Biomes;

                    //note: +2 because 0 is sea, and 1 is water
                    var maxValueBiome = MaxValues[maxValueBiomeIndex];

                    //compare max val
                    if (terrainNode.DistanceToDifferentBiomes > maxValueBiome)
                    {
                        MaxValues[maxValueBiomeIndex] = terrainNode.DistanceToDifferentBiomes;
                    }
                }

                //set max values one over for biomes
                for (int i = 2; i < MaxValues.Length; i++)
                {
                    var maxValue = MaxValues[i];
                    MaxValuesOneOver[i] = maxValue != 0 ? 1f / maxValue : 0;
                }
            }
        }

        /// <summary>
        /// Sets the max value relative based on max values in array;
        /// </summary>
        [BurstCompile]
        public struct SetTerrainNodeDistanceRelativeJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<float> MaxValuesOneOver;

            [ReadOnly] public NativeArray<int> TerrainNodeDistancesToDifferentBiomes;
            [NativeDisableParallelForRestriction] public NativeArray<float> TerrainNodeBiomeMultipliers;

            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;

            public int BiomeCount;

            public void Execute(int index)
            {
                var terrainNode = TerrainNodes[index];

                //sea
                var maxSeaOneOver = MaxValuesOneOver[0];
                terrainNode.DistanceToSeaRelative = math.clamp(terrainNode.DistanceToSea * maxSeaOneOver, 0, 1);

                //water
                var maxWaterOneOver = MaxValuesOneOver[1];
                terrainNode.DistanceToWaterRelative = math.clamp(terrainNode.DistanceToWater * maxWaterOneOver, 0, 1);

                var nodeBiomeStartIndex = (index * BiomeCount);

                //biome distances within each biome
                for (int biomeIndex = 0; biomeIndex < BiomeCount; biomeIndex++)
                {
                    var biome = Biomes[biomeIndex];

                    var nodeBiomeIndex = nodeBiomeStartIndex + biomeIndex;
                    var distance = TerrainNodeDistancesToDifferentBiomes[nodeBiomeIndex];

                    //set biome multipliers
                    TerrainNodeBiomeMultipliers[nodeBiomeIndex] = distance < 0
                        ? -1
                        : math.saturate(1 - distance / (float)biome.TransitionLength);
                }

                //note: +2 because 0 is sea, and 1 is water
                var maxValueBiomeIndex = 2 + (int)terrainNode.Biomes;
                var maxBiomeOneOver = MaxValuesOneOver[maxValueBiomeIndex];
                terrainNode.DistanceToDifferentBiomesRelative =
                    math.saturate(terrainNode.DistanceToDifferentBiomes * maxBiomeOneOver);

                //update terrain node in array
                TerrainNodes[index] = terrainNode;
            }
        }
    }
}