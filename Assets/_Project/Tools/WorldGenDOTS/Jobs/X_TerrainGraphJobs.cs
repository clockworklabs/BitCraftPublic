using System.Collections.Generic;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.WorldGeneration_4_0;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_TerrainGraphJobs
    {
        /// <summary>
        /// 
        /// </summary>
        [BurstCompile]
        public struct GetLandShapeNoiseMapJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<X_LandShapeDefinition> LandShapeDefinitions;
            [NativeDisableParallelForRestriction] public NativeArray<float> NoiseMaps;

            [ReadOnly] public NativeArray<X_Contribution2> All;
            [ReadOnly] public NativeArray<X_Contribution2> Lookup2D;
            [ReadOnly] public NativeArray<X_NoiseData> SimplexNoise;

            public int Step;

            public void Execute(int i)
            {
                GetNoiseMap(i);
            }

            private void GetNoiseMap(int index)
            {
                var landShape = LandShapeDefinitions[index];

                var noise = landShape.Noise;
                var octaves = noise.Octaves;
                var scale = noise.Scale * Step;
                var persistence = noise.Persistance;
                var lacunarity = noise.Lacunarity;
                var seed = noise.Seed;

                var width = landShape.WidthStep;
                var depth = landShape.HeightStep;

                var hWidth = width * 0.5f;
                var hDepth = depth * 0.5f;

                var mapLength = width * depth;
                if (mapLength < 0) return;
                var map = new NativeArray<float>(mapLength, Allocator.Temp);
                var random = new X_CommonRNG(seed);

                var landShapeAreaStartIndex = landShape.AreaStartIndex;

                //create offsets
                var offset = noise.GetOffset(20000f);
                var offsets = new NativeArray<float2>(octaves, Allocator.Temp);
                for (var i = 0; i < octaves; i++)
                {
                    var x = random.Float(-100000f, 100000f) + offset.x;
                    var y = random.Float(-100000f, 100000f) + offset.y;
                    offsets[i] = new float2(x, y);
                }

                var min = float.MaxValue;
                var max = float.MinValue;

                var noiseStartIndex = index * X_Noise.PSIZE;
                var noiseMapsLength = NoiseMaps.Length;

                //set values and get min and max
                for (var x = 0; x < width; x++)
                {
                    for (var y = 0; y < depth; y++)
                    {
                        var amplitude = 1f;
                        var frequency = 1f;
                        var height = 0f;

                        for (var i = 0; i < octaves; i++)
                        {
                            var sample = new float2(x - hWidth, y - hDepth) * scale * frequency + offsets[i];

                            var value =
                                (float)X_Noise.Evaluate(sample.x, sample.y, noiseStartIndex, SimplexNoise, Lookup2D,
                                    All) * 2 - 1;
                            height += value * amplitude;

                            amplitude *= persistence;
                            frequency *= lacunarity;
                        }

                        min = math.min(min, height);
                        max = math.max(max, height);

                        var xyi = X_MathUtils.ConvertTo1D(x, y, width);
                        map[xyi] = height;
                    }
                }

                //unlerp
                for (var i = 0; i < mapLength; i++)
                {
                    var val = map[i];

                    var mapNoiseIndex = landShapeAreaStartIndex + i;
                    if (mapNoiseIndex >= noiseMapsLength ||
                        mapNoiseIndex < 0) continue;
                    NoiseMaps[mapNoiseIndex] = Mathf.InverseLerp(min, max, val);
                }

                offsets.Dispose();
                map.Dispose();
            }
        }

        /// <summary>
        /// DOTS translation for <see cref="WorldGraph"/> ComputeTerrainTypes (setting node types)
        /// </summary>
        [BurstCompile]
        public struct InitializeTerrainNodes : IJobParallelFor
        {
            [ReadOnly] public NativeArray<bool> LandShapeWaterMaps;

            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [ReadOnly] public NativeArray<X_LandShapeDefinition> LandShapes;

            [NativeDisableParallelForRestriction] public NativeArray<byte> BiomesMapValues;

            public int BiomesMapStep;

            public int TerrainWidth;
            public int Step;

            /// <summary>
            /// We know this is the size of the land shape water map array.
            /// </summary>
            public int LandShapeAreaSum;

            public int LandShapesLength;

            public void Execute(int index)
            {
                var node = TerrainNodes[index];

                var coord2D = X_MathUtils.ConvertTo2D(index, TerrainWidth);
                var coords = HexCoordinates.FromOffsetCoordinates(coord2D.x, coord2D.y, Dimensions.OVERWORLD);
                node.Coordinates = coords;
                var worldPosition = node.WorldPosition;

                X_BiomesMapUtilities.GetIndexAt(worldPosition, BiomesMapStep, BiomesMapValues, out var biomeIndex);

                //set biomes
                node.Biomes = (uint)biomeIndex;

                //set type
                node.Type = IsWater(worldPosition)
                    ? X_NodeType.Lake
                    : X_NodeType.Land;

                //update node
                TerrainNodes[index] = node;
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="position"></param>
            /// <returns></returns>
            private bool IsWater(float2 position)
            {
                for (int i = 0; i < LandShapesLength; i++)
                {
                    var shape = LandShapes[i];
                    if (!X_LandShapeUtilities.IsWater(LandShapeWaterMaps, shape, position, LandShapeAreaSum, Step))
                    {
                        return false;
                    }
                }

                return true;
            }

        }

        [BurstCompile]
        public struct ComputeBiomeDensityAndEncodeBiomesJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<X_TerrainNode> TerrainNodes;
            [NativeDisableParallelForRestriction] public NativeArray<float> BiomeMultipliers;

            public int BiomeCount;
            public void Execute(int index)
            {
                var node = TerrainNodes[index];

                //x = index
                //y = multiplier value
                var biomeMultipliers = new NativeList<float2>(BiomeCount, Allocator.Temp);

                var biomeMultiplierStartIndex = index * BiomeCount;

                for (int i = 0; i < BiomeCount; i++)
                {
                    var biomeMultiplier = BiomeMultipliers[biomeMultiplierStartIndex + i];
                    if (biomeMultiplier <= 0) continue;

                    biomeMultipliers.Add(new float2(i, biomeMultiplier));
                }

                //sort ascending
                biomeMultipliers.Sort(new X_SortFloat2YDescending());

                //reset biome density and biome
                node.BiomeDensity = 0;
                node.Biomes = 0;

                //set biome and biome density
                var count = math.min(biomeMultipliers.Length, 4);
                for (var j = 0; j < count; j++)
                {
                    var kvp = biomeMultipliers[j];

                    node.BiomeDensity += (uint)(kvp.y * 128) << j * 8;
                    node.Biomes += (uint)kvp.x << j * 8;
                }

                //update node
                TerrainNodes[index] = node;

                //dispose collections
                biomeMultipliers.Dispose();
            }
        }

        public struct X_SortFloat2YAscending : IComparer<float2>
        {
            public int Compare(float2 x, float2 y)
            {
                if (x.y < y.y) return -1;
                return x.y > y.y ? 1 : 0;
            }
        }

        public struct X_SortFloat2YDescending : IComparer<float2>
        {
            public int Compare(float2 x, float2 y)
            {
                if (x.y > y.y) return -1;
                return x.y < y.y ? 1 : 0;
            }
        }

        public struct X_SortFloatAscending : IComparer<float>
        {
            public int Compare(float x, float y)
            {
                if (x < y) return -1;
                return x > y ? 1 : 0;
            }
        }
    }
}