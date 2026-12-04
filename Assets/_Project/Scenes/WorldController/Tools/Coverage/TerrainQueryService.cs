using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Service for terrain queries, coordinate conversions, and land detection.
    /// Encapsulates terrain data caching and hex/chunk coordinate utilities.
    /// </summary>
    public class TerrainQueryService
    {
        // === Dependencies ===
        private Bounds _areaBounds;
        private CoverageSettings _settings;

        // === Cached terrain data ===
        private GlobalTerrainMapData _cachedTerrainMapData;
        private int _cachedMegaHexWidth;
        private readonly Dictionary<Vector2Int, TerrainChunkState> _cachedTerrainChunks = new();
        private Dictionary<Vector2Int, float> _cachedAverageElevations;

        // === Cached shader parameters for coordinate conversion ===
        private float _cachedHexSize;
        private Vector2 _cachedWorldOffset;

        // === Land check statistics ===
        private int _landCheckCount;
        private int _waterFoundCount;
        private int _landFoundCount;
        private int _outOfBoundsCount;

        public void Initialize(Bounds areaBounds, CoverageSettings settings)
        {
            _areaBounds = areaBounds;
            _settings = settings;

            _landCheckCount = 0;
            _waterFoundCount = 0;
            _landFoundCount = 0;
            _outOfBoundsCount = 0;
        }

        /// <summary>
        /// Update the cached average elevations (computed during land detection).
        /// </summary>
        public void SetCachedAverageElevations(Dictionary<Vector2Int, float> averageElevations)
        {
            _cachedAverageElevations = averageElevations;
        }

        public Dictionary<Vector2Int, TerrainChunkState> CachedTerrainChunks => _cachedTerrainChunks;

        public GlobalTerrainMapData CachedTerrainMapData => _cachedTerrainMapData;

        public int CachedMegaHexWidth => _cachedMegaHexWidth;

        public float CachedHexSize => _cachedHexSize;

        public Vector2 CachedWorldOffset => _cachedWorldOffset;

        public void ClearCache()
        {
            _cachedTerrainChunks.Clear();
            _cachedAverageElevations = null;
            _cachedTerrainMapData = null;
            _cachedMegaHexWidth = 0;
        }

        // ============================================================
        // COORDINATE CONVERSIONS
        // ============================================================

        /// <summary>
        /// Convert world position to chunk coordinate.
        /// </summary>
        public Vector2Int WorldToChunkCoord(Vector3 worldPos)
        {
            // CRITICAL: Use Dimensions.OVERWORLD (1), not 0!
            // Using wrong dimension causes massive coordinate mismatches
            var smallHex = SmallHexTile.FromPosition(worldPos, Dimensions.OVERWORLD);
            var chunkCoords = smallHex.ChunkCoordinates;
            return new Vector2Int(chunkCoords.X, chunkCoords.Z);
        }

        /// <summary>
        /// Convert chunk coordinate to world position (center).
        /// </summary>
        public Vector3 ChunkToWorldPosition(Vector2Int chunkCoord)
        {
            return ChunkToWorldPosition(chunkCoord, snapToCenter: true);
        }

        /// <summary>
        /// Convert chunk coordinate to world position with optional random offset.
        /// </summary>
        public Vector3 ChunkToWorldPosition(Vector2Int chunkCoord, bool snapToCenter)
        {
            // CRITICAL: Use Dimensions.OVERWORLD to match WorldToChunkCoord
            var chunkCoords = new ChunkCoordinates((short)chunkCoord.x, (short)chunkCoord.y, Dimensions.OVERWORLD);
            // Use ChunkCoordinates.CenterLargeTile() -> LargeHexTile.ToCenterPosition() for proper conversion
            var centerPos = chunkCoords.CenterLargeTile().ToCenterPosition(addFloatingOriginOffset: false);

            if (snapToCenter)
                return centerPos;

            // Add random offset within chunk bounds
            // Use chunk coord as seed for deterministic results
            var rng = new System.Random(HashCode.Combine(chunkCoord.x, chunkCoord.y));

            // Use configurable offset range (0 = center only, 1 = full chunk)
            var offsetRange = _settings?.RandomOffsetRange ?? 0.4f;
            var maxOffsetX = HexMetrics.ChunkWidth * 0.5f * offsetRange;
            var maxOffsetZ = HexMetrics.ChunkHeight * 0.5f * offsetRange;

            var offsetX = (float)(rng.NextDouble() * 2 - 1) * maxOffsetX;
            var offsetZ = (float)(rng.NextDouble() * 2 - 1) * maxOffsetZ;

            return new Vector3(centerPos.x + offsetX, centerPos.y, centerPos.z + offsetZ);
        }

        /// <summary>
        /// Convert world position to axial hex coordinates (matches shader WorldToHex).
        /// </summary>
        public Vector2 WorldToHex(Vector2 worldXZ, float hexSize, Vector2 worldOffset)
        {
            // Apply offset (no floating origin in tool context)
            var pos = worldXZ - worldOffset;
            pos.x -= hexSize;
            pos.y -= hexSize * 1.5f;

            // World scale is 1,1 in our case
            var outerRadius = hexSize;
            var innerRadius = hexSize * 0.866025404f; // sqrt(3)/2

            var x = pos.x / (innerRadius * 2f);
            var y = -x;
            var axialOffset = pos.y / (outerRadius * 3f);
            x -= axialOffset;
            y -= axialOffset;

            // Round to nearest hex
            var iX = Mathf.Round(x);
            var iY = Mathf.Round(y);
            var iZ = Mathf.Round(-x - y);

            // Fix rounding errors
            if (iX + iY + iZ != 0)
            {
                var dX = Mathf.Abs(x - iX);
                var dY = Mathf.Abs(y - iY);
                var dZ = Mathf.Abs(-x - y - iZ);

                if (dX > dY && dX > dZ)
                    iX = -iY - iZ;
                else if (dZ > dY)
                    iZ = -iX - iY;
            }

            return new Vector2(iX, iZ);
        }

        /// <summary>
        /// Convert axial hex coordinates to offset coordinates for texture sampling (matches shader HexToOffset).
        /// </summary>
        public Vector2 HexToOffset(Vector2 hex)
        {
            return new Vector2(hex.x + Mathf.Floor(hex.y / 2f), hex.y * 0.866025404f);
        }

        /// <summary>
        /// Get 4 cardinal neighbor chunks (allocates IEnumerable; avoid in hot loops).
        /// </summary>
        public static IEnumerable<Vector2Int> GetNeighborChunks(Vector2Int chunk)
        {
            yield return new Vector2Int(chunk.x + 1, chunk.y);
            yield return new Vector2Int(chunk.x - 1, chunk.y);
            yield return new Vector2Int(chunk.x, chunk.y + 1);
            yield return new Vector2Int(chunk.x, chunk.y - 1);
        }

        /// <summary>
        /// Write 4 cardinal neighbors into caller-provided buffer. Zero allocation.
        /// Buffer must have length >= 4.
        /// </summary>
        public static void GetNeighbors4(Vector2Int chunk, Vector2Int[] buffer)
        {
            buffer[0] = new Vector2Int(chunk.x + 1, chunk.y);
            buffer[1] = new Vector2Int(chunk.x - 1, chunk.y);
            buffer[2] = new Vector2Int(chunk.x, chunk.y + 1);
            buffer[3] = new Vector2Int(chunk.x, chunk.y - 1);
        }

        // ============================================================
        // TERRAIN DATA CACHING
        // ============================================================

        /// <summary>
        /// Ensure terrain data is cached for land checks.
        /// </summary>
        public void EnsureTerrainDataCached()
        {
            if (_cachedTerrainMapData != null && _cachedMegaHexWidth > 0)
                return;

            var terrainData = GetTerrainMapData();
            if (terrainData == null || terrainData.Hexes == null || terrainData.Hexes.Count == 0)
                return;

            _cachedTerrainMapData = terrainData;

            // Calculate mega hex width from terrain data
            var megaHexesPerChunk = terrainData.MegaHexesPerChunk;
            var worldChunkWidth = TerrainChunkState.MaxNumChunkWidth;
            _cachedMegaHexWidth = worldChunkWidth * megaHexesPerChunk;

            // Get hex size and world offset from renderer (same values used by shader)
            var renderer = GlobalWorldMapRenderer.Instance;
            if (renderer != null)
            {
                _cachedHexSize = renderer.CurrentHexSize;
                _cachedWorldOffset = new Vector2(renderer.CurrentWorldOffset.x, renderer.CurrentWorldOffset.y);
            }
            else
            {
                // Fallback calculation matching GetHexSizeWorld
                _cachedHexSize = 10f * ((float)TerrainChunkState.Width / megaHexesPerChunk);
                var hexRadius = _cachedHexSize / 2f;
                // Default multiplier is (2, 2) based on GlobalWorldMapRenderer
                _cachedWorldOffset = new Vector2(hexRadius * 2f, hexRadius * 2f);
            }

            Debug.Log($"[TerrainQueryService] Cached terrain data: {_cachedMegaHexWidth}x{_cachedMegaHexWidth} mega hexes, " +
                      $"{terrainData.Hexes.Count} total, hexSize={_cachedHexSize:F1}, worldOffset={_cachedWorldOffset}");
        }

        /// <summary>
        /// Get terrain map data from the global world map renderer.
        /// </summary>
        public GlobalTerrainMapData GetTerrainMapData()
        {
            return GlobalWorldMapRenderer.Instance?.TerrainMapData;
        }

        // ============================================================
        // TERRAIN QUERIES
        // ============================================================

        /// <summary>
        /// Get chunk elevation from terrain data.
        /// Uses direct TerrainChunkState lookup, falls back to GlobalTerrainMapData.
        /// </summary>
        public float GetChunkElevation(Vector2Int chunk)
        {
            // Prefer pre-computed average elevation (from land detection pass)
            if (_cachedAverageElevations != null && _cachedAverageElevations.TryGetValue(chunk, out var avgElev))
                return avgElev;

            // Fallback: center tile from cached terrain chunks
            if (_cachedTerrainChunks.TryGetValue(chunk, out var cached) &&
                cached.Elevations != null && cached.Elevations.Count > 0)
            {
                var centerIdx = cached.Elevations.Count / 2;
                return cached.Elevations[centerIdx];
            }

            // Fall back to GlobalTerrainMapData (pre-cached world data)
            if (_cachedTerrainMapData != null && _cachedTerrainMapData.Hexes != null && _cachedMegaHexWidth > 0)
            {
                var megaHexesPerChunk = _cachedTerrainMapData.MegaHexesPerChunk;
                var startX = chunk.x * megaHexesPerChunk;
                var startZ = chunk.y * megaHexesPerChunk;

                // Get center hex of chunk
                var centerX = startX + megaHexesPerChunk / 2;
                var centerZ = startZ + megaHexesPerChunk / 2;
                var centerIdx = centerX + centerZ * _cachedMegaHexWidth;

                if (centerIdx >= 0 && centerIdx < _cachedTerrainMapData.Hexes.Count)
                {
                    // ElevationNormalized is 0-1, scale to reasonable range (e.g., 0-100)
                    return _cachedTerrainMapData.Hexes[centerIdx].ElevationNormalized * 100f;
                }
            }

            return 0f;
        }

        /// <summary>
        /// Get chunk biome from terrain data.
        /// Uses direct TerrainChunkState lookup. GlobalTerrainMapData doesn't have biome info.
        /// </summary>
        public Biome GetChunkBiome(Vector2Int chunk)
        {
            // Try locally cached terrain chunks (from World Controller tool)
            if (_cachedTerrainChunks.TryGetValue(chunk, out var cached) &&
                cached.Biomes != null && cached.Biomes.Count > 0)
            {
                var centerIdx = cached.Biomes.Count / 2;
                var biomeValue = cached.Biomes[centerIdx];
                return (Biome)(biomeValue & 0xFF); // Same decoding as TerrainChunkState.GetBiome
            }

            // GlobalTerrainMapData only has LandType, not biome - default to plains
            return Biome.BreezyPlains;
        }

        /// <summary>
        /// Get the SurfaceType for a specific large hex tile using cached TerrainChunkState data.
        /// Returns SurfaceType.Ground if no water is present, otherwise the water body type
        /// (Ocean, OceanBiome, Lake, River, Swamp).
        /// </summary>
        public SurfaceType GetLargeHexSurfaceType(LargeHexTile tile)
        {
            var chunkCoords = tile.ChunkCoordinates;
            var chunkKey = new Vector2Int(chunkCoords.X, chunkCoords.Z);

            if (!_cachedTerrainChunks.TryGetValue(chunkKey, out var chunk))
                return SurfaceType.Ocean; // No data - assume ocean (safe default for capital placement)

            if (chunk.WaterBodyTypes == null || chunk.WaterBodyTypes.Count == 0 ||
                chunk.Elevations == null || chunk.WaterLevels == null ||
                chunk.Elevations.Count == 0 || chunk.WaterLevels.Count == 0)
                return SurfaceType.Ocean; // Missing data - assume ocean

            var index = chunk.GetIndex(tile);
            if (index < 0 || index >= chunk.WaterBodyTypes.Count)
                return SurfaceType.Ocean; // Out of bounds - assume ocean

            return chunk.GetWaterBodyType(index);
        }

        /// <summary>
        /// Check if any large hex tile within the given radius of center is ocean water
        /// (SurfaceType.Ocean or SurfaceType.OceanBiome).
        /// Uses per-tile SurfaceType from cached TerrainChunkState data.
        /// </summary>
        public bool IsLargeHexNearOcean(LargeHexTile center, int radius)
        {
            // Check center tile
            var centerType = GetLargeHexSurfaceType(center);
            if (centerType == SurfaceType.Ocean || centerType == SurfaceType.OceanBiome)
                return true;

            // Check expanding rings
            for (int r = 1; r <= radius; r++)
            {
                foreach (var tile in center.Ring(r))
                {
                    var surfaceType = GetLargeHexSurfaceType(tile);
                    if (surfaceType == SurfaceType.Ocean || surfaceType == SurfaceType.OceanBiome)
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Check if any large hex tile within the given radius of center is inland water
        /// (SurfaceType.Lake, SurfaceType.River, or SurfaceType.Swamp).
        /// Uses per-tile SurfaceType from cached TerrainChunkState data.
        /// </summary>
        public bool IsLargeHexNearInlandWater(LargeHexTile center, int radius)
        {
            // Check center tile
            var centerType = GetLargeHexSurfaceType(center);
            if (centerType == SurfaceType.Lake || centerType == SurfaceType.River || centerType == SurfaceType.Swamp)
                return true;

            // Check expanding rings
            for (int r = 1; r <= radius; r++)
            {
                foreach (var tile in center.Ring(r))
                {
                    var surfaceType = GetLargeHexSurfaceType(tile);
                    if (surfaceType == SurfaceType.Lake || surfaceType == SurfaceType.River || surfaceType == SurfaceType.Swamp)
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Check if a specific large hex tile is submerged (water_level > elevation)
        /// using cached TerrainChunkState data.
        /// </summary>
        private bool IsLargeHexSubmerged(LargeHexTile tile)
        {
            var chunkCoords = tile.ChunkCoordinates;
            var chunkKey = new Vector2Int(chunkCoords.X, chunkCoords.Z);

            if (!_cachedTerrainChunks.TryGetValue(chunkKey, out var chunk))
                return true; // No data for this chunk - assume water (safe default)

            if (chunk.Elevations == null || chunk.WaterLevels == null ||
                chunk.Elevations.Count == 0 || chunk.WaterLevels.Count == 0)
                return true; // Missing data - assume water

            var index = chunk.GetIndex(tile);
            if (index < 0 || index >= chunk.Elevations.Count || index >= chunk.WaterLevels.Count)
                return true; // Out of bounds - assume water

            return chunk.WaterLevels[index] > chunk.Elevations[index];
        }

        // ============================================================
        // LAND POSITION CHECKS
        // ============================================================

        public bool IsPositionInBounds(Vector3 worldPos)
        {
            // No bounds filter when area bounds have zero size (not configured)
            if (_areaBounds.size.x <= 0f && _areaBounds.size.z <= 0f)
                return true;

            return worldPos.x >= _areaBounds.min.x && worldPos.x <= _areaBounds.max.x &&
                   worldPos.z >= _areaBounds.min.z && worldPos.z <= _areaBounds.max.z;
        }

        /// <summary>
        /// Check if position is on land (with logging).
        /// </summary>
        public bool IsPositionOnLand(Vector3 position)
        {
            // Ensure terrain data is cached
            EnsureTerrainDataCached();

            if (_cachedTerrainMapData == null || _cachedTerrainMapData.Hexes == null || _cachedTerrainMapData.Hexes.Count == 0)
                return true; // No data, assume land

            // Use the same coordinate conversion as the shader (GlobalWorldMapUtils.cginc)
            var worldXZ = new Vector2(position.x, position.z);

            // WorldToHex: convert world position to axial hex coordinates
            var axial = WorldToHex(worldXZ, _cachedHexSize, _cachedWorldOffset);

            // HexToOffset: convert axial to offset coordinates for texture sampling
            var offset = HexToOffset(axial);

            // Convert offset to pixel coordinates
            // Shader: uv = (offset + 0.5) * texelSize, then samples texture
            // Since texture size = megaHexWidth, pixel = offset + 0.5 (rounded down)
            var pixelX = (int)Mathf.Floor(offset.x + 0.5f);
            var pixelY = (int)Mathf.Floor(offset.y + 0.5f);

            // Calculate array index (texture is stored row-major)
            var idx = pixelX + pixelY * _cachedMegaHexWidth;

            _landCheckCount++;

            // Bounds check
            if (idx < 0 || idx >= _cachedTerrainMapData.Hexes.Count ||
                pixelX < 0 || pixelX >= _cachedMegaHexWidth ||
                pixelY < 0 || pixelY >= _cachedMegaHexWidth)
            {
                _outOfBoundsCount++;
                return true; // Assume land if out of bounds
            }

            var landType = _cachedTerrainMapData.Hexes[idx].LandType;
            var isLand = landType == (byte)GlobalHexTypeCode.Land;

            if (isLand)
                _landFoundCount++;
            else
                _waterFoundCount++;

            return isLand;
        }

        /// <summary>
        /// Raw land check without logging (for batch checking).
        /// </summary>
        public bool IsPositionOnLandRaw(Vector3 position)
        {
            if (_cachedTerrainMapData == null || _cachedTerrainMapData.Hexes == null)
                return true;

            var worldXZ = new Vector2(position.x, position.z);
            var axial = WorldToHex(worldXZ, _cachedHexSize, _cachedWorldOffset);
            var offset = HexToOffset(axial);

            var pixelX = (int)Mathf.Floor(offset.x + 0.5f);
            var pixelY = (int)Mathf.Floor(offset.y + 0.5f);
            var idx = pixelX + pixelY * _cachedMegaHexWidth;

            if (idx < 0 || idx >= _cachedTerrainMapData.Hexes.Count ||
                pixelX < 0 || pixelX >= _cachedMegaHexWidth ||
                pixelY < 0 || pixelY >= _cachedMegaHexWidth)
            {
                return true;
            }

            return _cachedTerrainMapData.Hexes[idx].LandType == (byte)GlobalHexTypeCode.Land;
        }

        // ============================================================
        // POSITION FINDING
        // ============================================================

        /// <summary>
        /// Compute a placement position for a chunk, finding valid land if needed.
        /// </summary>
        public Vector3 ComputePlacementPosition(Vector2Int chunkCoord, out bool foundLand)
        {
            var snapToCenter = _settings?.SnapToChunkCenter ?? true;
            var preferredPos = ChunkToWorldPosition(chunkCoord, snapToCenter);

            // If preferred position is on land, use it
            if (IsPositionOnLand(preferredPos))
            {
                foundLand = true;
                return preferredPos;
            }

            // Otherwise, search for closest valid land position within the chunk
            return FindClosestLandPositionInChunk(chunkCoord, preferredPos, out foundLand);
        }

        /// <summary>
        /// Find the closest land position within a chunk.
        /// </summary>
        public Vector3 FindClosestLandPositionInChunk(Vector2Int chunkCoord, Vector3 preferredPos, out bool foundLand)
        {
            var chunkCoords = new ChunkCoordinates((short)chunkCoord.x, (short)chunkCoord.y, Dimensions.OVERWORLD);
            var centerLargeHex = chunkCoords.CenterLargeTile();
            var centerPos = centerLargeHex.CenterTile.ToCenterPosition(addFloatingOriginOffset: false);

            // Search in expanding rings from center
            var bestPos = Vector3.zero;
            var bestDistSq = float.MaxValue;
            foundLand = false;

            // Sample positions in a grid pattern within the chunk
            const int gridSteps = 8;
            var stepX = HexMetrics.ChunkWidth / gridSteps;
            var stepZ = HexMetrics.ChunkHeight / gridSteps;

            for (var gz = -gridSteps / 2; gz <= gridSteps / 2; gz++)
            {
                for (var gx = -gridSteps / 2; gx <= gridSteps / 2; gx++)
                {
                    var testPos = new Vector3(
                        centerPos.x + gx * stepX,
                        centerPos.y,
                        centerPos.z + gz * stepZ
                    );

                    if (IsPositionOnLand(testPos))
                    {
                        var dx = testPos.x - preferredPos.x;
                        var dz = testPos.z - preferredPos.z;
                        var distSq = dx * dx + dz * dz;

                        if (distSq < bestDistSq)
                        {
                            bestDistSq = distSq;
                            bestPos = testPos;
                            foundLand = true;
                        }
                    }
                }
            }

            return bestPos;
        }

        /// <summary>
        /// Find a position further inland (away from water) within the chunk area.
        /// </summary>
        public Vector3 FindInlandPosition(Vector2Int chunkCoord, Vector3 currentPos, out bool foundInland)
        {
            var chunkCoords = new ChunkCoordinates((short)chunkCoord.x, (short)chunkCoord.y, Dimensions.OVERWORLD);
            var centerLargeHex = chunkCoords.CenterLargeTile();
            var centerPos = centerLargeHex.CenterTile.ToCenterPosition(addFloatingOriginOffset: false);

            // Search in a wider grid pattern to find inland positions
            var bestPos = Vector3.zero;
            var bestWaterDist = -1f;
            foundInland = false;

            // Search area slightly larger than chunk to find inland positions
            const int gridSteps = 10;
            var stepX = HexMetrics.ChunkWidth / gridSteps;
            var stepZ = HexMetrics.ChunkHeight / gridSteps;

            for (var gz = -gridSteps; gz <= gridSteps; gz++)
            {
                for (var gx = -gridSteps; gx <= gridSteps; gx++)
                {
                    var testPos = new Vector3(
                        centerPos.x + gx * stepX,
                        centerPos.y,
                        centerPos.z + gz * stepZ
                    );

                    // Must be on land
                    if (!IsPositionOnLandRaw(testPos))
                        continue;

                    // Calculate distance to original chunk center (prefer closer positions)
                    var dx = testPos.x - centerPos.x;
                    var dz = testPos.z - centerPos.z;
                    var distToCenter = Mathf.Sqrt(dx * dx + dz * dz);

                    // Estimate water distance (negative = closer to center is better)
                    var waterDist = -distToCenter;

                    if (waterDist > bestWaterDist)
                    {
                        bestWaterDist = waterDist;
                        bestPos = testPos;
                        foundInland = true;
                    }
                }
            }

            return foundInland ? bestPos : currentPos;
        }

        // ============================================================
        // DIAGNOSTICS
        // ============================================================

        public void LogLandCheckStats()
        {
            Debug.Log($"[TerrainQueryService] Land checks: {_landCheckCount} total, " +
                      $"land: {_landFoundCount}, water: {_waterFoundCount}, outOfBounds: {_outOfBoundsCount}");
            _landCheckCount = 0;
            _waterFoundCount = 0;
            _landFoundCount = 0;
            _outOfBoundsCount = 0;
        }

        /// <summary>
        /// Log minimum distance info.
        /// </summary>
        public void LogMinDistanceInfo(int existingBuildingCount)
        {
            if (_settings == null) return;

            Debug.Log($"[TerrainQueryService] MinPointSpacing: {_settings.MinPointSpacing:F1}");

            if (_settings.MinDistanceFromBuildings > 0)
            {
                var buildingDistance = _settings.MinDistanceFromBuildings * 2f * HexMetrics.TerrainInnerRadius;
                Debug.Log($"[TerrainQueryService] MinBuildingDistance: {_settings.MinDistanceFromBuildings} large hexes = {buildingDistance:F0} world units " +
                          $"(applies to {existingBuildingCount} buildings)");
            }
        }
    }
}