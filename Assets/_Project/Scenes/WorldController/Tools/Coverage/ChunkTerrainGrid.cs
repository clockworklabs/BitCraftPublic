using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Flat NativeArray-backed terrain grid for O(1) chunk lookups during flood fill.
    /// Replaces Dictionary/HashSet lookups with direct array indexing.
    /// 
    /// DISPOSAL: Implements IDisposable. Must be disposed after use (try/finally or using).
    /// All NativeArrays use Allocator.Persistent and are checked with IsCreated before Dispose.
    /// </summary>
    public class ChunkTerrainGrid : IDisposable
    {
        // Grid dimensions and coordinate offset
        public readonly int OffsetX;  // min chunk X (inclusive)
        public readonly int OffsetY;  // min chunk Y (inclusive)
        public readonly int Width;    // number of columns
        public readonly int Height;   // number of rows

        // Flat NativeArrays indexed by ToIndex(chunk.x, chunk.y)
        public NativeArray<float> Elevation;   // center-hex elevation per chunk
        public NativeArray<int> Biome;       // Biome enum cast to int
        public NativeArray<bool> IsLand;      // true if chunk is in _landChunks (includes inland water chunks)
        public NativeArray<bool> IsInlandWater;  // chunk qualified as land via MinInlandWaterLandRatio (swamp/lake heavy)
        public NativeArray<bool> HasInlandWaterTiles;  // chunk has ANY river/lake/swamp tiles
        public NativeArray<bool> IsIsland;    // pre-computed: land chunk with >= 3 water neighbors
        public NativeArray<float> BiomeCost;   // pre-baked traversal cost from BiomeCostSettings
        public NativeArray<bool> Claimed;    // mutable: tracks claimed chunks during flood fill (direct array index vs HashSet hash)

        private bool _disposed;

        /// <summary>
        /// Allocate grid arrays. Use Build() factory method instead of calling this directly.
        /// </summary>
        private ChunkTerrainGrid(int offsetX, int offsetY, int width, int height)
        {
            OffsetX = offsetX;
            OffsetY = offsetY;
            Width = width;
            Height = height;

            var len = width * height;
            Elevation = new NativeArray<float>(len, Allocator.Persistent);
            Biome = new NativeArray<int>(len, Allocator.Persistent);
            IsLand = new NativeArray<bool>(len, Allocator.Persistent);
            IsInlandWater = new NativeArray<bool>(len, Allocator.Persistent);
            HasInlandWaterTiles = new NativeArray<bool>(len, Allocator.Persistent);
            IsIsland = new NativeArray<bool>(len, Allocator.Persistent);
            BiomeCost = new NativeArray<float>(len, Allocator.Persistent);
            Claimed = new NativeArray<bool>(len, Allocator.Persistent); // initialized to false
        }

        /// <summary>
        /// Convert chunk coordinate to flat array index.
        /// Caller must ensure InBounds() first.
        /// </summary>
        public int ToIndex(int cx, int cy) => (cx - OffsetX) + (cy - OffsetY) * Width;

        public bool InBounds(int cx, int cy) =>
            cx >= OffsetX && cx < OffsetX + Width &&
            cy >= OffsetY && cy < OffsetY + Height;

        /// <summary>
        /// Safe land check: returns false for out-of-bounds chunks (they are water/void).
        /// </summary>
        public bool IsLandSafe(int cx, int cy)
        {
            if (!InBounds(cx, cy)) return false;
            return IsLand[ToIndex(cx, cy)];
        }

        /// <summary>
        /// Safe claimed check: returns true for out-of-bounds chunks (treat void as impassable).
        /// </summary>
        public bool IsClaimedSafe(int cx, int cy)
        {
            if (!InBounds(cx, cy)) return true;
            return Claimed[ToIndex(cx, cy)];
        }

        /// <summary>
        /// Mark a chunk as claimed. No-op if out of bounds.
        /// </summary>
        public void SetClaimed(int cx, int cy)
        {
            if (!InBounds(cx, cy)) return;
            Claimed[ToIndex(cx, cy)] = true;
        }

        /// <summary>
        /// Build and populate a terrain grid from the current terrain data.
        /// </summary>
        /// <param name="landChunks">Set of land chunk coordinates</param>
        /// <param name="terrain">Terrain query service with cached chunk data</param>
        /// <param name="biomeCosts">Biome cost settings (may be null if biome costs disabled)</param>
        /// <param name="useBiomeCosts">Whether biome costs are enabled</param>
        public static ChunkTerrainGrid Build(
            HashSet<Vector2Int> landChunks,
            HashSet<Vector2Int> inlandWaterChunks,
            HashSet<Vector2Int> chunksWithInlandWaterTiles,
            TerrainQueryService terrain,
            BiomeCostSettings biomeCosts,
            bool useBiomeCosts)
        {
            if (landChunks.Count == 0)
                return null;

            // Determine bounds from land chunks + cached terrain chunks
            var minX = int.MaxValue;
            var minY = int.MaxValue;
            var maxX = int.MinValue;
            var maxY = int.MinValue;

            foreach (var chunk in landChunks)
            {
                if (chunk.x < minX) minX = chunk.x;
                if (chunk.y < minY) minY = chunk.y;
                if (chunk.x > maxX) maxX = chunk.x;
                if (chunk.y > maxY) maxY = chunk.y;
            }

            // Also include cached terrain chunks (some may be outside land set)
            foreach (var kvp in terrain.CachedTerrainChunks)
            {
                var c = kvp.Key;
                if (c.x < minX) minX = c.x;
                if (c.y < minY) minY = c.y;
                if (c.x > maxX) maxX = c.x;
                if (c.y > maxY) maxY = c.y;
            }

            // Add 2-chunk padding on all sides for neighbor lookups stepping outside land
            const int padding = 2;
            minX -= padding;
            minY -= padding;
            maxX += padding;
            maxY += padding;

            var width = maxX - minX + 1;
            var height = maxY - minY + 1;

            var grid = new ChunkTerrainGrid(minX, minY, width, height);

            // --- Pass 1: Populate elevation, biome, isLand ---
            // Default elevation is 0, default biome is BreezyPlains (match TerrainQueryService fallback)
            var defaultBiome = (int)BitCraft.Spacetime.Biome.BreezyPlains;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var idx = grid.ToIndex(x, y);
                    var coord = new Vector2Int(x, y);

                    grid.IsLand[idx] = landChunks.Contains(coord);
                    grid.IsInlandWater[idx] = inlandWaterChunks.Contains(coord);
                    grid.HasInlandWaterTiles[idx] = chunksWithInlandWaterTiles.Contains(coord);
                    grid.Elevation[idx] = terrain.GetChunkElevation(coord);

                    var biome = terrain.GetChunkBiome(coord);
                    grid.Biome[idx] = (int)biome;
                    grid.BiomeCost[idx] = useBiomeCosts && biomeCosts != null
                        ? biomeCosts.GetTraversalCost(biome)
                        : 1f;
                }
            }

            // --- Pass 2: Pre-compute IsIsland (land chunk with >= 3 water neighbors) ---
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var idx = grid.ToIndex(x, y);
                    if (!grid.IsLand[idx])
                    {
                        grid.IsIsland[idx] = false;
                        continue;
                    }

                    var waterCount = 0;
                    if (!grid.IsLandSafe(x + 1, y)) waterCount++;
                    if (!grid.IsLandSafe(x - 1, y)) waterCount++;
                    if (!grid.IsLandSafe(x, y + 1)) waterCount++;
                    if (!grid.IsLandSafe(x, y - 1)) waterCount++;

                    grid.IsIsland[idx] = waterCount >= 3;
                }
            }

            Debug.Log($"[ChunkTerrainGrid] Built {width}x{height} grid ({width * height} cells) " +
                      $"from ({minX},{minY}) to ({maxX},{maxY}), {landChunks.Count} land chunks");

            return grid;
        }

        /// <summary>
        /// Dispose all NativeArrays. Safe to call multiple times.
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (Elevation.IsCreated) Elevation.Dispose();
            if (Biome.IsCreated) Biome.Dispose();
            if (IsLand.IsCreated) IsLand.Dispose();
            if (IsInlandWater.IsCreated) IsInlandWater.Dispose();
            if (HasInlandWaterTiles.IsCreated) HasInlandWaterTiles.Dispose();
            if (IsIsland.IsCreated) IsIsland.Dispose();
            if (BiomeCost.IsCreated) BiomeCost.Dispose();
            if (Claimed.IsCreated) Claimed.Dispose();
        }
    }
}