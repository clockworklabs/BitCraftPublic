using BitCraft._Project.Tools.WorldGenDOTS.Data.AnimationCurve;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_SetElevationJobs
    {
        /// <summary>
        /// DOTS translation for WorldGraph.CalculateTerrainElevation()
        /// </summary>
        [BurstCompile]
        public struct CalculateLandElevationJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;
            [ReadOnly] public NativeArray<bool> LandShapeWaterMaps;
            [ReadOnly] public NativeArray<float> LandShapeNoiseMaps;
            [ReadOnly] public NativeArray<X_Mountain> Mountains;
            [ReadOnly] public NativeArray<X_LandShapeDefinition> LandShapeDefinitions;
            [ReadOnly] public NativeArray<float> TerrainNodeBiomeMultipliers;
            [ReadOnly] public NativeArray<X_NoiseBasedElevationLayer> BiomeNoiseBasedElevationLayers;
            [ReadOnly] public NativeArray<X_NoiseData> NoiseHelperSimplexNoise;
            [ReadOnly] public NativeArray<X_Contribution2> Lookup2D;
            [ReadOnly] public NativeArray<X_Contribution2> All;
            [ReadOnly] public NativeArray<float2> OctaveOffsets;

            [ReadOnly] public BlobAssetReference<X_BlobCurve> LandCurve;

            public float NoiseInfluence;

            public int Step;
            public int LandShapeAreaSum;
            public int BiomeCount;
            public int MountainsCount;
            public short SeaLevel;

            public unsafe void Execute(int index)
            {
                var node = TerrainNodes[index];

                //ignore water
                if (node.Water)
                {
                    return;
                }

                //get the node biome
                var nodeBiome = Biomes[(int)node.Biomes];
                var nodeWorldPosition = node.WorldPosition;
                var nodePositionNoise = X_LandShapeUtilities.GetNoise(node, LandShapeDefinitions, LandShapeWaterMaps,
                    LandShapeNoiseMaps, Step, nodeWorldPosition, LandShapeAreaSum);

                var landCurveT = math.lerp(node.DistanceToSeaRelative, nodePositionNoise, NoiseInfluence);
                var fromLandCurve = math.max(0, LandCurve.Evaluate(landCurveT));

                var nodeOffsetCoords = node.Coordinates.ToOffsetCoordinates();

                var fromPeaks = 0f;
                var noiseMultiplier = 1f;
                for (int k = 0; k < MountainsCount; k++)
                {
                    var mountain = Mountains[k];

                    var radius = mountain.Radius;
                    var sqrRadius = mountain.SqrRadius;

                    //get distance to center
                    var toCenterDir = nodeWorldPosition - mountain.Center;

                    //ignore if outside mountain radius
                    if (toCenterDir.sqrMagnitude >= sqrRadius)
                    {
                        continue;
                    }

                    var peakPosition = mountain.PeakPosition;

                    //determine outer edge of mountain of node position
                    var outerEdgeNode =
                        X_MathUtils.PointOnCircumference(peakPosition, nodeWorldPosition, mountain.Center, radius);

                    //determine t based on distance mag ratio of node pos and outer edge node pos
                    var mountainShapeT = (peakPosition - nodeWorldPosition).magnitude /
                                         (peakPosition - outerEdgeNode).magnitude;

                    //evaluate mtn shape curve at t
                    var mountainCurveT = math.lerp(1 - mountainShapeT, nodePositionNoise,
                        NoiseInfluence * math.pow(math.sin(mountainShapeT * math.PI), 0.3f));

                    var shapeCurveRef = mountain.ShapeCurve;
                    var mountainShapeCurveVal = shapeCurveRef.Evaluate(mountainCurveT);

                    fromPeaks = math.max(fromPeaks, mountainShapeCurveVal * mountain.Height);
                    noiseMultiplier = math.min(noiseMultiplier, math.pow(mountainShapeT, 0.3f));
                }

                var biomeMultiplierSum = 0f;
                var fromBiome = 0f;
                var biomeNoise = 0f;

                //determine biome influence on elevation
                for (int bIndex = 0; bIndex < BiomeCount; bIndex++)
                {
                    var biome = Biomes[bIndex];
                    var biomeNodeIndex = index * BiomeCount + bIndex;

                    //ignore <zero multiplier
                    var biomeMultiplier = TerrainNodeBiomeMultipliers[biomeNodeIndex];
                    if (biomeMultiplier <= 0)
                    {
                        continue;
                    }

                    //dist to sea
                    var distanceToSeaCurveT =
                        math.lerp(node.DistanceToSeaRelative, nodePositionNoise, NoiseInfluence);
                    var distanceToSeaBC = biome.DistanceToSeaCurve;
                    var distToSeaCurveVal = distanceToSeaBC.Evaluate(distanceToSeaCurveT);
                    var distanceToSeaVal = (int)math.round(math.max(0, distToSeaCurveVal));

                    //get dist to biome
                    var distanceToBiomeCurveT =
                        math.lerp((int)node.Biomes == bIndex ? node.DistanceToDifferentBiomesRelative : 0,
                            nodePositionNoise,
                            NoiseInfluence);
                    var distanceToBiomesBC = biome.DistanceToBiomesCurve;
                    var distToBiomesCurveVal = distanceToBiomesBC.Evaluate(distanceToBiomeCurveT);
                    var distanceToBiomeVal = (int)math.round(math.max(0, distToBiomesCurveVal));

                    //use biome noise for elevation
                    var fromBiomeNoise = X_BiomesMapUtilities.GetElevationFromNoiseLayers(biome,
                        BiomeNoiseBasedElevationLayers, NoiseHelperSimplexNoise, Lookup2D, All,
                        OctaveOffsets,
                        nodeOffsetCoords.X, nodeOffsetCoords.Z);

                    //dist to sea multiplier
                    var noiseSeaMultiplierBC = biome.NoiseSeaMultiplierCurve;
                    var noiseDistToSeaMultiplierCurveVal = noiseSeaMultiplierBC.Evaluate(node.DistanceToWaterRelative);

                    fromBiomeNoise *= noiseDistToSeaMultiplierCurveVal;

                    biomeMultiplierSum += biomeMultiplier;

                    fromBiome += (distanceToSeaVal + distanceToBiomeVal) * biomeMultiplier;
                    biomeNoise += fromBiomeNoise * biomeMultiplier;
                }

                fromBiome /= biomeMultiplierSum;
                biomeNoise /= biomeMultiplierSum;

                var elevation = math.max(fromLandCurve + fromBiome, fromPeaks) + biomeNoise * noiseMultiplier;

                if (elevation < 0)
                {
                    elevation *= math.pow(node.DistanceToSeaRelative, 0.5f);
                }

                if (nodeBiome.Terracing)
                {
                    elevation = Terrace(elevation);
                }

                node.Elevation = (short)math.clamp(SeaLevel + elevation, 0, short.MaxValue);

                //update node
                TerrainNodes[index] = node;
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="elevation"></param>
            /// <returns></returns>
            private float Terrace(float elevation)
            {
                var elevationAboveSeaLevel = elevation - SeaLevel;
                var roundFactor = elevationAboveSeaLevel < 16 ? 4f : elevationAboveSeaLevel < 32 ? 8f : 16f;
                var downscaled = elevation / roundFactor;
                var deci = downscaled - math.floor(downscaled);

                if (deci < 0.6f && deci > 0.4f)
                {
                    elevation = downscaled * roundFactor;
                }
                else
                {
                    elevation = math.round(downscaled) * roundFactor;
                }

                return elevation;
            }
        }

        /// <summary>
        /// DOTS translation for WorldGraph.CalculateWaterLevel()
        /// Calculates water level for water nodes.
        /// </summary>
        [BurstCompile]
        public struct CalculateWaterLevelJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, byte>.ParallelWriter LakeNodes;

            public short SeaLevel;
            public int TerrainWidth;
            public int TerrainDepth;

            public void Execute(int index)
            {
                var node = TerrainNodes[index];

                switch (node.Type)
                {
                    //min of each land neighbor elevation
                    case X_NodeType.Lake:
                        {
                            //keep track of lake nodes
                            LakeNodes.TryAdd(index, 0);

                            var min = short.MaxValue;
                            for (var j = 0; j < 6; j++)
                            {
                                //make sure neighbor exists
                                if (!X_HexCoordinates.GetNeighbor(index, j, TerrainNodes, TerrainWidth,
                                        TerrainDepth, out var neighborIndex))
                                {
                                    continue;
                                }

                                //ignore water neighbors
                                var neighbor = TerrainNodes[neighborIndex];
                                if (neighbor.Type != X_NodeType.Land)
                                {
                                    continue;
                                }

                                //update min
                                if (neighbor.Elevation < min)
                                {
                                    min = neighbor.Elevation;
                                }
                            }

                            //water level is min of land neighbor elevations
                            //note max value is fixed in subsequent job
                            node.WaterLevel = min;
                            break;
                        }
                    //water level is sea level
                    case X_NodeType.Sea:
                        {
                            node.WaterLevel = SeaLevel;
                            break;
                        }
                }

                //update node
                TerrainNodes[index] = node;
            }
        }

        /// <summary>
        /// DOTS translation for WorldGraph.CalculateWaterLevel()
        /// </summary>
        [BurstCompile]
        public struct ExtendWaterLevelJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;

            public int TerrainWidth;
            public int TerrainDepth;

            public void Execute(int index)
            {
                var node = TerrainNodes[index];

                //ignore water nodes
                if (node.Water) return;

                //look at each water neighbor and set the node's water level to the higher of the two.
                for (var j = 0; j < 6; j++)
                {
                    //make sure neighbor exists
                    if (!X_HexCoordinates.GetNeighbor(index, j, TerrainNodes, TerrainWidth,
                            TerrainDepth, out var neighborIndex))
                    {
                        continue;
                    }

                    var neighbor = TerrainNodes[neighborIndex];

                    //ignore land
                    if (!neighbor.Water)
                    {
                        continue;
                    }

                    //set water level to the max of neighbor and node
                    if (neighbor.WaterLevel > node.WaterLevel)
                    {
                        node.WaterLevel = neighbor.WaterLevel;
                    }
                }

                //update terrain node
                TerrainNodes[index] = node;
            }
        }

        /// <summary>
        /// DOTS translation for HexGraph.MinFloodFillAllAreas
        /// </summary>
        [BurstCompile]
        public struct FloodFillMinJob : IJob
        {
            public X_NodeParameterCode NodeParameterCode;
            public NativeParallelHashMap<int, byte> FilteredNodes;
            public NativeArray<X_TerrainNode> TerrainNodes;

            public int TerrainWidth;
            public int TerrainDepth;

            public void Execute()
            {
                var fNodesCount = FilteredNodes.Count();
                var fNodesArray = FilteredNodes.GetKeyArray(Allocator.Temp);
                var fNodesCountHalf = fNodesCount / 2;
                var open = new NativeQueue<int>(Allocator.Temp);

                var fNodesArrayIndex = 0;
                var contiguousArea = new NativeList<int>(fNodesCountHalf, Allocator.Temp);

                while (fNodesCount > 0)
                {
                    //contiguous
                    contiguousArea.Clear();

                    //get the index of the lake node
                    var nodeIndex = fNodesArray[fNodesArrayIndex];

                    //increment index
                    fNodesArrayIndex++;

                    //ignore if min already found for node
                    if (!FilteredNodes.ContainsKey(nodeIndex)) continue;

                    FilteredNodes.Remove(nodeIndex);
                    fNodesCount--;

                    //add to contiguous and queue
                    contiguousArea.Add(nodeIndex);
                    open.Enqueue(nodeIndex);

                    var node = TerrainNodes[nodeIndex];
                    var min = node.GetPropertyFromParameterCode(NodeParameterCode);

                    //flood fill from node index
                    while (open.Count > 0)
                    {
                        var cNodeIndex = open.Dequeue();

                        //search each neighbor
                        for (var lni = 0; lni < 6; lni++)
                        {
                            //make sure neighbor exists
                            if (!X_HexCoordinates.GetNeighbor(cNodeIndex, lni, TerrainNodes, TerrainWidth,
                                    TerrainDepth, out var neighborIndex) ||

                                //and min not already found 
                                !FilteredNodes.ContainsKey(neighborIndex))
                            {
                                continue;
                            }

                            //remove from existing and add to contiguous
                            //note: don't remove here
                            // lakeNodesArrayIndex++;
                            FilteredNodes.Remove(neighborIndex);
                            fNodesCount--;
                            contiguousArea.Add(neighborIndex);
                            open.Enqueue(neighborIndex);

                            var neighborNode = TerrainNodes[neighborIndex];
                            var neighborVal = neighborNode.GetPropertyFromParameterCode(NodeParameterCode);
                            min = (short)math.min(min, neighborVal);
                        }
                    }

                    //set all node property to min
                    for (int i = 0; i < contiguousArea.Length; i++)
                    {
                        var areaNodeIndex = contiguousArea[i];
                        var areaNode = TerrainNodes[areaNodeIndex];
                        areaNode.SetPropertyFromParameterCode(NodeParameterCode, min);
                        TerrainNodes[areaNodeIndex] = areaNode;
                    }

                }

                fNodesArray.Dispose();
                open.Dispose();
                contiguousArea.Dispose();
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct CalculateWaterElevationOrLakeDepthJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<X_LandShapeDefinition> LandShapeDefinitions;
            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;
            [ReadOnly] public NativeArray<bool> LandShapeWaterMaps;
            [ReadOnly] public NativeArray<float> LandShapeNoiseMaps;
            [ReadOnly] public NativeArray<float> BiomeMultipliers;

            public short SeaLevel;

            public int Step;
            public int LandShapeAreaSum;
            public int BiomeCount;

            [ReadOnly] public NativeArray<X_NoiseData> SimplexNoise_NH;
            [ReadOnly] public NativeArray<X_Contribution2> Lookup2D;
            [ReadOnly] public NativeArray<X_Contribution2> All;
            [ReadOnly] public NativeArray<float2> OctaveOffsets;
            [NativeDisableParallelForRestriction] public NativeParallelHashMap<int, byte>.ParallelWriter LakeDepthNodes;

            public void Execute(int index)
            {
                var node = TerrainNodes[index];

                //ignore land nodes
                if (!node.Water)
                {
                    ComputeLakeDepth(index, node);
                }
                else
                {
                    CalculateWaterElevation(index, node);
                }
            }

            /// <summary>
            /// DOTS translation for WorldGraph.CalculateWaterElevation()
            /// </summary>
            /// <param name="nodeIndex"></param>
            /// <param name="node"></param>
            private void ComputeLakeDepth(int nodeIndex, X_TerrainNode node)
            {
                //sanity check
                if (node.Type != X_NodeType.Land) return;

                var multiplierTotal = 0f;
                var lakeDepthTotal = 0f;

                var biomeStartIndex = nodeIndex * BiomeCount;
                for (var bIndex = 0; bIndex < BiomeCount; bIndex++)
                {
                    //get biome multiplier (ignore if negative)
                    var multiplier = BiomeMultipliers[biomeStartIndex + bIndex];
                    if (multiplier < 0)
                    {
                        continue;
                    }

                    //get biome
                    var biome = Biomes[bIndex];

                    //ignore if no seed
                    if (biome.LakeNoise.Seed == 0)
                    {
                        continue;
                    }

                    var offsetCoordinates = node.Coordinates.ToOffsetCoordinates();

                    var lakeNoise = biome.LakeNoise;
                    //NoiseHelper.Get(new Vector2(x, y), LakeNoise.Scale, LakeNoise.Octaves, LakeNoise.Persistance, LakeNoise.Lacunarity, LakeNoise.GetOffset(100000f));
                    var lakeNoiseValue = 1f - X_Noise.Get(new float2(offsetCoordinates.X, offsetCoordinates.Z),
                        lakeNoise.Scale, lakeNoise.Octaves, lakeNoise.Persistance, lakeNoise.Lacunarity,
                        lakeNoise.GetOffset(100000f), SimplexNoise_NH, Lookup2D, All, OctaveOffsets);
                    if (lakeNoiseValue < biome.LakeNoiseThreshold)
                    {
                        continue;
                    }

                    //note: math.unlerp produces different value
                    var normalizedLakeNoise = Mathf.InverseLerp(biome.LakeNoiseThreshold, 1f, lakeNoiseValue);
                    var smoothedLakeNoise = math.lerp(lakeNoiseValue, normalizedLakeNoise, biome.LakeDepthSmoothing);

                    multiplierTotal += multiplier;
                    lakeDepthTotal += smoothedLakeNoise * biome.LakeDepthMultiplier * multiplier;
                }

                if (lakeDepthTotal != 0f)
                {
                    node.LakeDepth = (short)math.round(lakeDepthTotal / multiplierTotal);

                    //cache lake depth nodes
                    LakeDepthNodes.TryAdd(nodeIndex, 0);

                    //update node
                    TerrainNodes[nodeIndex] = node;
                }
            }


            /// <summary>
            /// DOTS translation for WorldGraph.CalculateWaterElevation()
            /// </summary>
            /// <param name="index"></param>
            /// <param name="node"></param>
            private void CalculateWaterElevation(int index, X_TerrainNode node)
            {
                var nodeWorldPosition = node.WorldPosition;

                //get noise at node world position
                var nodePositionNoise = X_LandShapeUtilities.GetNoise(node, LandShapeDefinitions, LandShapeWaterMaps,
                    LandShapeNoiseMaps, Step, nodeWorldPosition, LandShapeAreaSum);

                //use sea level
                if (node.Type == X_NodeType.Sea)
                {
                    node.Elevation = (short)math.lerp(0, SeaLevel, nodePositionNoise);
                    TerrainNodes[index] = node;
                    // Debug.Log("[DOTS S] " + index + ": " + node.Elevation + ", " + nodePositionNoise);
                    return;
                }

                //sum biome multipliers and lake depth * biome multiplier
                var biomeMultiplierSum = 0f;
                var maxLakeDepth = 0f;
                var nodeBiomeStartIndex = index * BiomeCount;
                for (var biomeIndex = 0; biomeIndex < BiomeCount; biomeIndex++)
                {
                    var biome = Biomes[biomeIndex];

                    //ignore if multiplier is negative
                    var biomeMultiplier = BiomeMultipliers[nodeBiomeStartIndex + biomeIndex];
                    if (biomeMultiplier < 0)
                    {
                        continue;
                    }

                    //add to multiplier and lake depth sum
                    biomeMultiplierSum += biomeMultiplier;
                    maxLakeDepth += biome.MaxLakeDepth * biomeMultiplier;
                }

                //divide lake depth sum by biome multiplier sum (logic?)
                maxLakeDepth /= biomeMultiplierSum;

                //set elevation to water level plus negative of the noise cubed (logic?)
                var depth = math.lerp(-maxLakeDepth, 0, math.pow(nodePositionNoise, 3f));
                node.Elevation = (short)(node.WaterLevel + depth);
                // Debug.Log("[DOTS] " + index + ": " + maxLakeDepth + ", " + nodePositionNoise);

                //update terrain node
                TerrainNodes[index] = node;
            }
        }

        /// <summary>
        /// DOTS translation for HexGraph.ApplyDepthAndSetWaterLevel
        /// Note: cannot be parallelized because neighbor nodes are set and neighbor fields are accessed.
        /// </summary>
        [BurstCompile]
        public struct ApplyDepthAndSetWaterLevelJob : IJob //ParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;
            [ReadOnly] public NativeArray<float> BiomesMultipliers;

            public int BiomeCount;
            public int TerrainWidth;
            public int TerrainDepth;

            public void Execute()
            {
                for (int i = 0; i < TerrainNodes.Length; i++)
                {
                    Execute(i);
                }
            }

            public void Execute(int index)
            {
                var node = TerrainNodes[index];

                if (node.LakeDepth == 0) return;

                //look at each node without a lake depth and update its elevation accordingly
                for (var j = 0; j < 6; j++)
                {
                    //make sure neighbor exists
                    if (!X_HexCoordinates.GetNeighbor(index, j, TerrainNodes, TerrainWidth,
                            TerrainDepth, out var neighborIndex))
                    {
                        continue;
                    }

                    //ignore neighbors that don't have a lake depth
                    var neighbor = TerrainNodes[neighborIndex];
                    if (neighbor.LakeDepth != 0)
                    {
                        continue;
                    }

                    //determine if lake-ocean barriers should be created
                    if (neighbor.Type == X_NodeType.Sea)
                    {
                        var createLakeOceanBarrier = false;

                        var biomeMultiplierStartIndex = neighborIndex * BiomeCount;
                        for (var bIndex = 0; bIndex < BiomeCount; bIndex++)
                        {
                            //ignore biomes with negative multipliers
                            var multiplier = BiomesMultipliers[biomeMultiplierStartIndex + bIndex];
                            if (multiplier < 0)
                            {
                                continue;
                            }

                            //check if biome creates barriers
                            var biome = Biomes[bIndex];
                            if (biome.LakeSeaBarriers)
                            {
                                createLakeOceanBarrier = true;
                                break;
                            }
                        }

                        //if lake-ocean barriers should be created, set the neighbor elevation
                        if (createLakeOceanBarrier)
                        {
                            var elevation = node.Elevation > neighbor.WaterLevel ? node.Elevation : neighbor.WaterLevel;

                            neighbor.Elevation = elevation;
                            neighbor.WaterLevel = elevation;

                            //update neighbor
                            TerrainNodes[neighborIndex] = neighbor;
                            continue;
                        }
                    }

                    //Prevent neighbor's water from flowing into the lake
                    if (node.Elevation < neighbor.WaterLevel)
                    {
                        neighbor.Elevation = neighbor.WaterLevel;

                        //update neighbor
                        TerrainNodes[neighborIndex] = neighbor;
                        continue;
                    }

                    //Prevent the lake's water from flowing into neighbors
                    if (node.Elevation > neighbor.Elevation && node.Elevation > neighbor.WaterLevel)
                    {
                        neighbor.Elevation = node.Elevation;
                        neighbor.WaterLevel = node.Elevation;

                        //update neighbor
                        TerrainNodes[neighborIndex] = neighbor;
                        continue;
                    }

                    //Water shader requires the WaterLevel of neighbors to be equal or a seam will be visible
                    neighbor.WaterLevel = node.Elevation;

                    //update neighbor
                    TerrainNodes[neighborIndex] = neighbor;
                }

                node.WaterLevel = node.Elevation;
                node.Elevation -= node.LakeDepth;
                node.Type = X_NodeType.Lake;

                //update node;
                TerrainNodes[index] = node;
            }
        }
    }
}