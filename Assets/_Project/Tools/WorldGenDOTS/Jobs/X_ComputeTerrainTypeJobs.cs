using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.WorldGeneration_4_0.Shapes;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_ComputeTerrainTypeJobs
    {
        /// <summary>
        /// DOTS translation of <see cref="LandShapeDefinition"/> Compute (after GetMap)
        /// </summary>
        [BurstCompile]
        public struct PopulateLandShapeMapsWithTerrainTypes : IJobParallelFor
        {
            [ReadOnly]
            public NativeArray<X_LandShapeDefinition> LandShapeDefinitions;

            [NativeDisableParallelForRestriction] public NativeArray<bool> LandShapeWaterMaps;
            [NativeDisableParallelForRestriction] public NativeArray<float> LandShapeNoiseMaps;

            [ReadOnly, NativeDisableParallelForRestriction] public NativeArray<float> NoiseMaps;

            public void Execute(int index)
            {
                var landShape = LandShapeDefinitions[index];
                PopulateLandShapeMapWithTerrainTypes(landShape);
            }

            private void PopulateLandShapeMapWithTerrainTypes(X_LandShapeDefinition landShape)
            {
                var width = landShape.WidthStep;
                var depth = landShape.HeightStep;
                var landThreshold = landShape.LandThreshold;

                var circleRatio = 0.8f;
                var hWidth = width * 0.5f;
                var hDepth = depth * 0.5f;
                var invRadiusWidth = 1 / (hWidth * circleRatio);
                var invRadiusDepth = 1 / (hDepth * circleRatio);

                var invHalfWidth = 1 / (hWidth);
                var invHalfDepth = 1 / (hDepth);
                // NOTE: IF YOU EDIT THIS CODE YOU MUST ALSO EDIT LandShapeDefinition.cs Compute() or the painting will not match the generation
                var indexStart = landShape.AreaStartIndex;

                for (var i = 0; i < width; i++)
                {
                    for (var j = 0; j < depth; j++)
                    {
                        var x = i - hWidth;
                        var y = j - hDepth;
                        var dx = x * invRadiusWidth;
                        var dy = y * invRadiusDepth;
                        var sqrDistance = dx * dx + dy * dy;

                        var dx1 = x * invHalfWidth;
                        var dy1 = y * invHalfDepth;
                        var invSqrDistanceToCenter = dx1 * dx1 + dy1 * dy1;

                        var mapPosition1D = X_MathUtils.ConvertTo1D(i, j, width);
                        var mapIndex = indexStart + mapPosition1D;
                        if (mapIndex < 0) continue;
                        //var n = (NoiseMaps[mapIndex] - 0.4f * sqrDistance);
                        var n = (NoiseMaps[mapIndex] - 0.4f * sqrDistance) * (1 - Mathf.Pow(Mathf.Clamp01(invSqrDistanceToCenter), 6));

                        bool isWater;
                        float noiseVal;

                        if (n < landThreshold)
                        {
                            isWater = true;
                            noiseVal = Mathf.InverseLerp(0, landThreshold, n);
                        }
                        else
                        {
                            isWater = false;
                            noiseVal = Mathf.InverseLerp(landThreshold, 1, n);
                        }

                        LandShapeWaterMaps[mapIndex] = isWater;
                        LandShapeNoiseMaps[mapIndex] = noiseVal;
                    }
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct FloodFillSetTerrainNodeTypeJob : IJob
        {
            public X_NodeType Type_Filter;
            public X_NodeType Type_Set;

            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            public int OriginIndex;

            public int TerrainWidth;
            public int TerrainDepth;
            public int TerrainNodesLength;

            public void Execute()
            {
                var added = new NativeHashMap<int, byte>(TerrainNodesLength, Allocator.Temp);
                var pending = new NativeQueue<int>(Allocator.Temp);

                pending.Enqueue(OriginIndex);
                added.Add(OriginIndex, 0);

                while (pending.Count > 0)
                {
                    var nodeIndex = pending.Dequeue();
                    var node = TerrainNodes[nodeIndex];

                    //ignore non-node type
                    if (node.Type != Type_Filter) continue;

                    //set node type
                    node.Type = Type_Set;
                    TerrainNodes[nodeIndex] = node;

                    for (var i = 0; i < 6; i++)
                    {
                        //make sure neighbor exists
                        if (!X_HexCoordinates.GetNeighbor(nodeIndex, i, TerrainNodes, TerrainWidth,
                                TerrainDepth, out var neighborIndex))
                        {
                            continue;
                        }

                        //don't add twice
                        if (added.ContainsKey(neighborIndex)) continue;

                        added.Add(neighborIndex, 0);
                        pending.Enqueue(neighborIndex);
                    }
                }

                added.Dispose();
                pending.Dispose();
            }
        }
    }
}