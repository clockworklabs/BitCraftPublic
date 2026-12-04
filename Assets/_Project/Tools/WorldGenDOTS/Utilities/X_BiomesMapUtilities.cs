using System.Runtime.CompilerServices;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft.WorldGeneration_4_0.Biomes;
using lisandroct.Core.Utils;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Utilities
{
    public class X_BiomesMapUtilities
    {
        private const byte SpawnMask = 1 << 7;
        private const byte MaxBiomes = SpawnMask - 1;

        // private const float ChunkPixelWidth = 2f * HexMetrics.TerrainInnerRadius * WorldDefinition.TerrainChunkWidth / Step;
        // private const float ChunkPixelHeight = 1.5f * HexMetrics.TerrainOuterRadius * WorldDefinition.TerrainChunkHeight / Step;

        private static readonly int MaxSize = (int)math.floor(math.sqrt(int.MaxValue));
        private static readonly float InvSqrt2 = 1 / math.sqrt(2);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool GetIndexAt(Vector2 worldPosition, int step, NativeArray<byte> biomesValues, out int biomeIndex)
        {
            return GetIndexAt(GetPixelCoordinates(worldPosition, step), biomesValues, out biomeIndex);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool GetIndexAt(Vector2Int coordinates, NativeArray<byte> biomesValues, out int biomeIndex)
        {
            return GetIndexAt(GetPixelIndex(coordinates), biomesValues, out biomeIndex);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool GetIndexAt(int index, NativeArray<byte> biomesValues, out int biomeIndex)
        {
            biomeIndex = 0;
            if (index < 0 || index >= biomesValues.Length)
            {
                return false;
            }

            biomeIndex = biomesValues[index] & ~SpawnMask;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsSpawnAt(Vector2 worldPosition, int step, NativeArray<byte> values) => IsSpawnAt(GetPixelCoordinates(worldPosition, step), values);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsSpawnAt(Vector2Int coordinates, NativeArray<byte> values) => IsSpawnAt(GetPixelIndex(coordinates), values);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsSpawnAt(int index, NativeArray<byte> values)
        {
            if (index < 0 || index >= values.Length)
            {
                return false;
            }

            return (values[index] & SpawnMask) > 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2Int GetPixelCoordinates(Vector2 worldPosition, int step)
        {
            return new Vector2Int((int)math.round(worldPosition.x / step),
                (int)math.round(worldPosition.y / step));
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="coordinates"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetPixelIndex(Vector2Int coordinates)
        {
            var x = coordinates.x;
            var y = coordinates.y;
            if (x < 0 || y < 0)
            {
                return -1;
            }

            if (x >= y)
            {
                return x * x + y;
            }
            
            return y * y + 2 * y + 2 - x;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float GetNormalizedNoise(float x, float y, X_BiomeDefinition biomeDefinition,
            NativeArray<X_NoiseBasedElevationLayer> noiseBasedElevationLayers,
            NativeArray<X_NoiseData> simplexNoise, NativeArray<X_Contribution2> lookup2D,
            NativeArray<X_Contribution2> all, NativeArray<float2> octaveOffsets)
        {
            if (biomeDefinition.NoiseBasedElevationLayersCount == 0)
            {
                return 1f;
            }

            return Mathf.InverseLerp(biomeDefinition.NoiseBasedElevationLayersMinMaxRange.x,
                biomeDefinition.NoiseBasedElevationLayersMinMaxRange.y,
                GetElevationFromNoiseLayers(biomeDefinition, noiseBasedElevationLayers, simplexNoise, lookup2D, all,
                    octaveOffsets, x, y));
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="biome"></param>
        /// <param name="noiseBasedElevationLayers"></param>
        /// <param name="simplexNoise"></param>
        /// <param name="lookup2D"></param>
        /// <param name="all"></param>
        /// <param name="octaveOffsets"></param>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float GetElevationFromNoiseLayers(X_BiomeDefinition biome,
            NativeArray<X_NoiseBasedElevationLayer> noiseBasedElevationLayers,
            NativeArray<X_NoiseData> simplexNoise, NativeArray<X_Contribution2> lookup2D,
            NativeArray<X_Contribution2> all, NativeArray<float2> octaveOffsets,
            float x, float y)
        {
            if (noiseBasedElevationLayers.Length == 0)
            {
                return 0f;
            }

            var totalElevation = 0f;
            var divisor = 0;

            for (var i = 0; i < biome.NoiseBasedElevationLayersCount; i++)
            {
                var layer = noiseBasedElevationLayers[biome.NoiseBasedElevationLayersStartIndex + i];

                var noise = X_Noise.Get(new float2(x, y), layer.Noise.Scale, layer.Noise.Octaves,
                    layer.Noise.Persistance, layer.Noise.Lacunarity,
                    layer.Noise.GetOffset(100000f),
                    simplexNoise,
                    lookup2D, all,
                    octaveOffsets);

                if (i > 0 && noise < layer.Threshold)
                {
                    continue;
                }

                //note: math.unlerp is not the same
                var normalizedNoise = Mathf.InverseLerp(layer.Threshold, 1f, noise);

                //note: was normalizedNoise.Map() (could be different?)
                var elevation = normalizedNoise.Map(0, 1, layer.Range.x, layer.Range.y);//math.remap(0, 1, layer.Range.x, layer.Range.y, normalizedNoise);
                                                                                        //normalizedNoise.Map(0, 1, layer.Range.x, layer.Range.y);

                switch (layer.BlendingMode)
                {
                    case BiomeDefinition.BlendingMode.Add:
                        totalElevation += elevation;
                        divisor++;
                        break;
                    case BiomeDefinition.BlendingMode.Override:
                        totalElevation = elevation;
                        divisor = 1;
                        break;
                    default:
                        throw new global::System.ArgumentOutOfRangeException();
                }
            }

            return totalElevation / divisor;
        }
    }
}