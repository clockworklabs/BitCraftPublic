using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Biomes
{
    public class BiomesMapDefinition : ScriptableObject
    {
        public Vector2Int WorldSize { get; set; }
        public HashSet<int> PaintedChunkIndices { get; private set; }

        private const byte SpawnMask = 1 << 7;
        private const byte MaxBiomes = SpawnMask - 1;

        private const int Step = WorldDefinition.Step * 6;
        private const float ChunkPixelWidth = 2f * HexMetrics.TerrainInnerRadius * WorldDefinition.TerrainChunkWidth / Step;
        private const float ChunkPixelHeight = 1.5f * HexMetrics.TerrainOuterRadius * WorldDefinition.TerrainChunkHeight / Step;

        private static readonly int MaxSize = Mathf.FloorToInt(Mathf.Sqrt(int.MaxValue));
        private static readonly float InvSqrt2 = 1 / Mathf.Sqrt(2);

        [SerializeField]
        private BiomeDefinition[] _biomes;
        public BiomeDefinition[] Biomes => _biomes;

        [SerializeField]
        [HideInInspector]
        private byte[] _values;
        public byte[] Values => _values;

        public int Count => Biomes.Length;

        public void Clear() => _values = new byte[0];

        public void ClearSpawn()
        {
            for (int i = 0, n = _values.Length; i < n; i++)
            {
                _values[i] = (byte)(_values[i] & ~SpawnMask);
            }
        }

        public void FillWithBiome(int biomeIndex)
        {
            if (Biomes == null || biomeIndex >= Biomes.Length)
            {
                return;
            }

            Array.Fill(_values, (byte)biomeIndex);
        }

        public BiomeDefinition GetBiome(int index)
        {
            if (Biomes == null || Biomes.Length <= 0)
            {
                return null;
            }

            index = Mathf.Clamp(index, 0, Biomes.Length - 1);

            return Biomes[index];
        }

        public int GetBiomeIndex(BiomeDefinition biome)
        {
            if (Biomes == null || Biomes.Length <= 0)
            {
                return -1;
            }

            for (int i = 0, n = Biomes.Length; i < n; i++)
            {
                if (Biomes[i] == biome)
                {
                    return i;
                }
            }

            return -1;
        }

        private static Vector2Int GetPixelCoordinates(Vector2 worldPosition) =>
            new Vector2Int(Mathf.RoundToInt(worldPosition.x / Step),
                           Mathf.RoundToInt(worldPosition.y / Step));

        private static int GetPixelIndex(Vector2Int coordinates)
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

        public void Paint(int biome, Vector2 center, float radius)
        {
            PaintedChunkIndices?.Clear();
            var centerCoordinates = GetPixelCoordinates(center);
            var pixelRadius = Mathf.RoundToInt(radius / Step);
            var h = Mathf.RoundToInt(pixelRadius * InvSqrt2);

            PaintInnerSquare(PaintBiomes, centerCoordinates, h);
            PaintOuterSegments(PaintBiomes, centerCoordinates, pixelRadius, h);

            void PaintBiomes(Vector2Int coordinates)
            {
                AddPaintedChunkIndex(coordinates);
                SetAt(coordinates, biome);
            }
        }

        public void PaintSpawn(bool spawn, Vector2 center, float radius)
        {
            PaintedChunkIndices?.Clear();
            var centerCoordinates = GetPixelCoordinates(center);
            var pixelRadius = Mathf.RoundToInt(radius / Step);
            var h = Mathf.RoundToInt(pixelRadius * InvSqrt2);

            PaintInnerSquare(PaintSpawn, centerCoordinates, h);
            PaintOuterSegments(PaintSpawn, centerCoordinates, pixelRadius, h);

            void PaintSpawn(Vector2Int coordinates)
            {
                AddPaintedChunkIndex(coordinates);
                SetSpawnAt(coordinates, spawn);
            }
        }

        private void AddPaintedChunkIndex(Vector2Int coordinates)
        {
            var chunkColumnIndex = Mathf.FloorToInt(coordinates.x / ChunkPixelWidth);
            var chunkRowIndex = Mathf.FloorToInt(coordinates.y / ChunkPixelHeight);

            if (chunkColumnIndex < 0 || chunkColumnIndex >= WorldSize.x || chunkRowIndex < 0 || chunkRowIndex >= WorldSize.y)
            {
                return;
            }

            var chunkIndex = chunkRowIndex * 1000 + chunkColumnIndex; // 1000 is over the maximum chunk size and will skip a table access at runtime
            PaintedChunkIndices ??= new HashSet<int>();
            PaintedChunkIndices.Add(chunkIndex);
        }

        private void PaintInnerSquare(Action<Vector2Int> callback, Vector2Int coordinates, int h)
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

        private void PaintOuterSegments(Action<Vector2Int> callback, Vector2Int coordinates, int radius, int h)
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

        public int GetIndexAt(Vector2 worldPosition) => GetIndexAt(GetPixelCoordinates(worldPosition));

        private int GetIndexAt(Vector2Int coordinates) => GetIndexAt(GetPixelIndex(coordinates));

        private int GetIndexAt(int index)
        {
            if (Values == null || index < 0 || index >= Values.Length)
            {
                return 0;
            }

            var biomeIndex = Values[index] & ~SpawnMask;
            return biomeIndex;
        }

        public BiomeDefinition GetAt(Vector2 worldPosition) => GetAt(GetPixelCoordinates(worldPosition));

        private BiomeDefinition GetAt(Vector2Int coordinates) => GetAt(GetPixelIndex(coordinates));

        private BiomeDefinition GetAt(int index)
        {
            var biomeIndex = GetIndexAt(index);
            return GetBiome(biomeIndex);
        }

        private bool SetAt(Vector2Int coordinates, int biome) => SetAt(GetPixelIndex(coordinates), biome);

        private bool SetAt(int index, int biome)
        {
            if (index < 0)
            {
                return false;
            }

            if (index >= _values.Length)
            {
                var size = Mathf.CeilToInt(Mathf.Sqrt(index));
                if (size > MaxSize)
                {
                    return false;
                }

                var length = (size * size) + 1;
                var newMap = new byte[length];
                Array.Copy(_values, newMap, _values.Length);
                _values = newMap;
            }

            biome = Mathf.Clamp(biome, 0, Mathf.Min(Biomes.Length, MaxBiomes));

            var oldSpawn = _values[index] & SpawnMask;
            _values[index] = (byte)(biome | oldSpawn);

            return true;
        }

        public bool IsSpawnAt(Vector2 worldPosition) => IsSpawnAt(GetPixelCoordinates(worldPosition));

        private bool IsSpawnAt(Vector2Int coordinates) => IsSpawnAt(GetPixelIndex(coordinates));

        private bool IsSpawnAt(int index)
        {
            if (Values == null || index < 0 || index >= Values.Length)
            {
                return false;
            }

            return (Values[index] & SpawnMask) > 0;
        }

        private bool SetSpawnAt(Vector2Int coordinates, bool spawn) => SetSpawnAt(GetPixelIndex(coordinates), spawn);

        private bool SetSpawnAt(int index, bool spawn)
        {
            if (index < 0)
            {
                return false;
            }

            if (index >= _values.Length)
            {
                var size = Mathf.CeilToInt(Mathf.Sqrt(index));
                if (size > MaxSize)
                {
                    return false;
                }

                var length = size * size;
                var newMap = new byte[length];
                Array.Copy(_values, newMap, _values.Length);
                _values = newMap;
            }

            var value = _values[index];
            if (spawn)
            {
                value |= SpawnMask;
            }
            else
            {
                value = (byte)(value & ~SpawnMask);
            }
            _values[index] = value;

            return true;
        }

        public bool SetBiomeAtPixel(int x, int y, int biome)
        {
            return SetAt(new Vector2Int(x, y), biome);
        }

        public void EnsureCapacity(int capacity)
        {
            if (_values != null && capacity <= _values.Length)
            {
                return;
            }

            var size = Mathf.CeilToInt(Mathf.Sqrt(capacity));
            if (size > MaxSize)
            {
                return;
            }

            var length = (size * size) + 1;
            var newMap = new byte[length];
            if (_values != null && _values.Length > 0)
            {
                Array.Copy(_values, newMap, _values.Length);
            }
            _values = newMap;
        }

    }
}