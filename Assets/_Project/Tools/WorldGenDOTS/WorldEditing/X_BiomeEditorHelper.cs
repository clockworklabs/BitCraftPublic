using System;
using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using BitCraft.WorldGeneration_4_0;
using Unity.Collections;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.WorldEditing
{
#if UNITY_EDITOR
    public static class X_BiomeEditorHelper
    {
        private const byte SpawnMask = 1 << 7;
        private const byte MaxBiomes = SpawnMask - 1;

        private const int BiomeStep = WorldDefinition.Step * 6;
        private const float ChunkPixelWidth = 2f * HexMetrics.TerrainInnerRadius * WorldDefinition.TerrainChunkWidth / BiomeStep;
        private const float ChunkPixelHeight = 1.5f * HexMetrics.TerrainOuterRadius * WorldDefinition.TerrainChunkHeight / BiomeStep;

        private static readonly int MaxSize = Mathf.FloorToInt(Mathf.Sqrt(int.MaxValue));
        private static readonly float InvSqrt2 = 1 / Mathf.Sqrt(2);
        private static Vector2Int GetPixelCoordinates(Vector2 worldPosition) =>
            new Vector2Int(Mathf.RoundToInt(worldPosition.x / BiomeStep),
                Mathf.RoundToInt(worldPosition.y / BiomeStep));
        
        public static void PaintBiome(int biome, Vector2 center, float radius)
        {
            var centerCoordinates = GetPixelCoordinates(center);
            var pixelRadius = Mathf.RoundToInt(radius / BiomeStep);
            var h = Mathf.RoundToInt(pixelRadius * InvSqrt2);
            var paintedChunkIndices = new NativeHashSet<int>(0, Allocator.Persistent);
            
            PaintInnerSquare(PaintBiomes, centerCoordinates, h);
            PaintOuterSegments(PaintBiomes, centerCoordinates, pixelRadius, h);
            paintedChunkIndices.Dispose();

            void PaintBiomes(Vector2Int coordinates)
            {
                AddPaintedChunkIndex(coordinates, paintedChunkIndices);
                SetAt(coordinates, biome);
            }
        }
        
        public static void PaintSpawn(bool spawn, Vector2 center, float radius)
        {
            var centerCoordinates = GetPixelCoordinates(center);
            var pixelRadius = Mathf.RoundToInt(radius / BiomeStep);
            var h = Mathf.RoundToInt(pixelRadius * InvSqrt2);
            var paintedChunkIndices = new NativeHashSet<int>(0, Allocator.Persistent);
            PaintInnerSquare(PaintSpawn, centerCoordinates, h);
            PaintOuterSegments(PaintSpawn, centerCoordinates, pixelRadius, h);
            paintedChunkIndices.Dispose();

            void PaintSpawn(Vector2Int coordinates)
            {
                AddPaintedChunkIndex(coordinates, paintedChunkIndices);
                SetSpawnAt(coordinates, spawn);
            }
        }
        
        private static bool SetAt(Vector2Int coordinates, int biome) => SetAt(X_BiomesMapUtilities.GetPixelIndex(coordinates), biome);

        private static bool SetAt(int index, int biome)
        {
            if (index < 0)
            {
                return false;
            }

            var values = X_WorldGeneration.SharedWorld.GetBiomeMapValues(index);

            biome = Mathf.Clamp(biome, 0, Mathf.Min(X_WorldGeneration.SharedWorld.BiomesCount, MaxBiomes));

            var oldSpawn = values[index] & SpawnMask;
            values[index] = (byte)(biome | oldSpawn);

            return true;
        }
        
        private static bool SetSpawnAt(Vector2Int coordinates, bool spawn) => SetSpawnAt(X_BiomesMapUtilities.GetPixelIndex(coordinates), spawn);

        private static bool SetSpawnAt(int index, bool spawn)
        {
            if (index < 0)
            {
                return false;
            }
            
            var values = X_WorldGeneration.SharedWorld.GetBiomeMapValues(index);

            var value = values[index];
            if (spawn)
            {
                value |= SpawnMask;
            }
            else
            {
                value = (byte)(value & ~SpawnMask);
            }
            values[index] = value;

            return true;
        }
        
        private static void AddPaintedChunkIndex(Vector2Int coordinates, NativeHashSet<int> paintedChunkIndices)
        {
            var chunkColumnIndex = Mathf.FloorToInt(coordinates.x / ChunkPixelWidth);
            var chunkRowIndex = Mathf.FloorToInt(coordinates.y / ChunkPixelHeight);

            if (chunkColumnIndex < 0 || 
                chunkColumnIndex >= X_WorldGeneration.SharedWorld.WorldDefinition.Size.x || 
                chunkRowIndex < 0 ||
                chunkRowIndex >= X_WorldGeneration.SharedWorld.WorldDefinition.Size.y)
            {
                return;
            }

            var chunkIndex = chunkRowIndex * 1000 + chunkColumnIndex; // 1000 is over the maximum chunk size and will skip a table access at runtime
            paintedChunkIndices.Add(chunkIndex);
        }
        
        private static void PaintInnerSquare(Action<Vector2Int> callback, Vector2Int coordinates, int h)
        {
            for (var i = -h; i < h; i++)
            {
                for (var j = -h; j < h; j++)
                {
                    var pixelCoordinates = coordinates + new Vector2Int(i, j);
                    callback(pixelCoordinates);
                }
            }
        }

        private static void PaintOuterSegments(Action<Vector2Int> callback, Vector2Int coordinates, int radius, int h)
        {
            var pixelRadiusSqr = radius * radius;

            var i = 0;
            for (var j = radius; j >= h; j--)
            {
                var jSqr = j * j;
                for (; i * i + jSqr < pixelRadiusSqr; i++)
                {
                    for (var k = j; k >= h; k--)
                    {
                        var pixelCoordinates = coordinates + new Vector2Int(i, k);
                        callback(pixelCoordinates);
                        pixelCoordinates = coordinates + new Vector2Int(-i, k);
                        callback(pixelCoordinates);

                        pixelCoordinates = coordinates + new Vector2Int(i, -k);
                        callback(pixelCoordinates);
                        pixelCoordinates = coordinates + new Vector2Int(-i, -k);
                        callback(pixelCoordinates);

                        pixelCoordinates = coordinates + new Vector2Int(k, i);
                        callback(pixelCoordinates);
                        pixelCoordinates = coordinates + new Vector2Int(k, -i);
                        callback(pixelCoordinates);

                        pixelCoordinates = coordinates + new Vector2Int(-k, i);
                        callback(pixelCoordinates);
                        pixelCoordinates = coordinates + new Vector2Int(-k, -i);
                        callback(pixelCoordinates);
                    }
                }
            }
        }

        public static void ClearBiomes()
        {
            X_WorldGeneration.SharedWorld.ResetBiomeMap();
        }

        public static void ClearSpawn()
        {
            var values = X_WorldGeneration.SharedWorld.BiomesMapValues;
            for (int i = 0, n = values.Length; i < n; i++)
            {
                values[i] = (byte)(values[i] & ~SpawnMask);
            }
        }

        public static void FillWithBiome(int biomeIndex)
        {
            X_WorldGeneration.SharedWorld.FillWithBiome(biomeIndex);
        }
    }
#endif
}