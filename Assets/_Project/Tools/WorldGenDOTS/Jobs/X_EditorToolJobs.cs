using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Gradient;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using lisandroct.Core.Utils;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Jobs
{
    public class X_EditorToolJobs
    {
        //copied from WorldPreview.cs
        public enum PlotType { Basic, ShapesOnly, BiomesNoise, ResourcesNoise, LakeAndRiverNoise }

        [BurstCompile]
        public struct SetMeshTerrainTextureJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<short> TerrainData;
            [NativeDisableParallelForRestriction] public NativeArray<byte> BiomesData;
            [NativeDisableParallelForRestriction] public NativeArray<short> WaterData;
            [ReadOnly] public NativeArray<X_TerrainNode> TerrainNodes;

            public int TerrainHeightMapWidth;

            public void Execute(int nodeIndex)
            {
                var node = TerrainNodes[nodeIndex];
                var offset = node.Coordinates.ToOffsetCoordinates();

                var textureIndex = offset.Z * TerrainHeightMapWidth + offset.X;
                TerrainData[textureIndex] = node.Elevation;
                BiomesData[textureIndex] = (byte)node.Biomes;
                WaterData[textureIndex] = node.WaterLevel;
            }
        }

        [BurstCompile]
        public unsafe struct UpdateWorldTextureJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction] public NativeArray<Color32> TextureData;
            public int TextureWidth;
            public int Step;
            [NativeDisableUnsafePtrRestriction] public X_Gradient* Gradient;

            public Color SpawnColor;
            public PlotType PlotType;
            public bool ShowSpawn;
            public bool UseDebugStep;
            public bool ShowBiomes;
            public bool Colorize;
            public float WaterAlpha;
            public int Extra;

            [ReadOnly] public NativeArray<byte> BiomeMapsValues;
            [ReadOnly] public NativeArray<X_BiomeDefinition> Biomes;
            [ReadOnly] public NativeArray<X_LandShapeDefinition> LandShapeDefinitions;
            [ReadOnly] public NativeArray<bool> LandShapeWaterMaps;
            [ReadOnly] public int LandShapeAreaSum;
            [ReadOnly] public NativeArray<X_NoiseData> SimplexNoise_NH;
            [ReadOnly] public NativeArray<float> LandShapeNoiseMaps;
            [ReadOnly] public NativeArray<X_Contribution2> Lookup2D;
            [ReadOnly] public NativeArray<X_NoiseBasedElevationLayer> NoiseBasedElevationLayers;
            [ReadOnly] public NativeArray<X_Contribution2> All;
            [ReadOnly] public NativeArray<float2> OctaveOffsets;
            [ReadOnly] public NativeArray<X_ResourceDefinition> ResourceDefinitions;
            [ReadOnly] public NativeParallelHashMap<int2, int> IndexedResourceBiomes;
            [ReadOnly] public NativeArray<X_ResourceBiome> ResourceBiomes;
            public int TextureStep;
            public int BiomeStep;
            public int DebugStep;
            public int BiomeCount;
            public void Execute(int index)
            {
                var d2 = X_MathUtils.ConvertTo2D(index, TextureWidth);
                var worldPosition = new Vector2(d2.x, d2.y) * TextureStep;

                TextureData[index] = GetColor(worldPosition);
            }

            private Color GetColor(Vector2 worldPosition)
            {
                var color = GetBaseColor(worldPosition);
                if (PlotType == PlotType.LakeAndRiverNoise &&
                    color == Color.blue)
                {
                    return color;
                }

                var debugStep = UseDebugStep;
                debugStep &= PlotType != PlotType.Basic;

                if (debugStep && Colorize)
                {
                    var alpha = color.a;
                    color = Gradient->Evaluate(color.r).ToColor();
                    color.a = alpha;
                }

                if (!debugStep ||
                    ShowBiomes)
                {
                    var biomeColor = Color.white;
                    if (X_BiomesMapUtilities.GetIndexAt(worldPosition, BiomeStep, BiomeMapsValues, out var biomeIndex) &&
                        biomeIndex < BiomeCount)
                    {
                        biomeColor = Biomes[biomeIndex].DebugColor;
                    }

                    color *= biomeColor;
                }

                if (ShowSpawn &&
                    X_BiomesMapUtilities.IsSpawnAt(worldPosition, BiomeStep, BiomeMapsValues))
                {
                    color *= SpawnColor;
                }

                return color;
            }

            private Color GetBaseColor(Vector2 worldPosition)
            {
                var isWater = X_LandShapeUtilities.IsWater(LandShapeDefinitions, LandShapeWaterMaps, worldPosition, LandShapeAreaSum, DebugStep);
                var alpha = isWater ? WaterAlpha : 1f;

                switch (PlotType)
                {
                    case PlotType.Basic:
                        {
                            var noise = isWater
                                ? 1f
                                : X_LandShapeUtilities.GetNoise(LandShapeDefinitions, LandShapeWaterMaps,
                                    LandShapeNoiseMaps, DebugStep, worldPosition, LandShapeAreaSum, isWater);

                            noise = noise.Map(0, 1, 0.5f, 1);

                            return new Color(noise, noise, noise, alpha);
                        }
                    case PlotType.ShapesOnly:
                        {
                            var noise = isWater ? 1f : X_LandShapeUtilities.GetNoise(LandShapeDefinitions, LandShapeWaterMaps,
                                LandShapeNoiseMaps, DebugStep, worldPosition, LandShapeAreaSum, isWater); ;

                            return new Color(noise, noise, noise, alpha);
                        }
                    case PlotType.BiomesNoise:
                        {
                            if (!X_BiomesMapUtilities.GetIndexAt(worldPosition, BiomeStep, BiomeMapsValues, out var biomeIndex) ||
                                biomeIndex >= BiomeCount)
                            {
                                return new Color(1f, 1f, 1f, alpha);
                            }

                            var biome = Biomes[biomeIndex];
                            var coordinates = HexCoordinates.FromPosition(worldPosition.sX0Y(), 1, true);
                            var offsetCoordinates = coordinates.ToOffsetCoordinates();
                            var noise = X_BiomesMapUtilities.GetNormalizedNoise(offsetCoordinates.X, offsetCoordinates.Z,
                                biome, NoiseBasedElevationLayers, SimplexNoise_NH, Lookup2D, All, OctaveOffsets);

                            return new Color(noise, noise, noise, alpha);
                        }
                    case PlotType.ResourcesNoise:
                        {
                            if (!X_BiomesMapUtilities.GetIndexAt(worldPosition, BiomeStep, BiomeMapsValues,
                                    out var biomeIndex) ||
                                biomeIndex >= BiomeCount ||

                                Extra < 0 ||
                                Extra >= ResourceDefinitions.Length ||
                                !IndexedResourceBiomes.TryGetValue(new int2(Extra, biomeIndex), out var resourceBiomeIndex))
                            {
                                return new Color(1f, 1f, 1f, alpha);
                            }

                            var resourceBiome = ResourceBiomes[resourceBiomeIndex];

                            var coordinates = HexCoordinates.FromPosition(worldPosition.sX0Y(), 1, true);
                            var offsetCoordinates = coordinates.ToOffsetCoordinates();

                            var noiseDetails = resourceBiome.Noise;
                            var noise = X_Noise.Get(new float2(offsetCoordinates.X, offsetCoordinates.Z), noiseDetails.Scale,
                                noiseDetails.Octaves, noiseDetails.Persistance,
                                noiseDetails.Lacunarity, noiseDetails.GetOffset(100000f),
                                SimplexNoise_NH, Lookup2D, All, OctaveOffsets);
                            var noiseThreshold = resourceBiome.NoiseThreshold;
                            if (noise < noiseThreshold.x || noise > noiseThreshold.y)
                            {
                                noise = 0;
                            }

                            return new Color(noise, noise, noise, alpha);
                        }
                    case PlotType.LakeAndRiverNoise:
                        {
                            if (!X_BiomesMapUtilities.GetIndexAt(worldPosition, BiomeStep, BiomeMapsValues, out var biomeIndex) ||
                                biomeIndex >= BiomeCount)
                            {
                                return new Color(1f, 1f, 1f, alpha);
                            }

                            var biome = Biomes[biomeIndex];
                            if (biome.LakeNoise.Seed == 0)
                            {
                                var biomeNoise = X_LandShapeUtilities.GetNoise(LandShapeDefinitions, LandShapeWaterMaps, LandShapeNoiseMaps,
                                    DebugStep, worldPosition, LandShapeAreaSum).Map(0, 1, 0.5f, 1);

                                return new Color(biomeNoise, biomeNoise, biomeNoise, alpha);
                            }

                            var coordinates = HexCoordinates.FromPosition(worldPosition.sX0Y(), 1, true);
                            var offsetCoordinates = coordinates.ToOffsetCoordinates();

                            var lakeNoise = biome.LakeNoise;
                            var lakeNoiseValue = 1f - X_Noise.Get(new float2(offsetCoordinates.X, offsetCoordinates.Z),
                                lakeNoise.Scale, lakeNoise.Octaves, lakeNoise.Persistance, lakeNoise.Lacunarity,
                                lakeNoise.GetOffset(100000f), SimplexNoise_NH, Lookup2D, All, OctaveOffsets);

                            return lakeNoiseValue >= biome.LakeNoiseThreshold
                                ? new Color(0f, 0f, 1f, alpha)
                                : new Color(1f, 1f, 1f, alpha);
                        }
                    default:
                        {
                            throw new UnityException("PlotType not supported");
                        }
                }
            }
        }
    }
}