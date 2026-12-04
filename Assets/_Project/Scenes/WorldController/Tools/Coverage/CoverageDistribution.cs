using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Unity.Collections;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Calculates coverage-based point distribution using greedy set cover algorithm.
    /// </summary>
    public class CoverageDistribution
    {
        /// <summary>
        /// Global singleton instance, initialized in T_WorldController.Init().
        /// Consumers (T_NoiseAreaTool, T_ChunkPaintTool, T_BuildingPlacementPanel, etc.)
        /// access this directly instead of going through T_NoiseAreaTool.
        /// </summary>
        public static CoverageDistribution Instance { get; set; }

        /// <summary>
        /// Static progress event for long-running operations (land detection, empire generation).
        /// Fires values from 0 (started) to 1 (complete). Panels subscribe to display progress bars.
        /// </summary>
        public static event Action<float> OnProgress;

        // === Inputs ===
        public Bounds AreaBounds { get; set; }
        public CoverageSettings Settings { get; set; } = new();

        // === Outputs (read-only) ===
        public int LandChunkCount => _globalLandChunks.Count > 0 ? _globalLandChunks.Count : _landChunks.Count;
        public float CoveragePercent { get; private set; }
        public int ExistingBuildingCount => _existingBuildingPositions.Count;
        public int ExistingClaimCount => _existingClaimPositions.Count;
        public IReadOnlyList<Vector3> GeneratedPoints => _coveragePoints;
        public IReadOnlyList<Vector2Int> GeneratedChunks => _coverageChunks;
        public IReadOnlyList<Vector3> ExistingBuildingPositions => _existingBuildingPositions;
        public IReadOnlyList<Vector3> ExistingClaimPositions => _existingClaimPositions;
        public IReadOnlyCollection<Vector3> LandChunkCenters => _landChunkCenters;

        /// <summary>
        /// Set of land chunk coordinates (for filtering empires by land ownership).
        /// </summary>
        public IReadOnlyCollection<Vector2Int> LandChunksSet => _globalLandChunks.Count > 0 ? _globalLandChunks : _landChunks;

        /// <summary>
        /// Order in which points were placed (for animation/debugging).
        /// </summary>
        public IReadOnlyList<Vector3> ExpansionSequence => _expansionSequence;

        /// <summary>
        /// Empire expansion tree (for EmpireGrowth algorithm).
        /// </summary>
        public EmpireExpansionTree EmpireTree => _empireTree;

        /// <summary>
        /// Expansion history for replay (for EmpireGrowth algorithm).
        /// </summary>
        public ExpansionHistory EmpireHistory => _expansionHistory;

        // ============================================================
        // CONSTRUCTOR
        // ============================================================

        public CoverageDistribution()
        {
            _cleanup = new TerritoryCleanup(_terrain, Settings);
            _wars = new EmpireWarSimulator(_terrain, _cleanup, Settings);
            _exporter = new EmpireMapExporter(_terrain);
        }

        /// <summary>
        /// Generate GlobalEmpireMapData from the empire tree for display in the game's empire renderer.
        /// Uses ChunkWidthMegaHex=10 to match WorldMapClient's EmpireMapperSettings.
        /// </summary>
        /// <returns>GlobalEmpireMapData ready to pass to GlobalWorldMapRenderer.UpdateEmpireMapData()</returns>
        public GlobalEmpireMapData GenerateGlobalEmpireMapData()
        {
            return _exporter.GenerateGlobalEmpireMapData(_empireTree);
        }

        /// <summary>
        /// Inject an externally-built empire tree (e.g. from live DB data) so that all
        /// visualization layers (gizmos, yellow dots, map fill) work identically to the
        /// generated coverage output.
        /// </summary>
        public void SetEmpireTreeFromExternal(
            EmpireExpansionTree tree,
            List<Vector3> points,
            List<Vector2Int> chunks)
        {
            _empireTree = tree;

            _coveragePoints.Clear();
            _coveragePoints.AddRange(points);

            _coverageChunks.Clear();
            _coverageChunks.AddRange(chunks);

            _chunkToPointIndex.Clear();
            for (int i = 0; i < chunks.Count; i++)
                _chunkToPointIndex[chunks[i]] = i;
        }

        /// <summary>
        /// Ensure terrain map data is cached (needed for land type lookup in empire map export).
        /// </summary>
        public void EnsureTerrainDataCached() => _terrain.EnsureTerrainDataCached();

        /// <summary>
        /// Compute ChunkWorldSize from externally provided chunks if not already set by Calculate().
        /// Finds two cardinal-adjacent chunks and measures the world-space distance between them.
        /// </summary>
        public void EnsureChunkWorldSize(HashSet<Vector2Int> knownChunks)
        {
            // Already computed by a previous Calculate() call, so use two known-land chunks for accuracy
            if (_landChunks.Count > 0 || _globalLandChunks.Count > 0) return;

            bool foundX = false, foundZ = false;
            foreach (var chunk in knownChunks)
            {
                if (!foundX)
                {
                    var neighbor = new Vector2Int(chunk.x + 1, chunk.y);
                    if (knownChunks.Contains(neighbor))
                    {
                        var dist = Mathf.Abs(ChunkToWorldPosition(neighbor).x - ChunkToWorldPosition(chunk).x);
                        if (dist > 1f) { ChunkWorldSizeX = dist; foundX = true; }
                    }
                }
                if (!foundZ)
                {
                    var neighbor = new Vector2Int(chunk.x, chunk.y + 1);
                    if (knownChunks.Contains(neighbor))
                    {
                        var dist = Mathf.Abs(ChunkToWorldPosition(neighbor).z - ChunkToWorldPosition(chunk).z);
                        if (dist > 1f) { ChunkWorldSizeZ = dist; foundZ = true; }
                    }
                }
                if (foundX && foundZ) break;
            }
            ChunkWorldSize = Mathf.Max(ChunkWorldSizeX, ChunkWorldSizeZ);
        }

        /// <summary>
        /// Chunk to territory point index mapping (for visualization with landmass connectivity).
        /// </summary>
        public IReadOnlyDictionary<Vector2Int, int> ChunkToPointIndex => _chunkToPointIndex;

        /// <summary>
        /// Get the bounds of the chunk grid.
        /// </summary>
        public (Vector2Int min, Vector2Int max) GetChunkBounds()
        {
            var chunks = _globalLandChunks.Count > 0 ? (IReadOnlyCollection<Vector2Int>)_globalLandChunks : _landChunks;
            if (chunks.Count == 0)
                return (Vector2Int.zero, Vector2Int.zero);

            var minX = int.MaxValue;
            var minY = int.MaxValue;
            var maxX = int.MinValue;
            var maxY = int.MinValue;

            foreach (var chunk in chunks)
            {
                minX = Mathf.Min(minX, chunk.x);
                minY = Mathf.Min(minY, chunk.y);
                maxX = Mathf.Max(maxX, chunk.x);
                maxY = Mathf.Max(maxY, chunk.y);
            }

            return (new Vector2Int(minX, minY), new Vector2Int(maxX, maxY));
        }

        /// <summary>
        /// Cached world-space size of one chunk (distance between adjacent chunk centers).
        /// Computed once during Calculate() so gizmo drawing doesn't depend on dictionary ordering.
        /// ChunkWorldSizeX/Z track the per-axis sizes since hex chunks are not square.
        /// </summary>
        public float ChunkWorldSize { get; private set; } = 100f;
        public float ChunkWorldSizeX { get; private set; } = 100f;
        public float ChunkWorldSizeZ { get; private set; } = 100f;

        /// <summary>
        /// Convert chunk coordinate to world position (public accessor).
        /// </summary>
        public Vector3 GetChunkWorldPosition(Vector2Int chunk) => ChunkToWorldPosition(chunk);

        // === Services ===
        private readonly TerrainQueryService _terrain = new();
        private readonly TerritoryCleanup _cleanup;
        private readonly EmpireWarSimulator _wars;
        private readonly EmpireMapExporter _exporter;

        // === Internal Data ===
        private readonly HashSet<Vector2Int> _landChunks = new();
        private readonly HashSet<Vector2Int> _inlandWaterChunks = new();
        private readonly HashSet<Vector2Int> _chunksWithInlandWaterTiles = new();
        private readonly Dictionary<Vector2Int, float> _chunkAverageElevation = new();
        private readonly List<Vector3> _existingBuildingPositions = new();
        private readonly List<Vector3> _existingClaimPositions = new();
        private readonly List<Vector3> _coveragePoints = new();
        private readonly List<Vector2Int> _coverageChunks = new();
        private readonly Dictionary<Vector2Int, int> _chunkToPointIndex = new();
        private readonly Dictionary<Vector2Int, int> _chunkToLandmassId = new();
        private readonly List<Vector3> _landChunkCenters = new();

        // Expansion sequence for animation playback
        private readonly List<Vector3> _expansionSequence = new();

        // Landmasses for organic expansion seed detection
        private readonly List<HashSet<Vector2Int>> _landmasses = new();

        // Empire Growth algorithm data
        private EmpireExpansionTree _empireTree;
        private ExpansionHistory _expansionHistory;
        private System.Random _empireRandom;

        // Cached placement positions (computed once per chunk)
        private readonly Dictionary<Vector2Int, Vector3> _cachedPlacementPositions = new();
        private readonly HashSet<Vector2Int> _validPlacementChunks = new();

        // Cache for empire border interior chunks (cleared per placement pass)
        private Dictionary<EmpireExpansionTree.Node, HashSet<Vector2Int>> _empireBorderInteriorCache;

        // Flat terrain grid for O(1) lookups during flood fill (NativeArrays, must be disposed)
        private ChunkTerrainGrid _grid;

        // Per-region empire trees (populated during per-region processing)
        private readonly List<(int regionId, EmpireExpansionTree tree)> _regionEmpireTrees = new();

        // Global land chunks accumulated across all regions (for public API after per-region processing)
        private readonly HashSet<Vector2Int> _globalLandChunks = new();

        // Cardinal direction offsets for inlined neighbor iteration (avoids IEnumerable/yield overhead)
        private static readonly int[] _dx4 = { 1, -1, 0, 0 };
        private static readonly int[] _dy4 = { 0, 0, 1, -1 };

        /// <summary>
        /// Describes a region that overlaps with AreaBounds, with clipped chunk bounds.
        /// </summary>
        private struct RegionWorkItem
        {
            public int RegionId;
            public DbConnection Connection;
            public Vector2Int ChunkMin; // Clipped to AreaBounds intersection
            public Vector2Int ChunkMax; // Clipped to AreaBounds intersection
        }

        // ============================================================
        // PUBLIC API
        // ============================================================

        /// <summary>
        /// Detect land chunks within the area bounds.
        /// </summary>
        public void DetectLandChunks()
        {
            OnProgress?.Invoke(0f);

            _landChunks.Clear();
            _inlandWaterChunks.Clear();
            _chunksWithInlandWaterTiles.Clear();
            _chunkAverageElevation.Clear();
            _landChunkCenters.Clear();

            // Ensure terrain service is initialized.
            // If no area bounds configured, use world-spanning bounds so all chunks pass.
            var bounds = AreaBounds;
            if (bounds.size.x <= 0f && bounds.size.z <= 0f)
                bounds = new Bounds(Vector3.zero, new Vector3(1000000f, 10000f, 1000000f));
            _terrain.Initialize(bounds, Settings);

            DetectLandFromTerrainChunks();

            OnProgress?.Invoke(0.9f);

            // Populate land chunk centers for visualization
            foreach (var chunk in _landChunks)
            {
                _landChunkCenters.Add(_terrain.ChunkToWorldPosition(chunk));
            }

            // Update services with new land chunks and elevation data
            _terrain.SetCachedAverageElevations(_chunkAverageElevation);
            _cleanup.SetLandChunks(_landChunks);
            _wars.SetLandChunks(_landChunks);
            _wars.SetChunksWithInlandWaterTiles(_chunksWithInlandWaterTiles);

            Debug.Log($"[CoverageDistribution] Detected {_landChunks.Count} land chunks ({_inlandWaterChunks.Count} inland water) in area");

            OnProgress?.Invoke(1f);
        }

        /// <summary>
        /// Detect existing buildings within the area bounds.
        /// Requires building_state and location_state to be subscribed (heavy tables).
        /// Call EnsureHeavyTablesForBuildingDetection() first to subscribe on-demand.
        /// </summary>
        public void DetectExistingBuildings()
        {
            _existingBuildingPositions.Clear();

            var regionCount = T_WorldControllerConnection.SpacetimeDbNetworkManager?.RegionConnections?.Count ?? 0;
            Debug.Log($"[CoverageDistribution] DetectExistingBuildings: {regionCount} region connections");

            var totalBuildings = 0;
            var buildingsWithLocation = 0;
            var buildingsInBounds = 0;

            foreach (var regionConn in T_WorldControllerConnection.SpacetimeDbNetworkManager.RegionConnections)
            {
                var conn = regionConn.Value.Connection as DbConnection;
                if (conn == null)
                {
                    Debug.LogWarning($"[CoverageDistribution] Region {regionConn.Key}: connection is null");
                    continue;
                }

                var buildingCount = 0;
                foreach (var building in conn.Db.BuildingState.Iter())
                {
                    buildingCount++;
                    totalBuildings++;

                    var location = conn.Db.LocationState.EntityId.Find(building.EntityId);
                    if (location == null)
                    {
                        // No location - this is expected if location_state isn't subscribed
                        continue;
                    }

                    // Skip non-overworld buildings (interiors, etc.)
                    if (location.Dimension != Dimensions.OVERWORLD)
                        continue;

                    buildingsWithLocation++;

                    var worldPos = location.SmallHexTileCoordinates.ToCenterPosition(addFloatingOriginOffset: false);

                    // Check if within area bounds
                    if (IsPositionInBounds(worldPos))
                    {
                        _existingBuildingPositions.Add(worldPos);
                        buildingsInBounds++;
                    }
                }

                Debug.Log($"[CoverageDistribution] Region {regionConn.Key}: {buildingCount} buildings in BuildingState");
            }

            Debug.Log($"[CoverageDistribution] Buildings: {totalBuildings} total, {buildingsWithLocation} with location, {buildingsInBounds} in bounds");

            if (totalBuildings > 0 && buildingsWithLocation == 0)
            {
                Debug.LogWarning("[CoverageDistribution] NO buildings have locations! Make sure 'location_state' table is subscribed.");
            }
        }

        /// <summary>
        /// Detect existing player claims within the area bounds.
        /// Uses ClaimLocalState.Location (claim center) which is always subscribed.
        /// </summary>
        public void DetectExistingClaims()
        {
            _existingClaimPositions.Clear();

            var regionCount = T_WorldControllerConnection.SpacetimeDbNetworkManager?.RegionConnections?.Count ?? 0;
            Debug.Log($"[CoverageDistribution] DetectExistingClaims: {regionCount} region connections");

            var totalClaims = 0;
            var claimsWithLocation = 0;
            var claimsInBounds = 0;

            foreach (var regionConn in T_WorldControllerConnection.SpacetimeDbNetworkManager.RegionConnections)
            {
                var conn = regionConn.Value.Connection as DbConnection;
                if (conn == null)
                {
                    Debug.LogWarning($"[CoverageDistribution] Region {regionConn.Key}: connection is null");
                    continue;
                }

                foreach (var claim in conn.Db.ClaimLocalState.Iter())
                {
                    totalClaims++;

                    if (claim.Location == null)
                        continue;

                    // Skip non-overworld claims (interiors, etc.)
                    if (claim.Location.Dimension != Dimensions.OVERWORLD)
                        continue;

                    claimsWithLocation++;

                    var worldPos = claim.Location.Coordinates.ToCenterPosition(addFloatingOriginOffset: false);

                    if (IsPositionInBounds(worldPos))
                    {
                        _existingClaimPositions.Add(worldPos);
                        claimsInBounds++;
                    }
                }

                Debug.Log($"[CoverageDistribution] Region {regionConn.Key}: {totalClaims} claims in ClaimLocalState");
            }

            Debug.Log($"[CoverageDistribution] Claims: {totalClaims} total, {claimsWithLocation} with location, {claimsInBounds} in bounds");
        }

        /// <summary>
        /// Determine which regions overlap with AreaBounds.
        /// Returns work items with chunk bounds clipped to the intersection.
        /// </summary>
        private List<RegionWorkItem> GetOverlappingRegions()
        {
            var result = new List<RegionWorkItem>();
            var regionConnections = T_WorldControllerConnection.SpacetimeDbNetworkManager?.RegionConnections;
            if (regionConnections == null) return result;

            foreach (var regionConn in regionConnections)
            {
                var conn = regionConn.Value.Connection as DbConnection;
                if (conn == null) continue;

                var regionState = conn.Db.WorldRegionState.Id.Find(0);
                if (regionState == null) continue;

                // Get region chunk bounds
                var regionChunkMin = new Vector2Int(regionState.RegionMinChunkX, regionState.RegionMinChunkZ);
                var regionChunkMax = new Vector2Int(regionState.RegionMaxChunkX, regionState.RegionMaxChunkZ);

                // Convert region chunk bounds to world-space for intersection test
                var regionWorldMin = ChunkToWorldPosition(regionChunkMin);
                var regionWorldMax = ChunkToWorldPosition(regionChunkMax);

                // Build a Bounds for the region in world space
                var regionCenter = (regionWorldMin + regionWorldMax) * 0.5f;
                regionCenter.y = AreaBounds.center.y; // Match vertical center
                var regionSize = new Vector3(
                    Mathf.Abs(regionWorldMax.x - regionWorldMin.x),
                    AreaBounds.size.y, // Match vertical extent
                    Mathf.Abs(regionWorldMax.z - regionWorldMin.z));
                var regionBounds = new Bounds(regionCenter, regionSize);

                // Check if region overlaps with AreaBounds
                if (!AreaBounds.Intersects(regionBounds)) continue;

                // Clip: find the chunk sub-range within this region that falls inside AreaBounds
                // We use the full region bounds since IsPositionInBounds will filter per-chunk anyway.
                // But we can narrow the iteration range by converting AreaBounds corners to chunk coords.
                var clippedMin = regionChunkMin;
                var clippedMax = regionChunkMax;

                result.Add(new RegionWorkItem
                {
                    RegionId = regionConn.Key,
                    Connection = conn,
                    ChunkMin = clippedMin,
                    ChunkMax = clippedMax
                });
            }

            Debug.Log($"[CoverageDistribution] AreaBounds overlaps {result.Count} region(s): " +
                      $"[{string.Join(", ", result.Select(r => r.RegionId))}]");
            return result;
        }

        /// <summary>
        /// Calculate coverage points using greedy set cover algorithm.
        /// Processes each overlapping region independently, then merges results.
        /// </summary>
        public void Calculate()
        {
            var totalSw = System.Diagnostics.Stopwatch.StartNew();

            _coveragePoints.Clear();
            _coverageChunks.Clear();
            _chunkToPointIndex.Clear();
            _cachedPlacementPositions.Clear();
            _validPlacementChunks.Clear();
            _expansionSequence.Clear();
            _landChunks.Clear();
            _inlandWaterChunks.Clear();
            _chunksWithInlandWaterTiles.Clear();
            _chunkAverageElevation.Clear();
            _landChunkCenters.Clear();
            _landmasses.Clear();
            _chunkToLandmassId.Clear();
            _regionEmpireTrees.Clear();
            _globalLandChunks.Clear();
            _terrain.ClearCache();

            // EmpireGrowth requires land-aware mode
            if (!Settings.LandAwareMode)
            {
                Debug.LogWarning("[CoverageDistribution] EmpireGrowth requires LandAwareMode - enabling automatically");
                Settings.LandAwareMode = true;
            }

            // Initialize terrain service with area bounds early so IsPositionInBounds works during land detection
            _terrain.Initialize(AreaBounds, Settings);

            // ============================================
            // GLOBAL SETUP: Detect buildings/claims from ALL regions
            // (cross-region distance checks need global data)
            // ============================================
            if (Settings.MinDistanceFromBuildings > 0 && _existingBuildingPositions.Count == 0)
            {
                DetectExistingBuildings();
            }
            if (Settings.MinDistanceFromClaims > 0 && _existingClaimPositions.Count == 0)
            {
                DetectExistingClaims();
            }

            // ============================================
            // DETERMINE OVERLAPPING REGIONS
            // ============================================
            var regions = GetOverlappingRegions();
            if (regions.Count == 0)
            {
                Debug.LogWarning("[CoverageDistribution] No overlapping regions found; WorldRegionState data may not be loaded yet.");
                CoveragePercent = 0f;
                return;
            }

            // ============================================
            // PER-REGION PROCESSING
            // ============================================
            var totalLandChunks = 0;

            // Accumulators for merging per-region results
            var allCoveragePoints = new List<Vector3>();
            var allCoverageChunks = new List<Vector2Int>();
            var allChunkToPointIndex = new Dictionary<Vector2Int, int>();
            var allExpansionSequence = new List<Vector3>();
            var allLandChunkCenters = new List<Vector3>();

            // Merged empire tree that combines all regions
            var mergedTree = new EmpireExpansionTree();
            var mergedHistory = new ExpansionHistory();

            OnProgress?.Invoke(0f);

            var regionTotal = regions.Count;
            var regionIdx = 0;
            foreach (var region in regions)
            {
                Debug.Log($"[CoverageDistribution] === Processing Region {region.RegionId} ===");
                var regionSw = System.Diagnostics.Stopwatch.StartNew();

                // --- Clear per-region working data ---
                _landChunks.Clear();
                _inlandWaterChunks.Clear();
                _chunksWithInlandWaterTiles.Clear();
                _chunkAverageElevation.Clear();
                _landChunkCenters.Clear();
                _cachedPlacementPositions.Clear();
                _validPlacementChunks.Clear();
                _chunkToLandmassId.Clear();
                _landmasses.Clear();
                _terrain.ClearCache();

                // --- Detect land for this region ---
                DetectLandFromRegion(region);

                if (_landChunks.Count == 0)
                {
                    Debug.Log($"[CoverageDistribution] Region {region.RegionId}: no land chunks, skipping");
                    continue;
                }

                // Accumulate into global land chunks set
                foreach (var chunk in _landChunks)
                {
                    _globalLandChunks.Add(chunk);
                }

                // Populate land chunk centers for visualization
                foreach (var chunk in _landChunks)
                {
                    _landChunkCenters.Add(_terrain.ChunkToWorldPosition(chunk));
                }
                allLandChunkCenters.AddRange(_landChunkCenters);

                // Initialize services with current region's land chunks
                _terrain.Initialize(AreaBounds, Settings);
                _terrain.SetCachedAverageElevations(_chunkAverageElevation);
                _cleanup.SetLandChunks(_landChunks);
                _wars.SetLandChunks(_landChunks);
                _wars.SetChunksWithInlandWaterTiles(_chunksWithInlandWaterTiles);
                _terrain.EnsureTerrainDataCached();

                totalLandChunks += _landChunks.Count;

                // --- Build terrain grid for this region ---
                _grid = ChunkTerrainGrid.Build(
                    _landChunks, _inlandWaterChunks, _chunksWithInlandWaterTiles,
                    _terrain, Settings.BiomeCosts, Settings.UseBiomeCosts);

                try
                {
                    // Pre-compute placement positions
                    PrecomputePlacementPositions();

                    // Identify landmasses within this region
                    IdentifyLandmasses();

                    // Run empire growth for this region
                    // (creates its own _empireTree, _expansionHistory, 
                    //  and populates _coveragePoints/Chunks/ChunkToPointIndex)
                    CalculateEmpireGrowth();

                    // Store this region's empire tree
                    _regionEmpireTrees.Add((region.RegionId, _empireTree));

                    // --- Merge this region's results into accumulators ---
                    // Offset point indices by current accumulator size
                    var pointOffset = allCoveragePoints.Count;
                    allCoveragePoints.AddRange(_coveragePoints);
                    allCoverageChunks.AddRange(_coverageChunks);
                    allExpansionSequence.AddRange(_expansionSequence);

                    foreach (var kvp in _chunkToPointIndex)
                    {
                        allChunkToPointIndex[kvp.Key] = kvp.Value + pointOffset;
                    }

                    // Merge empire tree nodes into the merged tree
                    // Re-index node IDs to be globally unique
                    var nodeOffset = mergedTree.AllNodes.Count;
                    foreach (var node in _empireTree.AllNodes)
                    {
                        node.Id += nodeOffset;
                        mergedTree.AllNodes.Add(node);
                    }
                    foreach (var mother in _empireTree.MotherNodes)
                    {
                        mergedTree.MotherNodes.Add(mother);
                    }
                    foreach (var kvp in _empireTree.ChunkToEmpire)
                    {
                        mergedTree.ChunkToEmpire[kvp.Key] = kvp.Value;
                    }
                    foreach (var kvp in _empireTree.ChunkParentMap)
                    {
                        mergedTree.ChunkParentMap[kvp.Key] = kvp.Value;
                    }
                    mergedTree.ExpansionOrder.AddRange(_empireTree.ExpansionOrder);
                    mergedTree.SpawnPaths.AddRange(_empireTree.SpawnPaths);
                    foreach (var chokepoint in _empireTree.ChokepointChunks)
                    {
                        mergedTree.ChokepointChunks.Add(chokepoint);
                    }

                    // Merge expansion history frames (for animation playback)
                    // Re-index FrameIndex and empire IDs to match merged tree
                    if (_expansionHistory?.Frames != null)
                    {
                        var frameOffset = mergedHistory.Frames.Count;
                        foreach (var frame in _expansionHistory.Frames)
                        {
                            mergedHistory.Frames.Add(new ExpansionHistory.HistoryFrame
                            {
                                FrameIndex = frame.FrameIndex + frameOffset,
                                ChunkClaimed = frame.ChunkClaimed,
                                OwnerEmpireId = frame.OwnerEmpireId + nodeOffset,
                                PreviousOwnerId = frame.PreviousOwnerId >= 0 ? frame.PreviousOwnerId + nodeOffset : -1,
                                EventType = frame.EventType,
                                IsNewEmpire = frame.IsNewEmpire,
                                NewEmpireLocation = frame.NewEmpireLocation,
                                OldCapitalPosition = frame.OldCapitalPosition,
                                NewCapitalPosition = frame.NewCapitalPosition
                            });
                        }
                    }

                    regionSw.Stop();
                    Debug.Log($"[CoverageDistribution] Region {region.RegionId}: " +
                              $"{_landChunks.Count} land chunks, {_empireTree.AllNodes.Count} empires, " +
                              $"{allCoveragePoints.Count} total points so far, {regionSw.ElapsedMilliseconds}ms");
                }
                finally
                {
                    // Dispose NativeArrays for this region
                    _grid?.Dispose();
                    _grid = null;
                }

                regionIdx++;
                OnProgress?.Invoke(0.9f * regionIdx / regionTotal);
            }

            // ============================================
            // GLOBAL FINALIZE: merge accumulators into instance fields
            // ============================================
            _coveragePoints.Clear();
            _coveragePoints.AddRange(allCoveragePoints);
            _coverageChunks.Clear();
            _coverageChunks.AddRange(allCoverageChunks);
            _chunkToPointIndex.Clear();
            foreach (var kvp in allChunkToPointIndex)
                _chunkToPointIndex[kvp.Key] = kvp.Value;
            _expansionSequence.Clear();
            _expansionSequence.AddRange(allExpansionSequence);
            _landChunkCenters.Clear();
            _landChunkCenters.AddRange(allLandChunkCenters);

            // Set the merged empire tree as the public-facing tree
            _empireTree = mergedTree;
            _expansionHistory = mergedHistory;

            var globalLandCount = _globalLandChunks.Count;
            CoveragePercent = globalLandCount > 0
                ? (_chunkToPointIndex.Count / (float)globalLandCount) * 100f
                : 0f;

            // Compute chunk world size from two cardinal-adjacent land chunks (cached for gizmo drawing)
            ComputeChunkWorldSize();

            totalSw.Stop();
            Debug.Log($"[CoverageDistribution] Completed {regions.Count} region(s): " +
                      $"{_coveragePoints.Count} points, {CoveragePercent:F1}% coverage, " +
                      $"{globalLandCount} total land chunks, {totalSw.ElapsedMilliseconds}ms total");

            OnProgress?.Invoke(1f);
        }

        /// <summary>
        /// Clear all calculated data.
        /// </summary>
        public void Clear()
        {
            _landChunks.Clear();
            _inlandWaterChunks.Clear();
            _chunksWithInlandWaterTiles.Clear();
            _chunkAverageElevation.Clear();
            _landChunkCenters.Clear();
            _existingBuildingPositions.Clear();
            _coveragePoints.Clear();
            _coverageChunks.Clear();
            _chunkToPointIndex.Clear();
            _chunkToLandmassId.Clear();
            _cachedPlacementPositions.Clear();
            _validPlacementChunks.Clear();
            _expansionSequence.Clear();
            _landmasses.Clear();
            _regionEmpireTrees.Clear();
            _globalLandChunks.Clear();
            _terrain.ClearCache();
            CoveragePercent = 0f;

            // Safety net: dispose terrain grid NativeArrays if still alive
            _grid?.Dispose();
            _grid = null;
        }

        // ============================================================
        // LAND DETECTION
        // ============================================================

        /// <summary>
        /// Detect land chunks from ALL region connections (legacy all-at-once path).
        /// </summary>
        private void DetectLandFromTerrainChunks()
        {
            var regionConnections = T_WorldControllerConnection.SpacetimeDbNetworkManager?.RegionConnections;
            if (regionConnections == null) return;

            var chunksWithAnyLand = new Dictionary<Vector2Int, float>();

            var regionCount = regionConnections.Count;
            var regionIndex = 0;
            foreach (var regionConn in regionConnections)
            {
                var conn = regionConn.Value.Connection as DbConnection;
                if (conn == null) continue;

                DetectLandFromRegionConnection(conn, chunksWithAnyLand);

                regionIndex++;
                // Land detection is 0-80% of the overall DetectLandChunks progress
                OnProgress?.Invoke(0.8f * regionIndex / regionCount);
            }

            // Edge detection pass is 80-90%
            RunEdgeDetectionPass(chunksWithAnyLand);
        }

        /// <summary>
        /// Detect land chunks from a single region connection.
        /// Used by per-region processing path.
        /// </summary>
        private void DetectLandFromRegion(RegionWorkItem region)
        {
            var chunksWithAnyLand = new Dictionary<Vector2Int, float>();
            DetectLandFromRegionConnection(region.Connection, chunksWithAnyLand);
            RunEdgeDetectionPass(chunksWithAnyLand);
        }

        /// <summary>
        /// Core land detection for a single DB connection.
        /// Populates _landChunks and fills chunksWithAnyLand for edge detection.
        /// </summary>
        private void DetectLandFromRegionConnection(DbConnection conn, Dictionary<Vector2Int, float> chunksWithAnyLand)
        {
            foreach (var chunk in conn.Db.TerrainChunkState.Iter())
            {
                var chunkCoord = new Vector2Int(chunk.ChunkX, chunk.ChunkZ);
                var chunkWorldPos = ChunkToWorldPosition(chunkCoord);

                // Check if within area bounds
                if (!IsPositionInBounds(chunkWorldPos)) continue;

                // Cache terrain chunk data for biome/elevation lookups
                _terrain.CachedTerrainChunks[chunkCoord] = chunk;

                // Check if chunk has enough land (based on MinLandRatio setting)
                // Also classify water tiles as ocean vs inland (river/lake/swamp)
                var landPoints = 0;
                var oceanSubmergedCount = 0;
                var inlandWaterCount = 0;
                var hasInlandWaterTiles = false;
                var elevationSum = 0f;
                var totalPoints = chunk.Elevations.Count;

                for (var i = 0; i < totalPoints; i++)
                {
                    elevationSum += chunk.Elevations[i];

                    if (!chunk.IsSubmerged(i))
                    {
                        landPoints++;
                    }
                    else
                    {
                        var surfaceType = chunk.GetWaterBodyType(i);
                        if (surfaceType == SurfaceType.Ocean || surfaceType == SurfaceType.OceanBiome)
                            oceanSubmergedCount++;
                        else
                        {
                            hasInlandWaterTiles = true;
                            inlandWaterCount++;
                        }
                    }
                }

                // Cache average elevation for this chunk
                _chunkAverageElevation[chunkCoord] = totalPoints > 0 ? elevationSum / totalPoints : 0f;

                // Track chunks with any inland water tiles (for natural border detection)
                if (hasInlandWaterTiles)
                    _chunksWithInlandWaterTiles.Add(chunkCoord);

                var landRatio = totalPoints > 0
                    ? (float)landPoints / totalPoints
                    : 0f;

                if (landPoints > 0)
                {
                    chunksWithAnyLand[chunkCoord] = landRatio;
                }

                if (landRatio >= Settings.MinLandRatio)
                {
                    _landChunks.Add(chunkCoord);
                }
                else if (oceanSubmergedCount == 0 && landRatio >= Settings.MinInlandWaterLandRatio)
                {
                    // Chunk is mostly inland water (no ocean): allow as traversable land with cost penalty
                    _landChunks.Add(chunkCoord);
                    _inlandWaterChunks.Add(chunkCoord);
                }

            }
        }

        /// <summary>
        /// Second pass: include edge chunks with ANY land adjacent to detected land.
        /// </summary>
        private void RunEdgeDetectionPass(Dictionary<Vector2Int, float> chunksWithAnyLand)
        {
            var firstPassCount = _landChunks.Count;
            var edgeChunksAdded = 0;
            var added = true;
            while (added)
            {
                added = false;
                foreach (var kvp in chunksWithAnyLand)
                {
                    if (_landChunks.Contains(kvp.Key)) continue;

                    var neighbors = GetNeighborChunks(kvp.Key);
                    if (neighbors.Any(n => _landChunks.Contains(n)))
                    {
                        _landChunks.Add(kvp.Key);
                        edgeChunksAdded++;
                        added = true;
                    }
                }
            }

            if (edgeChunksAdded > 0)
            {
                Debug.Log($"[LandDetect] Edge detection: Added {edgeChunksAdded} edge chunks " +
                          $"(first pass: {firstPassCount}, total: {_landChunks.Count})");
            }
        }

        // ============================================================
        // PRE-COMPUTATION (for performance)
        // ============================================================

        private void PrecomputePlacementPositions()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var noLandCount = 0;
            var tooCloseToBuilding = 0;

            LogMinDistanceInfo();

            foreach (var chunk in _landChunks)
            {
                var pos = ComputePlacementPosition(chunk, out var foundLand);
                if (!foundLand)
                {
                    noLandCount++;
                    continue;
                }

                // Check building distance constraint
                if (IsTooCloseToExistingBuilding(pos))
                {
                    tooCloseToBuilding++;
                    continue;
                }

                _cachedPlacementPositions[chunk] = pos;
                _validPlacementChunks.Add(chunk);
            }

            sw.Stop();
            Debug.Log($"[CoverageDistribution] Pre-computed {_validPlacementChunks.Count}/{_landChunks.Count} valid placements " +
                      $"(noLand: {noLandCount}, tooCloseBuilding: {tooCloseToBuilding}) in {sw.ElapsedMilliseconds}ms");
            LogLandCheckStats();
        }

        // ============================================================
        // EMPIRE GROWTH ALGORITHM (only supported algorithm)
        // ============================================================

        /// <summary>
        /// Calculate territories using empire growth simulation.
        /// Each watchtower is its own empire. Empires expand via flood fill,
        /// spawn children at configurable distance, and compete via Empire Wars.
        /// </summary>
        private void CalculateEmpireGrowth()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            // Initialize random with seed
            InitializeEmpireRandom();

            // Initialize data structures
            _empireTree = new EmpireExpansionTree();
            _expansionHistory = new ExpansionHistory();
            var claimed = new HashSet<Vector2Int>();

            // Place mother empires
            var motherChunks = PlaceMotherEmpires();
            if (motherChunks.Count == 0)
            {
                Debug.LogWarning("[EmpireGrowth] No valid mother empire locations found");
                return;
            }

            Debug.Log($"[EmpireGrowth] Starting with {motherChunks.Count} mother empires");

            // Queue of empires that need to flood fill
            var empiresToExpand = new Queue<EmpireExpansionTree.Node>();

            // Initialize mother empires (each is its own separate empire)
            foreach (var chunk in motherChunks)
            {
                var validChunk = FindNearestValidEmpirePlacement(chunk, claimed);
                if (!validChunk.HasValue)
                {
                    continue;
                }

                var mother = new EmpireExpansionTree.Node
                {
                    Id = _empireTree.AllNodes.Count,
                    Chunk = validChunk.Value,
                    WorldPosition = ChunkToWorldPosition(validChunk.Value),
                    SpawnedFrom = null
                };

                _empireTree.MotherNodes.Add(mother);
                _empireTree.AllNodes.Add(mother);
                claimed.Add(validChunk.Value);
                if (_grid != null) _grid.SetClaimed(validChunk.Value.x, validChunk.Value.y);
                mother.OwnedChunks.Add(validChunk.Value);
                mother.UpdateBoundsForChunk(validChunk.Value);
                _empireTree.ExpansionOrder.Add(validChunk.Value);
                _empireTree.ChunkToEmpire[validChunk.Value] = mother;

                // Record in history
                _expansionHistory.RecordNewEmpire(mother);

                // Track for animation (actual points rebuilt at end with centroids)
                _expansionSequence.Add(mother.WorldPosition);

                empiresToExpand.Enqueue(mother);
            }

            // Process each empire's flood fill
            var totalIterations = 0;
            var maxIterations = _landChunks.Count * 2; // Safety limit

            while (empiresToExpand.Count > 0 && totalIterations < maxIterations)
            {
                var empire = empiresToExpand.Dequeue();
                var childSpawnPoints = FloodFillEmpireTerritory(empire, claimed);
                totalIterations++;

                // Spawn children at frontier points (each child = NEW SEPARATE EMPIRE)
                foreach (var spawnPoint in childSpawnPoints)
                {
                    var validChunk = FindNearestValidEmpirePlacement(spawnPoint.Chunk, claimed);
                    var validChunkClaimed = validChunk.HasValue && (_grid != null
                        ? _grid.IsClaimedSafe(validChunk.Value.x, validChunk.Value.y)
                        : claimed.Contains(validChunk.Value));
                    if (!validChunk.HasValue || validChunkClaimed)
                    {
                        continue;
                    }

                    // Skip if the validated position is too far from the original spawn point
                    // This keeps the tree structure intact - paths should lead to actual positions
                    var displacement = Vector2Int.Distance(spawnPoint.Chunk, validChunk.Value);
                    if (displacement > 3) // Allow small adjustments only
                    {
                        continue;
                    }

                    var child = new EmpireExpansionTree.Node
                    {
                        Id = _empireTree.AllNodes.Count,
                        Chunk = validChunk.Value,
                        WorldPosition = ChunkToWorldPosition(validChunk.Value),
                        SpawnedFrom = empire,
                        PathFromSpawner = spawnPoint.PathFromParent ?? new List<Vector2Int>()
                    };

                    empire.SpawnedChildren.Add(child);
                    _empireTree.AllNodes.Add(child);
                    claimed.Add(validChunk.Value);
                    if (_grid != null) _grid.SetClaimed(validChunk.Value.x, validChunk.Value.y);
                    child.OwnedChunks.Add(validChunk.Value);
                    child.UpdateBoundsForChunk(validChunk.Value);
                    _empireTree.ExpansionOrder.Add(validChunk.Value);
                    _empireTree.ChunkToEmpire[validChunk.Value] = child;

                    // Record spawn path for visualization
                    _empireTree.SpawnPaths.Add(new SpawnPath
                    {
                        FromNode = empire,
                        ToNode = child,
                        ChunkSequence = child.PathFromSpawner
                    });

                    // Record in history
                    _expansionHistory.RecordNewEmpire(child);

                    // Track for animation (actual points rebuilt at end with centroids)
                    _expansionSequence.Add(child.WorldPosition);

                    // Queue child for its own flood fill
                    empiresToExpand.Enqueue(child);
                }
            }

            // Detect chokepoints
            if (Settings.DetectChokepoints)
            {
                DetectChokepointChunks();
            }

            // Gap fill: spawn new empires in large uncovered land areas
            // This ensures significant territories get radial flood fills instead of linear gap-filling
            if (Settings.EnableGapFill)
            {
                GapFillUnclaimedAreas(claimed);
            }

            // Post-processing: claim unclaimed chunks (handles remaining small gaps)
            if (Settings.ClaimUnclaimedChunks)
            {
                ClaimUnclaimedLandChunks(claimed);
            }

            // Post-processing: empire wars
            if (Settings.EnableEmpireWars)
            {
                // First: Fragment wars - isolated pieces are easy targets for neighbors
                _wars.RunFragmentWars(_empireTree, _expansionHistory);

                // Second: Thin territory wars - thin snaking paths get eaten by neighbors
                if (Settings.EnableThinTerritoryWars)
                {
                    _wars.RunThinTerritoryWars(_empireTree, _expansionHistory);
                }

                // Then: Regular empire wars - weak empires absorbed by strong neighbors
                _wars.RunWars(_empireTree, _coveragePoints, _coverageChunks, _expansionHistory);
            }

            // Post-processing: remove thin paths/tendrils
            // Chunks with only 1 same-empire neighbor are reassigned to neighbors
            _cleanup.RemoveThinPaths(_empireTree, _expansionHistory);

            // Post-processing: remove enclaves (disconnected chunks)
            // Keeps only the largest connected component per empire
            // This runs AFTER wars as a safety net for any remaining isolated fragments
            _cleanup.RemoveEnclaves(_empireTree, _expansionHistory);

            // Run thin path cleanup again - RemoveEnclaves can create new thin paths
            _cleanup.RemoveThinPaths(_empireTree, _expansionHistory);

            // Rebuild chunk mapping after post-processing
            _empireTree.RebuildChunkMapping();

            // Clean up OwnedChunks to ensure consistency with ChunkToEmpire
            _cleanup.SyncOwnedChunksWithMapping(_empireTree);

            // Dissolve territories that are too small (below MinTerritorySize)
            _cleanup.DissolveSmallTerritories(_empireTree, _expansionHistory);

            // Dissolve territories that are too elongated (skinny shapes)
            _cleanup.DissolveElongatedTerritories(_empireTree, _expansionHistory);

            // Run thin path cleanup again - dissolution can create thin paths
            _cleanup.RemoveThinPaths(_empireTree, _expansionHistory);

            // Find valid placement positions for each empire (near centroid, but must be valid)
            // Dissolves empires that have no valid placement position in their territory
            FindValidPlacementPositions();

            // Final sync to ensure consistency
            _empireTree.RebuildChunkMapping();
            _cleanup.SyncOwnedChunksWithMapping(_empireTree);

            // Final pass: dissolve any small territories created by earlier cleanup
            _cleanup.DissolveSmallTerritories(_empireTree, _expansionHistory);

            _cleanup.CleanupEmptyEmpires(_empireTree, _coveragePoints, _coverageChunks);

            // Final validation: remove any empires whose position is not in their own territory
            ValidateEmpirePositionOwnership();

            // Fill unclaimed land chunks by assigning them to nearest empire
            if (Settings.FillUnclaimedAfterPlacement)
            {
                FillUnclaimedLandChunks();
            }

            // Assign colors using graph coloring (adjacent empires get different colors)
            AssignEmpireColors();

            // Rebuild BOTH coverage points AND chunk mappings in ONE pass
            // This guarantees perfect alignment - no point can appear in another territory
            RebuildCoverageDataFromEmpireTree();

            // CRITICAL: Update expansion sequence with FINAL validated positions
            // This ensures animation uses the same positions as the coverage points
            _expansionSequence.Clear();
            _expansionSequence.AddRange(_coveragePoints);

            sw.Stop();
            Debug.Log($"[EmpireGrowth] Completed in {sw.ElapsedMilliseconds}ms, " +
                      $"{_empireTree.AllNodes.Count} empires, " +
                      $"{_empireTree.ExpansionOrder.Count} chunks claimed, " +
                      $"{_empireTree.SpawnPaths.Count} spawn paths");
        }

        /// <summary>
        /// Initialize random number generator for empire growth.
        /// </summary>
        private void InitializeEmpireRandom()
        {
            if (Settings.UseFixedSeed)
            {
                _empireRandom = new System.Random(Settings.RandomSeed);
                if (Settings.LogSeedOnGeneration)
                    Debug.Log($"[EmpireGrowth] Using fixed seed: {Settings.RandomSeed}");
            }
            else
            {
                var seed = Environment.TickCount;
                _empireRandom = new System.Random(seed);
                if (Settings.LogSeedOnGeneration)
                    Debug.Log($"[EmpireGrowth] Using seed: {seed}");
            }
        }

        /// <summary>
        /// Get random int in range [min, max) using empire random.
        /// </summary>
        private int EmpireRandomRange(int min, int max)
        {
            return _empireRandom?.Next(min, max) ?? UnityEngine.Random.Range(min, max);
        }

        /// <summary>
        /// Get random float in range [min, max) using empire random.
        /// </summary>
        private float EmpireRandomRange(float min, float max)
        {
            if (_empireRandom == null)
                return UnityEngine.Random.Range(min, max);
            return (float)(_empireRandom.NextDouble() * (max - min) + min);
        }

        /// <summary>
        /// Place mother empires at starting locations.
        /// </summary>
        private List<Vector2Int> PlaceMotherEmpires()
        {
            if (Settings.RandomMotherPlacement)
            {
                return PlaceRandomMotherEmpires();
            }

            return PlaceCentralMotherEmpires();
        }

        /// <summary>
        /// Place mother empires at landmass centroids (central placement).
        /// </summary>
        private List<Vector2Int> PlaceCentralMotherEmpires()
        {
            var result = new List<Vector2Int>();

            if (_landmasses == null || _landmasses.Count == 0)
            {
                return PlaceRandomMotherEmpires();
            }

            var count = Mathf.Min(Settings.MotherEmpireCount, _landmasses.Count);
            var minDistance = (float)Settings.MinEmpireSpacing;

            // Sort landmasses by size (largest first)
            var sortedLandmasses = _landmasses.OrderByDescending(lm => lm.Count).ToList();

            for (var i = 0; i < count && i < sortedLandmasses.Count; i++)
            {
                var centroid = GetLandmassCentroid(sortedLandmasses[i]);

                // Check spacing from already placed mothers
                var tooClose = result.Any(existing =>
                    Vector2Int.Distance(existing, centroid) < minDistance);

                if (!tooClose)
                {
                    result.Add(centroid);
                }
            }

            // If we need more mothers than landmasses, add random points with spacing check
            var attempts = 0;
            var maxAttempts = Settings.MotherEmpireCount * 10;
            while (result.Count < Settings.MotherEmpireCount && _landChunks.Count > 0 && attempts < maxAttempts)
            {
                attempts++;
                var randomChunk = _landChunks.ElementAt(EmpireRandomRange(0, _landChunks.Count));

                // Check spacing from already placed mothers
                var tooClose = result.Any(existing =>
                    Vector2Int.Distance(existing, randomChunk) < minDistance);

                if (!tooClose && !result.Contains(randomChunk))
                {
                    result.Add(randomChunk);
                }
            }

            return result;
        }

        /// <summary>
        /// Place mother empires randomly on land.
        /// </summary>
        private List<Vector2Int> PlaceRandomMotherEmpires()
        {
            var result = new List<Vector2Int>();

            if (_landChunks.Count == 0)
            {
                return result;
            }

            var attempts = 0;
            var maxAttempts = Settings.MotherEmpireCount * 10;
            var minDistance = (float)Settings.MinEmpireSpacing;

            while (result.Count < Settings.MotherEmpireCount && attempts < maxAttempts)
            {
                attempts++;
                var randomChunk = _landChunks.ElementAt(EmpireRandomRange(0, _landChunks.Count));

                // Check distance from existing mothers
                var tooClose = result.Any(existing =>
                    Vector2Int.Distance(existing, randomChunk) < minDistance);

                if (!tooClose)
                {
                    result.Add(randomChunk);
                }
            }

            return result;
        }

        /// <summary>
        /// Find nearest valid watchtower placement to a target chunk.
        /// </summary>
        private Vector2Int? FindNearestValidEmpirePlacement(Vector2Int target, HashSet<Vector2Int> claimed)
        {
            if (IsValidEmpirePlacement(target, claimed))
                return target;

            // Search in expanding rings - larger radius to find valid spots
            var maxRadius = Mathf.Max(30, Settings.MinEmpireSpacing * 2);
            for (var radius = 1; radius <= maxRadius; radius++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    for (var dz = -radius; dz <= radius; dz++)
                    {
                        if (Mathf.Abs(dx) != radius && Mathf.Abs(dz) != radius)
                            continue;

                        var candidate = new Vector2Int(target.x + dx, target.y + dz);
                        if (IsValidEmpirePlacement(candidate, claimed))
                            return candidate;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Check if a chunk is valid for empire territory claiming.
        /// NOTE: Water distance and MinDistanceFromBuildings are NOT checked here - 
        /// empires can claim any land chunk. Those settings only affect CAPITAL placement.
        /// </summary>
        private bool IsValidEmpirePlacement(Vector2Int chunk, HashSet<Vector2Int> claimed)
        {
            // Must be land (use grid for O(1) when available)
            var isLand = _grid != null ? _grid.IsLandSafe(chunk.x, chunk.y) : _landChunks.Contains(chunk);
            if (!isLand)
                return false;

            // Must not be claimed (use grid for O(1) when available)
            var isClaimed = _grid != null ? _grid.IsClaimedSafe(chunk.x, chunk.y) : claimed.Contains(chunk);
            if (isClaimed)
                return false;

            // Check distance from other empire watchtowers (for initial mother placement)
            if (_empireTree != null && Settings.MinEmpireSpacing > 0)
            {
                foreach (var empire in _empireTree.AllNodes)
                {
                    var dist = Vector2Int.Distance(chunk, empire.Chunk);
                    if (dist < Settings.MinEmpireSpacing)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Like IsValidEmpirePlacement but uses MinGapFillSpacing (smaller) so gap-fill
        /// empires can pack tighter into uncovered areas.
        /// </summary>
        private bool IsValidGapFillPlacement(Vector2Int chunk, HashSet<Vector2Int> claimed)
        {
            // Must be land (use grid for O(1) when available)
            var isLand = _grid != null ? _grid.IsLandSafe(chunk.x, chunk.y) : _landChunks.Contains(chunk);
            if (!isLand)
                return false;

            // Must not be claimed (use grid for O(1) when available)
            var isClaimed = _grid != null ? _grid.IsClaimedSafe(chunk.x, chunk.y) : claimed.Contains(chunk);
            if (isClaimed)
                return false;

            // Check distance from other empire watchtowers using relaxed gap-fill spacing
            if (_empireTree != null && Settings.MinGapFillSpacing > 0)
            {
                foreach (var empire in _empireTree.AllNodes)
                {
                    var dist = Vector2Int.Distance(chunk, empire.Chunk);
                    if (dist < Settings.MinGapFillSpacing)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Returns true if any cardinal neighbor of (cx, cy) is unclaimed land.
        /// </summary>
        private bool HasUnclaimedLandNeighbor(int cx, int cy, HashSet<Vector2Int> claimed)
        {
            var useGrid = _grid != null;
            for (var d = 0; d < 4; d++)
            {
                var nx = cx + _dx4[d];
                var ny = cy + _dy4[d];
                var isLand = useGrid ? _grid.IsLandSafe(nx, ny) : _landChunks.Contains(new Vector2Int(nx, ny));
                var isClaimed = useGrid ? _grid.IsClaimedSafe(nx, ny) : claimed.Contains(new Vector2Int(nx, ny));
                if (isLand && !isClaimed) return true;
            }
            return false;
        }

        /// <summary>
        /// Flood fill around an empire watchtower until budget depletes.
        /// Returns spawn points for child watchtowers.
        /// </summary>
        private List<ChildSpawnPoint> FloodFillEmpireTerritory(EmpireExpansionTree.Node empire, HashSet<Vector2Int> claimed)
        {
            var childSpawnPoints = new List<ChildSpawnPoint>();
            var budget = GetTerritoryBudget(empire.Chunk);
            var initialBudget = budget;
            var initialOwnedCount = empire.OwnedChunks.Count;
            var territoryEdge = new HashSet<Vector2Int>();

            // Binary min-heap for Dijkstra-like expansion (O(log n) insert vs O(n) for SortedList)
            var frontier = new MinHeap<FrontierChunk>(budget * 4);

            // Seed frontier with neighbors of empire center
            // Use grid for O(1) land checks; inline neighbor iteration to avoid IEnumerable overhead
            var seededNeighbors = 0;
            var useGrid = _grid != null;
            {
                int cx = empire.Chunk.x, cy = empire.Chunk.y;
                // 4 cardinal neighbors inlined
                for (int d = 0; d < 4; d++)
                {
                    var nx = cx + _dx4[d];
                    var ny = cy + _dy4[d];
                    var neighbor = new Vector2Int(nx, ny);
                    var isLand = useGrid ? _grid.IsLandSafe(nx, ny) : _landChunks.Contains(neighbor);
                    var isClaimed = useGrid ? _grid.IsClaimedSafe(nx, ny) : claimed.Contains(neighbor);
                    if (!isClaimed && isLand)
                    {
                        var cost = CalculateEmpireExpansionCost(empire.Chunk, neighbor);
                        frontier.Enqueue(cost, new FrontierChunk
                        {
                            Chunk = neighbor,
                            ExpandedFrom = empire.Chunk,
                            CostFromCenter = cost
                        });
                        seededNeighbors++;
                    }
                }
            }

            if (seededNeighbors == 0)
            {
                Debug.LogWarning($"[EmpireGrowth] Empire {empire.Id} at {empire.Chunk} has no valid neighbors to expand! " +
                    "(surrounded by water or already claimed)");
            }

            // Flood fill until budget depletes
            while (budget > 0 && frontier.Count > 0)
            {
                var (_, fc) = frontier.Dequeue();
                var fcIsClaimed = useGrid ? _grid.IsClaimedSafe(fc.Chunk.x, fc.Chunk.y) : claimed.Contains(fc.Chunk);
                if (fcIsClaimed) continue;

                // Claim this chunk
                claimed.Add(fc.Chunk);
                if (useGrid) _grid.SetClaimed(fc.Chunk.x, fc.Chunk.y);
                empire.OwnedChunks.Add(fc.Chunk);
                empire.UpdateBoundsForChunk(fc.Chunk);
                _empireTree.ExpansionOrder.Add(fc.Chunk);
                _empireTree.ChunkParentMap[fc.Chunk] = fc.ExpandedFrom;
                _empireTree.ChunkToEmpire[fc.Chunk] = empire;

                // Record in history
                _expansionHistory.RecordChunkClaim(fc.Chunk, empire.Id);

                budget--;

                // Add neighbors to frontier + check enclaves (inlined for perf)
                int fcx = fc.Chunk.x, fcy = fc.Chunk.y;
                for (int d = 0; d < 4; d++)
                {
                    var nx = fcx + _dx4[d];
                    var ny = fcy + _dy4[d];
                    var neighbor = new Vector2Int(nx, ny);

                    var neighborClaimed = useGrid ? _grid.IsClaimedSafe(nx, ny) : claimed.Contains(neighbor);
                    if (neighborClaimed) continue;

                    var isLand = useGrid ? _grid.IsLandSafe(nx, ny) : _landChunks.Contains(neighbor);
                    if (!isLand) continue;

                    // Add to frontier for expansion
                    var costFromCenter = CalculateCostFromEmpireCenter(empire.Chunk, neighbor, empire);
                    frontier.Enqueue(costFromCenter, new FrontierChunk
                    {
                        Chunk = neighbor,
                        ExpandedFrom = fc.Chunk,
                        CostFromCenter = costFromCenter
                    });

                    // Check for enclaves - unclaimed land chunks now surrounded by claimed territory
                    if (budget > 0 && IsChunkSurrounded(neighbor, claimed))
                    {
                        // Claim this enclave immediately
                        claimed.Add(neighbor);
                        if (useGrid) _grid.SetClaimed(neighbor.x, neighbor.y);
                        empire.OwnedChunks.Add(neighbor);
                        empire.UpdateBoundsForChunk(neighbor);
                        _empireTree.ExpansionOrder.Add(neighbor);
                        _empireTree.ChunkParentMap[neighbor] = fc.Chunk;
                        _empireTree.ChunkToEmpire[neighbor] = empire;
                        _expansionHistory.RecordChunkClaim(neighbor, empire.Id);
                        budget--;
                    }
                }
            }

            // Identify territory edge (owned chunks with unclaimed neighbors)
            foreach (var chunk in empire.OwnedChunks)
            {
                if (HasUnclaimedLandNeighbor(chunk.x, chunk.y, claimed))
                    territoryEdge.Add(chunk);
            }

            // Walk outward from territory edge to find child spawn points
            if (territoryEdge.Count > 0)
            {
                var spawnDistance = GetSpawnDistance();
                childSpawnPoints = FindChildSpawnPointsFromEdge(empire, territoryEdge, spawnDistance, claimed);
            }

            var chunksAdded = empire.OwnedChunks.Count - initialOwnedCount;
            Debug.Log($"[EmpireGrowth] Empire {empire.Id} flood fill: budget={initialBudget}, " +
                $"added {chunksAdded} chunks (now {empire.OwnedChunks.Count} total), " +
                $"edge={territoryEdge.Count}, children={childSpawnPoints.Count}");

            return childSpawnPoints;
        }

        /// <summary>
        /// Get territory budget for a location.
        /// </summary>
        private int GetTerritoryBudget(Vector2Int chunk)
        {
            if (Settings.UseParameterCurves && Settings.BudgetByDistanceCurve != null)
            {
                var worldCenter = GetWorldCenter();
                var distance = Vector2Int.Distance(chunk, worldCenter);
                var maxDistance = GetWorldRadius();
                var normalizedDistance = maxDistance > 0 ? distance / maxDistance : 0;
                return Mathf.RoundToInt(Settings.BudgetByDistanceCurve.Evaluate(normalizedDistance));
            }

            return EmpireRandomRange(Settings.TerritoryBudgetMin, Settings.TerritoryBudgetMax + 1);
        }

        /// <summary>
        /// Get spawn distance for children.
        /// </summary>
        private float GetSpawnDistance()
        {
            if (Settings.UseParameterCurves && Settings.SpawnDistanceByDensityCurve != null && _empireTree != null)
            {
                var expectedMaxEmpires = _landChunks.Count / Settings.TerritoryBudgetMin;
                var density = expectedMaxEmpires > 0 ? (float)_empireTree.AllNodes.Count / expectedMaxEmpires : 0;
                return Settings.SpawnDistanceByDensityCurve.Evaluate(Mathf.Clamp01(density));
            }

            return EmpireRandomRange(Settings.SpawnDistanceMin, Settings.SpawnDistanceMax);
        }

        /// <summary>
        /// Get world center in chunk coordinates.
        /// </summary>
        private Vector2Int GetWorldCenter()
        {
            if (_landChunks.Count == 0) return Vector2Int.zero;

            var sumX = 0;
            var sumZ = 0;
            foreach (var chunk in _landChunks)
            {
                sumX += chunk.x;
                sumZ += chunk.y;
            }
            return new Vector2Int(sumX / _landChunks.Count, sumZ / _landChunks.Count);
        }

        /// <summary>
        /// Get world radius in chunk units.
        /// </summary>
        private float GetWorldRadius()
        {
            if (_landChunks.Count == 0) return 1;

            var center = GetWorldCenter();
            var maxDist = 0f;
            foreach (var chunk in _landChunks)
            {
                var dist = Vector2Int.Distance(center, chunk);
                if (dist > maxDist) maxDist = dist;
            }
            return maxDist;
        }

        /// <summary>
        /// Calculate expansion cost from one chunk to another.
        /// Uses flat NativeArray grid for O(1) lookups when available, falls back to dictionary/HashSet.
        /// </summary>
        private float CalculateEmpireExpansionCost(Vector2Int from, Vector2Int to)
        {
            var cost = Settings.LandCost;

            if (_grid != null && _grid.InBounds(to.x, to.y))
            {
                var toIdx = _grid.ToIndex(to.x, to.y);

                // Water crossing penalty
                if (!_grid.IsLand[toIdx])
                    cost *= Settings.OceanCrossingCost;
                else if (_grid.IsInlandWater[toIdx])
                    cost *= Settings.InlandWaterCrossingCost;

                // Island penalty (pre-computed)
                if (_grid.IsIsland[toIdx])
                    cost += Settings.IslandMaintenanceCost;

                // Elevation change (asymmetric: uphill harder, downhill easier)
                var fromIdx = _grid.InBounds(from.x, from.y) ? _grid.ToIndex(from.x, from.y) : -1;
                var elevFrom = fromIdx >= 0 ? _grid.Elevation[fromIdx] : GetChunkElevation(from);
                var elevTo = _grid.Elevation[toIdx];
                var elevDiff = elevTo - elevFrom;
                if (elevDiff > 0)
                    cost += elevDiff * Settings.UphillCostFactor;
                else if (elevDiff < 0)
                    cost += (-elevDiff) * Settings.DownhillCostFactor;
                cost = Mathf.Max(cost, 0.1f);

                // Biome cost (pre-baked)
                if (Settings.UseBiomeCosts)
                {
                    cost *= _grid.BiomeCost[toIdx];
                }

                // Natural border costs
                if (Settings.PreferNaturalBorders)
                {
                    cost += CalculateNaturalBorderCost(from, to);
                }
            }
            else
            {
                // Fallback path (grid not built or chunk out of bounds)
                if (!_landChunks.Contains(to))
                    cost *= Settings.OceanCrossingCost;
                else if (_inlandWaterChunks.Contains(to))
                    cost *= Settings.InlandWaterCrossingCost;

                if (IsIslandChunk(to))
                    cost += Settings.IslandMaintenanceCost;

                var elevFrom = GetChunkElevation(from);
                var elevTo = GetChunkElevation(to);
                var elevDiff = elevTo - elevFrom;
                if (elevDiff > 0)
                    cost += elevDiff * Settings.UphillCostFactor;
                else if (elevDiff < 0)
                    cost += (-elevDiff) * Settings.DownhillCostFactor;
                cost = Mathf.Max(cost, 0.1f);

                if (Settings.UseBiomeCosts)
                {
                    var biome = GetChunkBiome(to);
                    cost *= Settings.BiomeCosts.GetTraversalCost(biome);
                }

                if (Settings.PreferNaturalBorders)
                {
                    cost += CalculateNaturalBorderCost(from, to);
                }
            }

            return cost;
        }

        /// <summary>
        /// Calculate cost from empire center to a chunk.
        /// Distance is the PRIMARY factor (ensures radial expansion).
        /// Terrain costs are SECONDARY (tie-breaker within same distance band).
        /// Uses Node's incremental bounding box for O(1) aspect ratio check (was O(k) per call).
        /// </summary>
        private float CalculateCostFromEmpireCenter(Vector2Int center, Vector2Int target, EmpireExpansionTree.Node empire)
        {
            // PRIMARY: Euclidean distance from center (ensures radial expansion)
            // Chunks at distance N are always processed before chunks at distance N+1
            var dx = target.x - center.x;
            var dz = target.y - center.y;
            var distance = Mathf.Sqrt(dx * dx + dz * dz);

            // Scale distance by RadialExpansionWeight to control radial vs terrain influence
            // Higher weight = more radial/circular, lower = terrain has more influence
            var cost = distance * Settings.RadialExpansionWeight;

            // SECONDARY: Terrain costs as additive tie-breaker (not multiplicative!)
            // This means terrain affects ordering WITHIN the same distance band,
            // but a chunk at distance 3 will always be cheaper than distance 4 regardless of terrain
            var terrainCost = CalculateEmpireExpansionCost(center, target);
            cost += (terrainCost - 1f) * 2f; // Only add EXCESS terrain cost above base

            // Add distance-based maintenance cost to encourage compact shapes
            if (Settings.DistanceMaintenanceFactor > 0)
            {
                cost += distance * Settings.DistanceMaintenanceFactor;
            }

            // Add aspect ratio penalty to prefer square-ish shapes over elongated rectangles
            // Uses O(1) incremental bounding box from Node instead of O(k) full iteration
            if (Settings.CompactnessFactor > 0 && empire.OwnedChunks.Count > 4)
            {
                // Extend cached bounding box to include the target chunk
                var minX = Mathf.Min(empire.BoundsMinX, target.x);
                var maxX = Mathf.Max(empire.BoundsMaxX, target.x);
                var minY = Mathf.Min(empire.BoundsMinY, target.y);
                var maxY = Mathf.Max(empire.BoundsMaxY, target.y);

                var width = maxX - minX + 1;
                var height = maxY - minY + 1;
                var aspectRatio = (float)Mathf.Max(width, height) / Mathf.Max(1, Mathf.Min(width, height));

                // Mild penalty for elongated shapes
                if (aspectRatio > 1.5f)
                {
                    var excess = aspectRatio - 1.5f;
                    cost += excess * Settings.CompactnessFactor;
                }
            }

            return cost;
        }

        /// <summary>
        /// Check if an unclaimed land chunk is completely surrounded by claimed chunks or water.
        /// Used for enclave detection - these chunks should be claimed to prevent holes in territory.
        /// Uses flat grid for O(1) land checks when available.
        /// </summary>
        private bool IsChunkSurrounded(Vector2Int chunk, HashSet<Vector2Int> claimed)
        {
            if (_grid != null)
            {
                // Inline the 4 cardinal neighbors to avoid IEnumerable allocation
                // Use grid.IsClaimedSafe for O(1) flat array lookup instead of HashSet hash
                int cx = chunk.x, cy = chunk.y;

                if (_grid.IsLandSafe(cx + 1, cy) && !_grid.IsClaimedSafe(cx + 1, cy))
                    return false;
                if (_grid.IsLandSafe(cx - 1, cy) && !_grid.IsClaimedSafe(cx - 1, cy))
                    return false;
                if (_grid.IsLandSafe(cx, cy + 1) && !_grid.IsClaimedSafe(cx, cy + 1))
                    return false;
                if (_grid.IsLandSafe(cx, cy - 1) && !_grid.IsClaimedSafe(cx, cy - 1))
                    return false;

                return true;
            }

            foreach (var neighbor in GetNeighborChunks(chunk))
            {
                // If neighbor is unclaimed land, this chunk is NOT surrounded
                if (_landChunks.Contains(neighbor) && !claimed.Contains(neighbor))
                    return false;
            }
            // All neighbors are either claimed or water - chunk is surrounded
            return true;
        }

        /// <summary>
        /// Calculate natural border crossing cost.
        /// Uses flat grid for O(1) elevation and land lookups when available.
        /// </summary>
        private float CalculateNaturalBorderCost(Vector2Int from, Vector2Int to)
        {
            var cost = 0f;

            if (_grid != null && _grid.InBounds(from.x, from.y) && _grid.InBounds(to.x, to.y))
            {
                var fromIdx = _grid.ToIndex(from.x, from.y);
                var toIdx = _grid.ToIndex(to.x, to.y);

                // Check for elevation ridge crossing
                var elevDiff = Mathf.Abs(_grid.Elevation[toIdx] - _grid.Elevation[fromIdx]);
                if (elevDiff > Settings.RidgeElevationThreshold)
                {
                    cost += Settings.MountainRidgeCost;
                }

                // Inland water border: crossing between dry land and a chunk with inland water tiles
                if (_grid.HasInlandWaterTiles[fromIdx] != _grid.HasInlandWaterTiles[toIdx])
                {
                    cost += Settings.InlandWaterBorderCost;
                }
            }
            else
            {
                var elevDiff = Mathf.Abs(GetChunkElevation(to) - GetChunkElevation(from));
                if (elevDiff > Settings.RidgeElevationThreshold)
                {
                    cost += Settings.MountainRidgeCost;
                }

                // Inland water border: crossing between dry land and a chunk with inland water tiles
                var fromHasWater = _chunksWithInlandWaterTiles.Contains(from);
                var toHasWater = _chunksWithInlandWaterTiles.Contains(to);
                if (fromHasWater != toHasWater)
                {
                    cost += Settings.InlandWaterBorderCost;
                }
            }

            return cost;
        }

        /// <summary>
        /// Check if there's an inland water border between two adjacent chunks.
        /// Returns true if one chunk has inland water tiles and the other does not.
        /// Uses flat grid for O(1) lookups when available.
        /// </summary>
        private bool HasInlandWaterBorder(Vector2Int from, Vector2Int to)
        {
            if (_grid != null)
            {
                var fromIdx = _grid.InBounds(from.x, from.y) ? _grid.ToIndex(from.x, from.y) : -1;
                var toIdx = _grid.InBounds(to.x, to.y) ? _grid.ToIndex(to.x, to.y) : -1;
                if (fromIdx >= 0 && toIdx >= 0)
                    return _grid.HasInlandWaterTiles[fromIdx] != _grid.HasInlandWaterTiles[toIdx];
            }

            // Fallback
            return _chunksWithInlandWaterTiles.Contains(from) != _chunksWithInlandWaterTiles.Contains(to);
        }

        /// <summary>
        /// Check if chunk is an island (land surrounded mostly by water).
        /// Uses pre-computed grid value for O(1) when available.
        /// </summary>
        private bool IsIslandChunk(Vector2Int chunk)
        {
            if (_grid != null && _grid.InBounds(chunk.x, chunk.y))
            {
                return _grid.IsIsland[_grid.ToIndex(chunk.x, chunk.y)];
            }

            if (!_landChunks.Contains(chunk)) return false;

            var neighbors = GetNeighborChunks(chunk).ToList();
            var waterCount = neighbors.Count(n => !_landChunks.Contains(n));
            return waterCount >= 3;
        }

        /// <summary>
        /// Get chunk elevation from terrain data.
        /// </summary>
        private float GetChunkElevation(Vector2Int chunk) => _terrain.GetChunkElevation(chunk);

        /// <summary>
        /// Get chunk biome from terrain data.
        /// </summary>
        private Biome GetChunkBiome(Vector2Int chunk) => _terrain.GetChunkBiome(chunk);

        /// <summary>
        /// Get 4 cardinal neighbor chunks.
        /// </summary>
        private static IEnumerable<Vector2Int> GetNeighborChunks(Vector2Int chunk)
        {
            yield return new Vector2Int(chunk.x + 1, chunk.y);
            yield return new Vector2Int(chunk.x - 1, chunk.y);
            yield return new Vector2Int(chunk.x, chunk.y + 1);
            yield return new Vector2Int(chunk.x, chunk.y - 1);
        }

        /// <summary>
        /// Find child spawn points by walking outward from territory edge.
        /// </summary>
        private List<ChildSpawnPoint> FindChildSpawnPointsFromEdge(
            EmpireExpansionTree.Node parent,
            HashSet<Vector2Int> territoryEdge,
            float targetSpawnDistance,
            HashSet<Vector2Int> claimed)
        {
            var result = new List<ChildSpawnPoint>();
            var minSpacing = Settings.MinEmpireSpacing; // Use the MinEmpireSpacing setting
            var parentPos = ChunkToWorldPosition(parent.Chunk);
            var candidates = new List<(Vector2Int chunk, float cost, List<Vector2Int> path, Vector3 direction)>();
            var useGrid = _grid != null;

            var edgesReachedDistance = 0;

            Debug.Log($"[EmpireGrowth] Empire {parent.Id}: Finding children from {territoryEdge.Count} edge chunks, targetSpawnDistance={targetSpawnDistance}");
            // === Multi-source Dijkstra: seed from ALL edge chunks at once ===
            // Instead of running N independent Dijkstra searches (one per edge chunk),
            // run a single search seeded from all edges. Each external chunk is visited once total
            // instead of once per edge chunk. O(E) vs O(E * edgeCount).
            var msHeap = new MinHeap<SpawnSearchNode>(territoryEdge.Count * 8);
            var msVisited = new HashSet<Vector2Int>();
            var msParent = new Dictionary<Vector2Int, Vector2Int>(); // for path reconstruction
            var msSourceEdge = new Dictionary<Vector2Int, Vector2Int>(); // maps each node to its source edge
            var maxSearchCost = targetSpawnDistance * 2f; // Don't explore too far beyond target

            // Seed with all edge chunks
            foreach (var edgeChunk in territoryEdge)
            {
                msHeap.Enqueue(0f, new SpawnSearchNode
                {
                    Chunk = edgeChunk,
                    ExpandedFrom = edgeChunk,
                    SourceEdgeChunk = edgeChunk
                });
            }

            while (msHeap.Count > 0)
            {
                var (currentCost, node) = msHeap.Dequeue();
                if (msVisited.Contains(node.Chunk)) continue;
                msVisited.Add(node.Chunk);

                // Record parent for path reconstruction (set on first visit = optimal path)
                msParent[node.Chunk] = node.ExpandedFrom;
                msSourceEdge[node.Chunk] = node.SourceEdgeChunk;

                // Check if we've reached target spawn distance and position is valid
                var nodeIsLand = useGrid
                    ? _grid.IsLandSafe(node.Chunk.x, node.Chunk.y)
                    : _landChunks.Contains(node.Chunk);
                var nodeIsClaimed = useGrid
                    ? _grid.IsClaimedSafe(node.Chunk.x, node.Chunk.y)
                    : claimed.Contains(node.Chunk);
                if (currentCost >= targetSpawnDistance &&
                    !nodeIsClaimed &&
                    nodeIsLand &&
                    IsValidEmpirePlacement(node.Chunk, claimed))
                {
                    var candidatePos = ChunkToWorldPosition(node.Chunk);
                    var direction = (candidatePos - parentPos).normalized;

                    // Reconstruct outward path from source edge to this node
                    var outwardPath = ReconstructOutwardPath(node.SourceEdgeChunk, node.Chunk, msParent);
                    candidates.Add((node.Chunk, currentCost, outwardPath, direction));
                    edgesReachedDistance++;
                }

                // Don't expand beyond max search cost
                if (currentCost > maxSearchCost) continue;

                // Expand to neighbors (inlined for perf)
                int ncx = node.Chunk.x, ncy = node.Chunk.y;
                for (int d = 0; d < 4; d++)
                {
                    var nx = ncx + _dx4[d];
                    var ny = ncy + _dy4[d];
                    var neighbor = new Vector2Int(nx, ny);
                    if (msVisited.Contains(neighbor)) continue;
                    if (parent.OwnedChunks.Contains(neighbor)) continue; // Don't walk back into territory
                    var neighborIsLand = useGrid ? _grid.IsLandSafe(nx, ny) : _landChunks.Contains(neighbor);
                    if (!neighborIsLand) continue; // Stay on land

                    var stepCost = CalculateEmpireExpansionCost(node.Chunk, neighbor);
                    var newCost = currentCost + stepCost;
                    msHeap.Enqueue(newCost, new SpawnSearchNode
                    {
                        Chunk = neighbor,
                        ExpandedFrom = node.Chunk,
                        SourceEdgeChunk = node.SourceEdgeChunk
                    });
                }
            }

            Debug.Log($"[EmpireGrowth] Empire {parent.Id}: {candidates.Count} candidates found " +
                     $"(multi-source Dijkstra visited {msVisited.Count} external chunks from {territoryEdge.Count} edges)");

            // Select well-distributed spawn points
            var sorted = candidates.OrderBy(c => c.cost).ToList();

            foreach (var candidate in sorted)
            {
                if (result.Count >= Settings.MaxSimultaneousChildren)
                    break;

                // Check spacing from already-selected spawn points
                var tooClose = result.Any(sp =>
                    Vector2Int.Distance(sp.Chunk, candidate.chunk) < minSpacing);

                // Check angle separation
                var angleTooClose = result.Any(existing =>
                {
                    var existingPos = ChunkToWorldPosition(existing.Chunk);
                    var existingDir = (existingPos - parentPos).normalized;
                    var angle = Vector3.Angle(candidate.direction, existingDir);
                    return angle < Settings.MinChildAngleSeparation;
                });

                var candidateClaimed = useGrid ? _grid.IsClaimedSafe(candidate.chunk.x, candidate.chunk.y) : claimed.Contains(candidate.chunk);
                if (!tooClose && !angleTooClose && !candidateClaimed)
                {
                    // Build full path: parent watchtower -> source edge (via ChunkParentMap) + edge -> spawn (outward)
                    var sourceEdge = candidate.path[0]; // First element of outward path is the edge chunk
                    var fullPath = ReconstructPathToChunk(sourceEdge, parent);

                    // Skip if path reconstruction failed (would cause discontinuities)
                    if (fullPath == null)
                        continue;

                    // Append outward path (skip first element as it's the edge chunk, already in fullPath)
                    fullPath.AddRange(candidate.path.Skip(1));

                    // Validate path continuity - each step should be adjacent (4-connected)
                    var isValidPath = true;
                    for (var i = 1; i < fullPath.Count; i++)
                    {
                        var dx = Mathf.Abs(fullPath[i].x - fullPath[i - 1].x);
                        var dy = Mathf.Abs(fullPath[i].y - fullPath[i - 1].y);
                        // Adjacent in 4-connected grid means exactly 1 step in either x or y, not both
                        if (dx + dy != 1)
                        {
                            Debug.LogWarning("[EmpireGrowth] Discontinuous path detected: " +
                                $"step {i - 1} ({fullPath[i - 1]}) to step {i} ({fullPath[i]}) dx={dx}, dy={dy}. Skipping.");
                            isValidPath = false;
                            break;
                        }
                    }

                    if (!isValidPath)
                        continue;

                    result.Add(new ChildSpawnPoint
                    {
                        Chunk = candidate.chunk,
                        PathFromParent = fullPath,
                        Cost = candidate.cost
                    });
                }
            }

            return result;
        }

        /// <summary>
        /// Reconstruct outward path from a source edge chunk to a target chunk
        /// using the parent map built during multi-source Dijkstra.
        /// </summary>
        private static List<Vector2Int> ReconstructOutwardPath(
            Vector2Int sourceEdge, Vector2Int target, Dictionary<Vector2Int, Vector2Int> parentMap)
        {
            var path = new List<Vector2Int>();
            var current = target;

            // Walk backwards from target to source edge
            while (current != sourceEdge && parentMap.TryGetValue(current, out var prev) && prev != current)
            {
                path.Add(current);
                current = prev;
            }
            path.Add(sourceEdge);
            path.Reverse();

            return path;
        }

        /// <summary>
        /// Reconstruct path from parent watchtower to an edge chunk.
        /// Returns null if path cannot be fully reconstructed (to avoid discontinuities).
        /// </summary>
        private List<Vector2Int> ReconstructPathToChunk(Vector2Int targetChunk, EmpireExpansionTree.Node parent)
        {
            var path = new List<Vector2Int>();
            var current = targetChunk;

            // Walk backwards through chunk parents until we reach parent watchtower's chunk
            while (current != parent.Chunk && _empireTree.ChunkParentMap.TryGetValue(current, out var prev))
            {
                path.Add(current);
                current = prev;
            }

            // Check if we actually reached the parent's chunk
            if (current != parent.Chunk)
            {
                // Failed to trace back to parent - path would have a discontinuity
                Debug.LogWarning($"[EmpireGrowth] Failed to reconstruct path from {targetChunk} to parent {parent.Id} at {parent.Chunk}. " +
                    $"Got stuck at {current}. Skipping this spawn point.");
                return null;
            }

            path.Add(parent.Chunk);
            path.Reverse();

            return path;
        }

        /// <summary>
        /// Detect chokepoint chunks in the world.
        /// </summary>
        private void DetectChokepointChunks()
        {
            _empireTree.ChokepointChunks.Clear();

            foreach (var chunk in _landChunks)
            {
                var (width, isChokepoint) = AnalyzePassageWidth(chunk);

                if (isChokepoint && width <= Settings.ChokepointMaxWidth)
                {
                    _empireTree.ChokepointChunks.Add(chunk);
                }
            }

            Debug.Log($"[EmpireGrowth] Detected {_empireTree.ChokepointChunks.Count} chokepoint chunks");
        }

        /// <summary>
        /// Analyze if a chunk is a narrow passage (chokepoint).
        /// </summary>
        private (int width, bool isChokepoint) AnalyzePassageWidth(Vector2Int chunk)
        {
            var cx = chunk.x;
            var cy = chunk.y;
            var hasGrid = _grid != null;

            // Local helper: check if chunk is land using grid (O(1)) or HashSet fallback
            bool IsLand(int x, int y) => hasGrid ? _grid.IsLandSafe(x, y) : _landChunks.Contains(new Vector2Int(x, y));

            // Check if blocked on north-south axis
            var northBlocked = !IsLand(cx, cy + 1);
            var southBlocked = !IsLand(cx, cy - 1);

            if (northBlocked && southBlocked)
            {
                // Measure east-west width
                var width = 1;
                for (var dx = 1; dx <= Settings.ChokepointMaxWidth + 2; dx++)
                {
                    if (IsLand(cx + dx, cy)) width++;
                    else break;
                }
                for (var dx = -1; dx >= -(Settings.ChokepointMaxWidth + 2); dx--)
                {
                    if (IsLand(cx + dx, cy)) width++;
                    else break;
                }
                return (width, true);
            }

            // Check if blocked on east-west axis
            var eastBlocked = !IsLand(cx + 1, cy);
            var westBlocked = !IsLand(cx - 1, cy);

            if (eastBlocked && westBlocked)
            {
                // Measure north-south width
                var width = 1;
                for (var dz = 1; dz <= Settings.ChokepointMaxWidth + 2; dz++)
                {
                    if (IsLand(cx, cy + dz)) width++;
                    else break;
                }
                for (var dz = -1; dz >= -(Settings.ChokepointMaxWidth + 2); dz--)
                {
                    if (IsLand(cx, cy + dz)) width++;
                    else break;
                }
                return (width, true);
            }

            return (int.MaxValue, false);
        }

        /// <summary>
        /// Calculate score for assigning an unclaimed chunk to an empire.
        /// Higher score = better candidate. Uses weighted factors for adjacency, distance to capital, and size balance.
        /// </summary>
        private float CalculateClaimScore(Vector2Int chunk, EmpireExpansionTree.Node empire,
            int adjacentCount, float avgEmpireSize)
        {
            // Must meet minimum adjacency threshold
            const int minAdjacentRequired = 2;
            if (adjacentCount < minAdjacentRequired)
                return float.MinValue;

            // Distance from chunk to empire's capital
            var capitalChunk = WorldToChunkCoord(empire.WorldPosition);
            var distanceToCapital = Vector2Int.Distance(chunk, capitalChunk);

            // Size ratio (empire size / average size) - larger empires get penalized
            var sizeRatio = avgEmpireSize > 0 ? empire.OwnedChunks.Count / avgEmpireSize : 1f;

            // Calculate score: higher is better
            var score = adjacentCount * Settings.ClaimAdjacencyWeight
                      - distanceToCapital * Settings.ClaimDistancePenalty
                      - sizeRatio * Settings.ClaimSizeBalancePenalty;

            return score;
        }

        /// <summary>
        /// Detect large contiguous unclaimed land areas and spawn new empires there.
        /// Each new empire gets its own radial flood fill and child spawning, just like
        /// the initial mother-child tree expansion. This ensures significant territories
        /// get proper radial fills instead of being linearly filled by ClaimUnclaimedLandChunks.
        /// </summary>
        private void GapFillUnclaimedAreas(HashSet<Vector2Int> claimed)
        {
            var totalNewEmpires = 0;

            for (var iteration = 0; iteration < Settings.MaxGapFillIterations; iteration++)
            {
                // Collect all unclaimed land chunks
                var unclaimedLand = new List<Vector2Int>();
                foreach (var c in _landChunks)
                {
                    if (!claimed.Contains(c))
                        unclaimedLand.Add(c);
                }

                if (unclaimedLand.Count == 0) break;

                // Find connected components of unclaimed land
                var components = FindConnectedComponents(unclaimedLand);

                // Filter to components above minimum size
                var largeGaps = new List<HashSet<Vector2Int>>();
                foreach (var component in components)
                {
                    if (component.Count >= Settings.MinGapSizeForFill)
                        largeGaps.Add(component);
                }

                if (largeGaps.Count == 0) break;

                Debug.Log($"[GapFill] Iteration {iteration + 1}: {unclaimedLand.Count} unclaimed chunks, " +
                    $"{largeGaps.Count} large gaps (>= {Settings.MinGapSizeForFill} chunks)");

                // For each large gap, spawn a new empire at the point farthest from existing empires
                var empiresToExpand = new Queue<EmpireExpansionTree.Node>();
                var newEmpiresThisRound = 0;

                foreach (var gap in largeGaps)
                {
                    // Greedy multi-placement: keep placing empires in this gap until
                    // no more valid positions exist (respecting MinGapFillSpacing).
                    while (true)
                    {
                        // Find the chunk with maximum minimum-distance from all existing empires
                        Vector2Int bestChunk = default;
                        var bestMinDist = float.MinValue;

                        foreach (var chunk in gap)
                        {
                            // Check if this position is valid for gap-fill placement (relaxed spacing)
                            if (!IsValidGapFillPlacement(chunk, claimed))
                                continue;

                            // Find minimum distance to any existing empire
                            var minDist = float.MaxValue;
                            foreach (var empire in _empireTree.AllNodes)
                            {
                                var dist = Vector2Int.Distance(chunk, empire.Chunk);
                                if (dist < minDist)
                                    minDist = dist;
                            }

                            // We want the chunk that maximizes this minimum distance
                            if (minDist > bestMinDist)
                            {
                                bestMinDist = minDist;
                                bestChunk = chunk;
                            }
                        }

                        // No more valid positions in this gap
                        if (bestMinDist <= float.MinValue)
                        {
                            if (newEmpiresThisRound == 0 || gap == largeGaps[0])
                                Debug.Log($"[GapFill] No more valid positions in gap of {gap.Count} chunks");
                            break;
                        }

                        // Create a new standalone empire (like a mother, no parent)
                        // SpawnedFrom is null by default, so IsMother returns true automatically
                        var gapEmpire = new EmpireExpansionTree.Node
                        {
                            Id = _empireTree.AllNodes.Count,
                            Chunk = bestChunk,
                            WorldPosition = ChunkToWorldPosition(bestChunk)
                        };

                        _empireTree.MotherNodes.Add(gapEmpire);
                        _empireTree.AllNodes.Add(gapEmpire);
                        claimed.Add(bestChunk);
                        if (_grid != null) _grid.SetClaimed(bestChunk.x, bestChunk.y);
                        gapEmpire.OwnedChunks.Add(bestChunk);
                        gapEmpire.UpdateBoundsForChunk(bestChunk);
                        _empireTree.ExpansionOrder.Add(bestChunk);
                        _empireTree.ChunkToEmpire[bestChunk] = gapEmpire;

                        // Record in history for animation
                        _expansionHistory.RecordNewEmpire(gapEmpire);

                        // Track for animation
                        _expansionSequence.Add(gapEmpire.WorldPosition);

                        empiresToExpand.Enqueue(gapEmpire);
                        newEmpiresThisRound++;
                    }
                }

                if (newEmpiresThisRound == 0) break;

                // BFS flood fill for gap-fill empires (same logic as main expansion)
                var totalIterations = 0;
                var maxIterations = _landChunks.Count * 2;

                while (empiresToExpand.Count > 0 && totalIterations < maxIterations)
                {
                    var empire = empiresToExpand.Dequeue();
                    var childSpawnPoints = FloodFillEmpireTerritory(empire, claimed);
                    totalIterations++;

                    // Spawn children (same logic as main expansion)
                    foreach (var spawnPoint in childSpawnPoints)
                    {
                        var validChunk = FindNearestValidEmpirePlacement(spawnPoint.Chunk, claimed);
                        var validChunkClaimed = validChunk.HasValue && (_grid != null
                            ? _grid.IsClaimedSafe(validChunk.Value.x, validChunk.Value.y)
                            : claimed.Contains(validChunk.Value));
                        if (!validChunk.HasValue || validChunkClaimed)
                            continue;

                        var displacement = Vector2Int.Distance(spawnPoint.Chunk, validChunk.Value);
                        if (displacement > 3)
                            continue;

                        var child = new EmpireExpansionTree.Node
                        {
                            Id = _empireTree.AllNodes.Count,
                            Chunk = validChunk.Value,
                            WorldPosition = ChunkToWorldPosition(validChunk.Value),
                            SpawnedFrom = empire,
                            PathFromSpawner = spawnPoint.PathFromParent ?? new List<Vector2Int>()
                        };

                        empire.SpawnedChildren.Add(child);
                        _empireTree.AllNodes.Add(child);
                        claimed.Add(validChunk.Value);
                        if (_grid != null) _grid.SetClaimed(validChunk.Value.x, validChunk.Value.y);
                        child.OwnedChunks.Add(validChunk.Value);
                        child.UpdateBoundsForChunk(validChunk.Value);
                        _empireTree.ExpansionOrder.Add(validChunk.Value);
                        _empireTree.ChunkToEmpire[validChunk.Value] = child;

                        _empireTree.SpawnPaths.Add(new SpawnPath
                        {
                            FromNode = empire,
                            ToNode = child,
                            ChunkSequence = child.PathFromSpawner
                        });

                        // Record in history
                        _expansionHistory.RecordNewEmpire(child);

                        // Track for animation
                        _expansionSequence.Add(child.WorldPosition);

                        empiresToExpand.Enqueue(child);
                    }
                }

                totalNewEmpires += newEmpiresThisRound;
                Debug.Log($"[GapFill] Iteration {iteration + 1}: spawned {newEmpiresThisRound} new empires");
            }

            if (totalNewEmpires > 0)
            {
                Debug.Log($"[GapFill] Total: spawned {totalNewEmpires} gap-fill empires " +
                    $"(now {_empireTree.AllNodes.Count} total empires)");
            }
        }

        /// <summary>
        /// Claim unclaimed land chunks by assigning to adjacent empires using weighted scoring.
        /// Considers adjacency count, distance to capital, and territory size balance.
        /// </summary>
        private void ClaimUnclaimedLandChunks(HashSet<Vector2Int> claimed)
        {
            var unclaimedCount = 0;
            var unclaimedChunks = new List<Vector2Int>();
            foreach (var c in _landChunks)
            {
                if (!claimed.Contains(c))
                    unclaimedChunks.Add(c);
            }
            var initialUnclaimed = unclaimedChunks.Count;

            // Pre-compute average empire size (updated incrementally as chunks are claimed)
            var totalOwnedChunks = 0;
            foreach (var node in _empireTree.AllNodes)
                totalOwnedChunks += node.OwnedChunks.Count;

            float GetAverageEmpireSize() => _empireTree.AllNodes.Count > 0
                ? (float)totalOwnedChunks / _empireTree.AllNodes.Count
                : 1f;

            // Iteratively assign chunks using weighted scoring
            // This fills in gaps and jagged edges while maintaining balanced territories
            var nbuf = new Vector2Int[4]; // Reusable buffer for zero-alloc neighbor lookups
            var changed = true;
            while (changed && unclaimedChunks.Count > 0)
            {
                changed = false;
                var avgEmpireSize = GetAverageEmpireSize();

                for (var i = unclaimedChunks.Count - 1; i >= 0; i--)
                {
                    var chunk = unclaimedChunks[i];

                    // Count adjacent chunks per empire
                    var empireAdjacentCounts = new Dictionary<EmpireExpansionTree.Node, int>();
                    TerrainQueryService.GetNeighbors4(chunk, nbuf);
                    for (int d = 0; d < 4; d++)
                    {
                        if (_empireTree.ChunkToEmpire.TryGetValue(nbuf[d], out var empire))
                        {
                            empireAdjacentCounts.TryGetValue(empire, out var count);
                            empireAdjacentCounts[empire] = count + 1;
                        }
                    }

                    // Find empire with best score (considering adjacency, distance to capital, and size balance)
                    EmpireExpansionTree.Node bestEmpire = null;
                    var bestScore = float.MinValue;

                    foreach (var kvp in empireAdjacentCounts)
                    {
                        var score = CalculateClaimScore(chunk, kvp.Key, kvp.Value, avgEmpireSize);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestEmpire = kvp.Key;
                        }
                    }

                    if (bestEmpire != null && bestScore > float.MinValue)
                    {
                        bestEmpire.OwnedChunks.Add(chunk);
                        _empireTree.ChunkToEmpire[chunk] = bestEmpire;
                        claimed.Add(chunk);
                        unclaimedChunks.RemoveAt(i);
                        unclaimedCount++;
                        totalOwnedChunks++; // Keep average in sync
                        changed = true;

                        // Record in history for animation
                        _expansionHistory.RecordChunkClaim(chunk, bestEmpire.Id);
                    }
                }
            }

            // Fallback: assign truly isolated chunks to nearest empire by distance
            // These are chunks with no adjacent empire territory at all
            // Also factors in size balance - prefer smaller empires when distances are similar
            var isolatedCount = 0;
            var avgEmpireSizeFallback = GetAverageEmpireSize();

            foreach (var chunk in unclaimedChunks.ToList())
            {
                EmpireExpansionTree.Node bestEmpire = null;
                var bestAdjustedDist = float.MaxValue;

                foreach (var empire in _empireTree.AllNodes)
                {
                    if (empire.OwnedChunks.Count == 0) continue;

                    // Use distance to capital instead of nearest owned chunk for consistency
                    var capitalChunk = WorldToChunkCoord(empire.WorldPosition);
                    var distToCapital = Vector2Int.Distance(chunk, capitalChunk);

                    // Adjust distance by size penalty - larger empires are penalized
                    var sizeRatio = avgEmpireSizeFallback > 0 ? empire.OwnedChunks.Count / avgEmpireSizeFallback : 1f;
                    var adjustedDist = distToCapital + (sizeRatio * Settings.ClaimSizeBalancePenalty);

                    if (adjustedDist < bestAdjustedDist)
                    {
                        bestAdjustedDist = adjustedDist;
                        bestEmpire = empire;
                    }
                }

                if (bestEmpire != null)
                {
                    bestEmpire.OwnedChunks.Add(chunk);
                    _empireTree.ChunkToEmpire[chunk] = bestEmpire;
                    claimed.Add(chunk);
                    unclaimedChunks.Remove(chunk);
                    isolatedCount++;
                    _expansionHistory.RecordChunkClaim(chunk, bestEmpire.Id);
                }
            }

            // Log results
            if (unclaimedCount > 0 || isolatedCount > 0 || unclaimedChunks.Count > 0)
            {
                Debug.Log($"[EmpireGrowth] Claimed {unclaimedCount} adjacent chunks, {isolatedCount} isolated chunks, " +
                    $"{unclaimedChunks.Count} remain unclaimed (of {initialUnclaimed} initial)");
            }
        }

        /// <summary>
        /// Find all connected components in a set of chunks using flood-fill.
        /// Returns a list of sets, each containing the chunks in one connected component.
        /// </summary>
        private List<HashSet<Vector2Int>> FindConnectedComponents(ICollection<Vector2Int> chunks)
        {
            var components = new List<HashSet<Vector2Int>>();
            var visited = new HashSet<Vector2Int>();
            var chunkSet = new HashSet<Vector2Int>(chunks);

            foreach (var startChunk in chunks)
            {
                if (visited.Contains(startChunk)) continue;

                // Flood-fill to find connected component
                var component = new HashSet<Vector2Int>();
                var queue = new Queue<Vector2Int>();
                queue.Enqueue(startChunk);
                visited.Add(startChunk);

                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    component.Add(current);

                    // Check all neighbors
                    foreach (var neighbor in GetNeighborChunks(current))
                    {
                        if (chunkSet.Contains(neighbor) && !visited.Contains(neighbor))
                        {
                            visited.Add(neighbor);
                            queue.Enqueue(neighbor);
                        }
                    }
                }

                components.Add(component);
            }

            return components;
        }

        /// <summary>
        /// Calculate empire's defensive strength.
        /// </summary>
        private float CalculateEmpireDefenseStrength(EmpireExpansionTree.Node empire)
        {
            if (empire.OwnedChunks.Count == 0) return 0;

            float strength = empire.OwnedChunks.Count; // Base = size

            // Elevation bonus
            var avgElevation = empire.OwnedChunks.Average(c => GetChunkElevation(c));
            if (Settings.UseParameterCurves && Settings.ElevationDefenseCurve != null)
                strength += Settings.ElevationDefenseCurve.Evaluate(avgElevation);
            else
                strength += avgElevation * Settings.ElevationDefenseBonus;

            // Island bonus
            if (IsIslandEmpire(empire))
            {
                strength *= Settings.IslandDefenseBonus;
            }

            // Coastal bonus
            var coastalRatio = GetCoastalRatio(empire);
            strength *= (1f + coastalRatio * 0.5f);

            // Chokepoint bonus
            if (Settings.DetectChokepoints)
            {
                var chokepointCount = empire.OwnedChunks.Count(c => _empireTree.ChokepointChunks.Contains(c));
                strength += chokepointCount * Settings.ChokepointDefenseBonus;
            }

            // Biome defense bonuses
            if (Settings.UseBiomeCosts)
            {
                var avgBiomeBonus = empire.OwnedChunks.Average(c => Settings.BiomeCosts.GetDefenseBonus(GetChunkBiome(c)));
                strength *= avgBiomeBonus;
            }

            // Influence decay - edges are weaker
            if (Settings.UseInfluenceDecay)
            {
                var avgInfluence = empire.OwnedChunks.Average(c => GetChunkInfluence(empire, c));
                strength *= avgInfluence;
            }

            return strength;
        }

        /// <summary>
        /// Calculate attack strength against a target empire.
        /// </summary>
        private float CalculateAttackStrength(EmpireExpansionTree.Node attacker, EmpireExpansionTree.Node defender)
        {
            float strength = attacker.OwnedChunks.Count;

            // Water crossing penalty
            var crossingPenalty = CalculateCrossingPenalty(attacker, defender);
            strength /= crossingPenalty;

            // Elevation disadvantage
            var attackerElevation = GetChunkElevation(attacker.Chunk);
            var defenderElevation = GetChunkElevation(defender.Chunk);
            if (defenderElevation > attackerElevation)
            {
                var elevDiff = defenderElevation - attackerElevation;
                if (Settings.UseParameterCurves && Settings.ElevationDefenseCurve != null)
                    strength /= (1f + Settings.ElevationDefenseCurve.Evaluate(elevDiff));
                else
                    strength /= (1f + elevDiff * Settings.ElevationDefenseBonus);
            }

            return strength;
        }

        /// <summary>
        /// Calculate crossing penalty between two empires.
        /// </summary>
        private float CalculateCrossingPenalty(EmpireExpansionTree.Node attacker, EmpireExpansionTree.Node defender)
        {
            // Find border chunks between attacker and defender
            var borderPairs = new List<(Vector2Int attacker, Vector2Int defender)>();
            foreach (var attackerChunk in attacker.OwnedChunks)
            {
                foreach (var neighbor in GetNeighborChunks(attackerChunk))
                {
                    if (defender.OwnedChunks.Contains(neighbor))
                    {
                        borderPairs.Add((attackerChunk, neighbor));
                    }
                }
            }

            if (borderPairs.Count > 0)
            {
                // Check if there's inland water at the border (river/lake/swamp crossing)
                var hasWaterAtBorder = borderPairs.Any(pair => HasInlandWaterBorder(pair.attacker, pair.defender));
                if (hasWaterAtBorder)
                    return Settings.InlandWaterCrossingPenalty;

                return 1f; // Direct land border, no penalty
            }

            // No shared border - must cross ocean
            return Settings.OceanCrossingPenalty;
        }

        /// <summary>
        /// Check if empire is completely surrounded by water.
        /// </summary>
        private bool IsIslandEmpire(EmpireExpansionTree.Node empire)
        {
            var hasGrid = _grid != null;
            foreach (var chunk in empire.OwnedChunks)
            {
                int cx = chunk.x, cy = chunk.y;
                for (int d = 0; d < 4; d++)
                {
                    var nx = cx + _dx4[d];
                    var ny = cy + _dy4[d];
                    var neighborIsLand = hasGrid ? _grid.IsLandSafe(nx, ny) : _landChunks.Contains(new Vector2Int(nx, ny));
                    if (neighborIsLand && !empire.OwnedChunks.Contains(new Vector2Int(nx, ny)))
                        return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Get ratio of coastal chunks to total.
        /// </summary>
        private float GetCoastalRatio(EmpireExpansionTree.Node empire)
        {
            if (empire.OwnedChunks.Count == 0) return 0;

            var hasGrid = _grid != null;
            var coastalCount = 0;
            foreach (var chunk in empire.OwnedChunks)
            {
                int cx = chunk.x, cy = chunk.y;
                for (int d = 0; d < 4; d++)
                {
                    var nx = cx + _dx4[d];
                    var ny = cy + _dy4[d];
                    var neighborIsLand = hasGrid ? _grid.IsLandSafe(nx, ny) : _landChunks.Contains(new Vector2Int(nx, ny));
                    if (!neighborIsLand)
                    {
                        coastalCount++;
                        break;
                    }
                }
            }

            return (float)coastalCount / empire.OwnedChunks.Count;
        }

        /// <summary>
        /// Get influence at a chunk based on distance from empire center.
        /// </summary>
        private float GetChunkInfluence(EmpireExpansionTree.Node empire, Vector2Int chunk)
        {
            if (!Settings.UseInfluenceDecay) return 1f;

            var distance = Vector2Int.Distance(empire.Chunk, chunk);
            var decay = 1f - (distance * Settings.InfluenceDecayRate);
            return Mathf.Max(Settings.MinInfluence, decay);
        }

        /// <summary>
        /// Remove empires that have no chunks.
        /// </summary>
        private void CleanupEmptyEmpires() => _cleanup.CleanupEmptyEmpires(_empireTree, _coveragePoints, _coverageChunks);

        /// <summary>
        /// Rebuild coverage points and chunk-to-point-index from empire tree.
        /// Uses the validated empire.WorldPosition - ensures points are at valid placements.
        /// </summary>
        private void RebuildCoverageDataFromEmpireTree()
        {
            _coveragePoints.Clear();
            _coverageChunks.Clear();
            _chunkToPointIndex.Clear();

            var empireToPointIndex = new Dictionary<EmpireExpansionTree.Node, int>();
            var pointIndex = 0;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("[EmpireGrowth] RebuildCoverageData - Empire positions:");

            // Helper to check if empire has land chunks (MUST match gizmo's NodeHasLandChunks exactly)
            var hasGridLocal = _grid != null;
            bool EmpireHasLandChunks(EmpireExpansionTree.Node node) =>
                hasGridLocal
                    ? node.OwnedChunks.Any(c => _grid.IsLandSafe(c.x, c.y))
                    : node.OwnedChunks.Any(c => _landChunks.Contains(c));

            foreach (var empire in _empireTree.AllNodes)
            {
                // Use EXACT same filter as gizmo's NodeHasLandChunks
                // Gizmo: node.OwnedChunks.Any(c => landChunks.Contains(c))
                if (!EmpireHasLandChunks(empire))
                    continue;

                // Use the validated WorldPosition - this is the actual capital location
                // empire.Chunk is derived from WorldPosition via WorldToChunkCoord
                _coveragePoints.Add(empire.WorldPosition);
                _coverageChunks.Add(empire.Chunk);
                empireToPointIndex[empire] = pointIndex;

                sb.AppendLine($"  Empire {empire.Id}: Chunk={empire.Chunk}, WorldPos=({empire.WorldPosition.x:F1}, {empire.WorldPosition.z:F1})");

                pointIndex++;
            }

            Debug.Log(sb.ToString());

            // Build chunk-to-point-index from ChunkToEmpire
            foreach (var kvp in _empireTree.ChunkToEmpire)
            {
                if (empireToPointIndex.TryGetValue(kvp.Value, out var idx))
                    _chunkToPointIndex[kvp.Key] = idx;
            }

            Debug.Log($"[EmpireGrowth] RebuildCoverageData: {_coveragePoints.Count} points, " +
                      $"{_chunkToPointIndex.Count} chunk mappings");
        }

        /// <summary>
        /// Synchronize OwnedChunks with ChunkToEmpire mapping.
        /// </summary>
        private void SyncOwnedChunksWithMapping() => _cleanup.SyncOwnedChunksWithMapping(_empireTree);

        /// <summary>
        /// Find valid placement positions for all empires.
        /// Places each point as close as possible to the centroid of its territory.
        /// If no valid position exists, dissolves the empire and recalculates centroids for absorbing territories.
        /// </summary>
        private void FindValidPlacementPositions()
        {
            var usedTiles = new HashSet<SmallHexTile>();
            var affectedEmpires = new HashSet<EmpireExpansionTree.Node>();

            // Clear border interior cache for this placement pass
            _empireBorderInteriorCache = new Dictionary<EmpireExpansionTree.Node, HashSet<Vector2Int>>();

            // Keep dissolving until all remaining empires have valid positions
            bool anyDissolved;
            do
            {
                anyDissolved = false;
                var empiresToDissolve = new List<EmpireExpansionTree.Node>();

                foreach (var empire in _empireTree.AllNodes)
                {
                    // Skip if already has a valid position set this iteration
                    if (usedTiles.Contains(SmallHexTile.FromPosition(empire.WorldPosition, Dimensions.OVERWORLD)))
                        continue;

                    var oldPosition = empire.WorldPosition;
                    var validPos = FindValidPositionNearCentroid(empire, usedTiles);

                    if (validPos.HasValue)
                    {
                        empire.WorldPosition = validPos.Value;
                        empire.Chunk = WorldToChunkCoord(validPos.Value);
                        usedTiles.Add(SmallHexTile.FromPosition(validPos.Value, Dimensions.OVERWORLD));

                        // Record capital movement for animation
                        if (Vector3.Distance(oldPosition, validPos.Value) > 0.1f)
                        {
                            _expansionHistory.RecordCapitalMovement(empire.Id, oldPosition, validPos.Value);
                        }
                    }
                    else
                    {
                        empiresToDissolve.Add(empire);
                    }
                }

                // Dissolve empires without valid positions
                if (empiresToDissolve.Count > 0)
                {
                    anyDissolved = true;
                    Debug.Log($"[EmpireGrowth] Dissolving {empiresToDissolve.Count} empires without valid placements");

                    foreach (var empire in empiresToDissolve)
                    {
                        // Track which empires will absorb chunks (need to recalculate their centroids)
                        foreach (var chunk in empire.OwnedChunks)
                        {
                            foreach (var neighbor in GetNeighborChunks(chunk))
                            {
                                if (_empireTree.ChunkToEmpire.TryGetValue(neighbor, out var neighborEmpire) &&
                                    neighborEmpire != empire)
                                {
                                    affectedEmpires.Add(neighborEmpire);
                                }
                            }
                        }

                        DissolveEmpireToNeighbors(empire);
                    }

                    // Clean up empty empires
                    CleanupEmptyEmpires();

                    // Rebuild mappings after dissolution
                    _empireTree.RebuildChunkMapping();
                    SyncOwnedChunksWithMapping();

                    // Clear used tiles for affected empires so they recalculate positions
                    foreach (var affected in affectedEmpires)
                    {
                        if (_empireTree.AllNodes.Contains(affected))
                        {
                            var tile = SmallHexTile.FromPosition(affected.WorldPosition, Dimensions.OVERWORLD);
                            usedTiles.Remove(tile);
                        }
                    }
                    affectedEmpires.Clear();
                }
            } while (anyDissolved);
        }

        /// <summary>
        /// Find a valid position as close as possible to the territory's centroid.
        /// Uses a single radial LargeHexTile search from the centroid, expanding outward
        /// in rings until finding a valid position. This ensures we always find the
        /// closest valid position regardless of chunk boundaries.
        /// </summary>
        private Vector3? FindValidPositionNearCentroid(EmpireExpansionTree.Node empire, HashSet<SmallHexTile> usedTiles)
        {
            // Get land chunks owned by this empire (from ChunkToEmpire as source of truth)
            var hasGridLocal = _grid != null;
            var ownedChunks = _empireTree.ChunkToEmpire
                .Where(kvp => kvp.Value == empire && (hasGridLocal ? _grid.IsLandSafe(kvp.Key.x, kvp.Key.y) : _landChunks.Contains(kvp.Key)))
                .Select(kvp => kvp.Key)
                .ToHashSet();

            if (ownedChunks.Count == 0)
                return null;

            // Calculate centroid world position from all owned chunks
            var centroidX = ownedChunks.Average(c => ChunkToWorldPosition(c).x);
            var centroidZ = ownedChunks.Average(c => ChunkToWorldPosition(c).z);
            var centroidWorld = new Vector3(centroidX, 0, centroidZ);

            // Convert centroid to LargeHexTile - this is our search starting point
            var centroidLargeHex = LargeHexTile.FromPosition(centroidWorld, Dimensions.OVERWORLD);

            // Calculate maximum search radius based on territory size
            // 1 chunk ≈ 32 large hexes, search up to territory diameter + buffer
            var maxChunkDist = ownedChunks.Max(c =>
                Mathf.Abs(c.x - (float)ownedChunks.Average(ch => ch.x)) +
                Mathf.Abs(c.y - (float)ownedChunks.Average(ch => ch.y)));
            var maxSearchRadius = Mathf.Max(128, (int)(maxChunkDist * 40)); // ~40 large hexes per chunk diameter

            // Single radial search from centroid LargeHexTile
            // This naturally searches closest positions first, crossing chunk boundaries
            for (int radius = 0; radius <= maxSearchRadius; radius++)
            {
                IEnumerable<LargeHexTile> tilesToCheck;
                if (radius == 0)
                {
                    tilesToCheck = new[] { centroidLargeHex };
                }
                else
                {
                    tilesToCheck = centroidLargeHex.Ring(radius);
                }

                foreach (var largeHex in tilesToCheck)
                {
                    var validPos = ValidateLargeHexForCapital(largeHex, usedTiles, empire);
                    if (validPos.HasValue)
                        return validPos;
                }
            }

            return null;
        }

        /// <summary>
        /// Find chunks that are at least borderBuffer away from empire borders and water.
        /// Uses morphological erosion - removes border chunks repeatedly.
        /// </summary>
        private HashSet<Vector2Int> FindInteriorChunks(EmpireExpansionTree.Node empire,
            HashSet<Vector2Int> ownedChunks, int borderBuffer)
        {
            if (borderBuffer <= 0)
                return new HashSet<Vector2Int>(ownedChunks);

            var hasGridLocal = _grid != null;
            var interior = new HashSet<Vector2Int>(ownedChunks);

            // Erode from borders multiple times
            for (int i = 0; i < borderBuffer; i++)
            {
                var toRemove = new HashSet<Vector2Int>();
                foreach (var chunk in interior)
                {
                    int cx = chunk.x, cy = chunk.y;
                    for (int d = 0; d < 4; d++)
                    {
                        var nx = cx + _dx4[d];
                        var ny = cy + _dy4[d];
                        var neighbor = new Vector2Int(nx, ny);
                        // Check if neighbor is outside territory (empire border) or water
                        var neighborIsLand = hasGridLocal ? _grid.IsLandSafe(nx, ny) : _landChunks.Contains(neighbor);
                        var isOutside = !ownedChunks.Contains(neighbor) || !neighborIsLand;
                        if (isOutside)
                        {
                            toRemove.Add(chunk);
                            break;
                        }
                    }
                }
                interior.ExceptWith(toRemove);
                if (interior.Count == 0) break;
            }

            return interior;
        }

        /// <summary>
        /// Find chunks that are at least borderBuffer away from OTHER empires.
        /// Unlike FindInteriorChunks, this ignores water/coastline borders - only considers empire-empire borders.
        /// Island empires (no neighboring empires) naturally return all owned chunks since there are no
        /// empire borders to avoid.
        /// </summary>
        private HashSet<Vector2Int> FindChunksAwayFromEmpireBorders(EmpireExpansionTree.Node empire,
            HashSet<Vector2Int> ownedChunks, int borderBuffer)
        {
            if (borderBuffer <= 0)
                return new HashSet<Vector2Int>(ownedChunks);

            var interior = new HashSet<Vector2Int>(ownedChunks);
            var nbuf = new Vector2Int[4]; // Reusable buffer for zero-alloc neighbor lookups

            // Erode from empire-empire borders multiple times
            for (int i = 0; i < borderBuffer; i++)
            {
                var toRemove = new HashSet<Vector2Int>();
                foreach (var chunk in interior)
                {
                    TerrainQueryService.GetNeighbors4(chunk, nbuf);
                    for (int d = 0; d < 4; d++)
                    {
                        // Only consider it a border if neighbor belongs to ANOTHER empire
                        // Water/unclaimed chunks are NOT considered borders here
                        if (_empireTree.ChunkToEmpire.TryGetValue(nbuf[d], out var neighborEmpire) &&
                            neighborEmpire != empire)
                        {
                            toRemove.Add(chunk);
                            break;
                        }
                    }
                }
                interior.ExceptWith(toRemove);
                if (interior.Count == 0) break;
            }

            return interior;
        }

        /// <summary>
        /// Find a valid position within a chunk using radial LargeHexTile flood-fill.
        /// Searches outward from chunk center in expanding rings until finding a valid position.
        /// Validates: territory ownership, land type, water distance, building distance, and uniqueness.
        /// </summary>
        private Vector3? FindValidPositionInChunk(Vector2Int chunk, HashSet<SmallHexTile> usedTiles,
            EmpireExpansionTree.Node empire)
        {
            var chunkCenter = ChunkToWorldPosition(chunk);
            var centerLargeHex = LargeHexTile.FromPosition(chunkCenter, Dimensions.OVERWORLD);

            // Maximum search radius in large hex tiles (1 chunk ≈ 32 large hexes, search up to 2 chunks)
            const int maxSearchRadius = 64;

            // Search outward in expanding rings from chunk center
            for (int radius = 0; radius <= maxSearchRadius; radius++)
            {
                IEnumerable<LargeHexTile> tilesToCheck;
                if (radius == 0)
                {
                    tilesToCheck = new[] { centerLargeHex };
                }
                else
                {
                    tilesToCheck = centerLargeHex.Ring(radius);
                }

                foreach (var largeHex in tilesToCheck)
                {
                    var validPos = ValidateLargeHexForCapital(largeHex, usedTiles, empire);
                    if (validPos.HasValue)
                        return validPos;
                }
            }

            return null;
        }

        /// <summary>
        /// Validate a LargeHexTile for capital placement with all criteria.
        /// Returns the snapped world position if valid, null otherwise.
        /// Checks: uniqueness, territory ownership, land type, water distance, building distance, 
        /// empire border distance, region bounds.
        /// </summary>
        private Vector3? ValidateLargeHexForCapital(LargeHexTile largeHex, HashSet<SmallHexTile> usedTiles,
            EmpireExpansionTree.Node empire)
        {
            var worldPos = largeHex.ToCenterPosition();

            // 1. Check SmallHexTile uniqueness (prevent duplicate capitals)
            var smallHex = SmallHexTile.FromPosition(worldPos, Dimensions.OVERWORLD);
            if (usedTiles.Contains(smallHex))
                return null;

            var snapped = smallHex.ToCenterPosition(addFloatingOriginOffset: true);

            // 2. Verify position is in this empire's territory
            var snappedChunk = WorldToChunkCoord(snapped);
            if (!_empireTree.ChunkToEmpire.TryGetValue(snappedChunk, out var owner) || owner != empire)
                return null;

            // 3. CRITICAL: Verify position is on valid land (terrain data check)
            if (!_terrain.IsPositionOnLand(snapped))
                return null;

            // 3b. Check excluded biomes for watchtower placement
            if (Settings.ExcludedBiomesForPlacement.Count > 0)
            {
                var chunkBiome = GetChunkBiome(snappedChunk);
                if (Settings.ExcludedBiomesForPlacement.Contains(chunkBiome))
                    return null;
            }

            // 4. Check distance from ocean/coastline - large hex tile level
            if (Settings.MinLargeHexDistanceFromOcean > 0)
            {
                if (_terrain.IsLargeHexNearOcean(largeHex, Settings.MinLargeHexDistanceFromOcean))
                    return null;
            }

            // 4b. Check distance from inland water (lakes/rivers/swamps) - large hex tile level
            if (Settings.MinLargeHexDistanceFromInlandWater > 0)
            {
                if (_terrain.IsLargeHexNearInlandWater(largeHex, Settings.MinLargeHexDistanceFromInlandWater))
                    return null;
            }

            // 5. Check distance from existing buildings
            if (Settings.MinDistanceFromBuildings > 0)
            {
                if (IsTooCloseToExistingBuilding(snapped))
                    return null;
            }

            // 5b. Check distance from existing player claims
            if (Settings.MinDistanceFromClaims > 0)
            {
                if (IsTooCloseToExistingClaim(snapped))
                    return null;
            }

            // 6. Check distance from other empire borders (not water/coastline)
            // Island empires naturally pass this check since they have no neighboring empires
            if (Settings.MinDistanceFromBorder > 0 && _empireBorderInteriorCache != null)
            {
                if (!_empireBorderInteriorCache.TryGetValue(empire, out var validChunks))
                {
                    validChunks = FindChunksAwayFromEmpireBorders(empire,
                        empire.OwnedChunks.ToHashSet(), Settings.MinDistanceFromBorder);
                    _empireBorderInteriorCache[empire] = validChunks;
                }
                if (!validChunks.Contains(snappedChunk))
                    return null;
            }

            // 7. Verify position is within world region bounds
            if (!T_PlacementUtilities.FindRegionIdForLocation(snapped, out _, out _))
                return null;

            return snapped;
        }

        /// <summary>
        /// Final validation: ensure every empire's position is within its own territory.
        /// First tries to MOVE points to valid positions. Only dissolves if no valid position exists.
        /// </summary>
        private void ValidateEmpirePositionOwnership()
        {
            var usedTiles = new HashSet<SmallHexTile>();
            var empiresToDissolve = new List<EmpireExpansionTree.Node>();
            var movedCount = 0;

            foreach (var empire in _empireTree.AllNodes.ToList())
            {
                if (empire.OwnedChunks.Count == 0) continue;

                var posChunk = WorldToChunkCoord(empire.WorldPosition);
                var currentTile = SmallHexTile.FromPosition(empire.WorldPosition, Dimensions.OVERWORLD);

                // Check if position is valid (in own territory and not duplicate)
                var positionValid = _empireTree.ChunkToEmpire.TryGetValue(posChunk, out var owner) &&
                                    owner == empire &&
                                    !usedTiles.Contains(currentTile);

                if (positionValid)
                {
                    usedTiles.Add(currentTile);
                    continue;
                }

                // Position is invalid - find a valid position inside this empire's territory
                var oldPosition = empire.WorldPosition;
                var validPos = FindAnyValidPositionInTerritory(empire, usedTiles);
                if (validPos.HasValue)
                {
                    empire.WorldPosition = validPos.Value;
                    empire.Chunk = WorldToChunkCoord(validPos.Value);
                    usedTiles.Add(SmallHexTile.FromPosition(validPos.Value, Dimensions.OVERWORLD));
                    movedCount++;
                    Debug.Log($"[EmpireGrowth] Moved empire {empire.Id} point to valid position in its territory");

                    // Record capital movement for animation
                    if (Vector3.Distance(oldPosition, validPos.Value) > 0.1f)
                    {
                        _expansionHistory.RecordCapitalMovement(empire.Id, oldPosition, validPos.Value);
                    }
                }
                else
                {
                    Debug.LogWarning($"[EmpireGrowth] Empire {empire.Id} has no valid position - will dissolve");
                    empiresToDissolve.Add(empire);
                }
            }

            if (movedCount > 0)
            {
                Debug.Log($"[EmpireGrowth] Validation: moved {movedCount} empire points to valid positions");
            }

            // Dissolve empires with no valid position
            if (empiresToDissolve.Count > 0)
            {
                Debug.Log($"[EmpireGrowth] Dissolving {empiresToDissolve.Count} empires with no valid position");

                var affectedEmpires = new HashSet<EmpireExpansionTree.Node>();
                foreach (var empire in empiresToDissolve)
                {
                    DissolveEmpireToNeighbors(empire, affectedEmpires);
                }

                CleanupEmptyEmpires();
                _empireTree.RebuildChunkMapping();
                SyncOwnedChunksWithMapping();

                // Cascade recalculation: move capitals for empires that absorbed chunks
                RecalculateAffectedCentroids(affectedEmpires);

                // Recursively validate in case dissolution changed things
                ValidateEmpirePositionOwnership();
            }
        }

        /// <summary>
        /// Assign every unclaimed land chunk to the nearest empire (by chunk Manhattan distance).
        /// Useful as a fallback when empire dissolution leaves unclaimed gaps.
        /// Can be called externally (e.g. from a UI button) to patch gaps in an existing empire tree.
        /// </summary>
        public void FillUnclaimedLandChunks()
        {
            if (_empireTree == null || _empireTree.AllNodes.Count == 0) return;

            // Auto-detect land chunks if not loaded yet (e.g. working from "Show Existing Empires")
            var landSet = _globalLandChunks.Count > 0 ? _globalLandChunks : _landChunks;
            if (landSet.Count == 0)
            {
                DetectLandChunks();
                landSet = _globalLandChunks.Count > 0 ? _globalLandChunks : _landChunks;
            }

            if (landSet.Count == 0)
            {
                Debug.LogWarning("[CoverageDistribution] FillUnclaimedLandChunks: no land chunks found after detection");
                return;
            }

            var unclaimed = new List<Vector2Int>();
            foreach (var chunk in landSet)
            {
                if (!_empireTree.ChunkToEmpire.ContainsKey(chunk))
                    unclaimed.Add(chunk);
            }

            if (unclaimed.Count == 0) return;

            var assigned = 0;
            foreach (var chunk in unclaimed)
            {
                EmpireExpansionTree.Node nearest = null;
                var bestDist = float.MaxValue;

                // Check cardinal/diagonal neighbors first (fast path)
                for (var dx = -1; dx <= 1; dx++)
                    for (var dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        var neighbor = new Vector2Int(chunk.x + dx, chunk.y + dz);
                        if (_empireTree.ChunkToEmpire.TryGetValue(neighbor, out var ownerEmpire))
                        {
                            var dist = Mathf.Abs(dx) + Mathf.Abs(dz);
                            if (dist < bestDist)
                            {
                                bestDist = dist;
                                nearest = ownerEmpire;
                            }
                        }
                    }

                // If no immediate neighbor found, BFS outward
                if (nearest == null)
                {
                    for (var radius = 2; radius <= 20 && nearest == null; radius++)
                    {
                        for (var dx = -radius; dx <= radius && nearest == null; dx++)
                        {
                            var dz1 = radius - Mathf.Abs(dx);
                            var dz2 = -dz1;

                            var n1 = new Vector2Int(chunk.x + dx, chunk.y + dz1);
                            if (_empireTree.ChunkToEmpire.TryGetValue(n1, out var owner1))
                            {
                                nearest = owner1;
                                break;
                            }

                            if (dz1 != dz2)
                            {
                                var n2 = new Vector2Int(chunk.x + dx, chunk.y + dz2);
                                if (_empireTree.ChunkToEmpire.TryGetValue(n2, out var owner2))
                                {
                                    nearest = owner2;
                                    break;
                                }
                            }
                        }
                    }
                }

                if (nearest != null)
                {
                    _empireTree.ChunkToEmpire[chunk] = nearest;
                    nearest.OwnedChunks.Add(chunk);
                    assigned++;
                }
            }

            if (assigned > 0)
            {
                Debug.Log($"[CoverageDistribution] FillUnclaimedLandChunks: assigned {assigned}/{unclaimed.Count} unclaimed chunks to nearest empires");
                _empireTree.RebuildChunkMapping();

                // Commit to DB: group assigned chunks by watchtower entity ID
                var globalConn = T_WorldControllerConnection.GlobalConnection;
                if (globalConn != null)
                {
                    var chunksByWatchtower = new Dictionary<ulong, List<ulong>>();
                    foreach (var chunk in unclaimed)
                    {
                        if (!_empireTree.ChunkToEmpire.TryGetValue(chunk, out var owner)) continue;
                        if (owner.WatchtowerEntityId == 0) continue;

                        if (!chunksByWatchtower.TryGetValue(owner.WatchtowerEntityId, out var list))
                        {
                            list = new List<ulong>();
                            chunksByWatchtower[owner.WatchtowerEntityId] = list;
                        }

                        var chunkCoords = new ChunkCoordinates((short)chunk.x, (short)chunk.y, Dimensions.OVERWORLD);
                        list.Add(chunkCoords.ChunkIndex);
                    }

                    foreach (var kvp in chunksByWatchtower)
                        globalConn.Reducers.AdminAssignEmpireChunks(kvp.Value, kvp.Key);
                }
            }
        }

        /// <summary>
        /// Find ANY valid position inside an empire's territory using radial LargeHexTile search.
        /// Uses ChunkToEmpire as source of truth. Searches from centroid outward.
        /// </summary>
        private Vector3? FindAnyValidPositionInTerritory(EmpireExpansionTree.Node empire, HashSet<SmallHexTile> usedTiles)
        {
            // Get all chunks owned by this empire according to ChunkToEmpire
            var ownedChunks = _empireTree.ChunkToEmpire
                .Where(kvp => kvp.Value == empire)
                .Select(kvp => kvp.Key)
                .ToList();

            if (ownedChunks.Count == 0) return null;

            // Calculate centroid of owned chunks
            var centroidX = ownedChunks.Average(c => ChunkToWorldPosition(c).x);
            var centroidZ = ownedChunks.Average(c => ChunkToWorldPosition(c).z);
            var centroidPos = new Vector3(centroidX, 0, centroidZ);

            // Start radial search from centroid LargeHexTile
            var centerLargeHex = LargeHexTile.FromPosition(centroidPos, Dimensions.OVERWORLD);

            // Search through all owned chunks, sorted by distance from centroid
            var sortedChunks = ownedChunks
                .OrderBy(c =>
                {
                    var pos = ChunkToWorldPosition(c);
                    return (pos.x - centroidX) * (pos.x - centroidX) + (pos.z - centroidZ) * (pos.z - centroidZ);
                })
                .ToList();

            // For each chunk, do radial search within it
            foreach (var chunk in sortedChunks)
            {
                var validPos = FindValidPositionInChunk(chunk, usedTiles, empire);
                if (validPos.HasValue)
                    return validPos;
            }

            return null;
        }

        /// <summary>
        /// Dissolve an empire by distributing its chunks to neighboring empires.
        /// </summary>
        private void DissolveEmpireToNeighbors(EmpireExpansionTree.Node empire)
        {
            DissolveEmpireToNeighbors(empire, null);
        }

        /// <summary>
        /// Dissolve an empire by distributing its chunks to neighboring empires.
        /// Optionally tracks affected empires for cascade recalculation.
        /// </summary>
        private void DissolveEmpireToNeighbors(EmpireExpansionTree.Node empire,
            HashSet<EmpireExpansionTree.Node> affectedEmpires)
        {
            var chunksToDistribute = empire.OwnedChunks.ToList();

            foreach (var chunk in chunksToDistribute)
            {
                // Find neighboring empires
                var neighborEmpires = new Dictionary<EmpireExpansionTree.Node, int>();
                foreach (var neighbor in GetNeighborChunks(chunk))
                {
                    if (_empireTree.ChunkToEmpire.TryGetValue(neighbor, out var neighborEmpire) &&
                        neighborEmpire != empire)
                    {
                        neighborEmpires.TryGetValue(neighborEmpire, out var count);
                        neighborEmpires[neighborEmpire] = count + 1;
                    }
                }

                // Assign to neighbor with most adjacent chunks
                if (neighborEmpires.Count > 0)
                {
                    var bestNeighbor = neighborEmpires.OrderByDescending(kvp => kvp.Value).First().Key;
                    empire.OwnedChunks.Remove(chunk);
                    bestNeighbor.OwnedChunks.Add(chunk);
                    _empireTree.ChunkToEmpire[chunk] = bestNeighbor;

                    // Record dissolution in history
                    _expansionHistory?.RecordDissolution(chunk, bestNeighbor.Id, empire.Id);

                    // Track for cascade recalculation
                    affectedEmpires?.Add(bestNeighbor);
                }
                else
                {
                    // No neighbors - just remove from empire
                    empire.OwnedChunks.Remove(chunk);
                    _empireTree.ChunkToEmpire.Remove(chunk);
                }
            }

            // Remove empire from tree
            _empireTree.AllNodes.Remove(empire);
            _empireTree.MotherNodes.Remove(empire);
            if (empire.SpawnedFrom != null)
            {
                empire.SpawnedFrom.SpawnedChildren.Remove(empire);
            }
            _empireTree.SpawnPaths.RemoveAll(p => p.FromNode == empire || p.ToNode == empire);
        }

        /// <summary>
        /// Recalculate centroids for affected empires after territory changes.
        /// Called after dissolution to ensure capitals are still well-positioned.
        /// </summary>
        private void RecalculateAffectedCentroids(HashSet<EmpireExpansionTree.Node> affectedEmpires)
        {
            if (affectedEmpires == null || affectedEmpires.Count == 0) return;

            var usedTiles = new HashSet<SmallHexTile>();

            // First, mark all non-affected empire positions as used
            foreach (var empire in _empireTree.AllNodes)
            {
                if (!affectedEmpires.Contains(empire))
                {
                    var tile = SmallHexTile.FromPosition(empire.WorldPosition, Dimensions.OVERWORLD);
                    usedTiles.Add(tile);
                }
            }

            // Recalculate positions for affected empires
            var movedCount = 0;
            foreach (var empire in affectedEmpires)
            {
                if (!_empireTree.AllNodes.Contains(empire)) continue; // Empire was dissolved

                var oldPosition = empire.WorldPosition;
                var oldChunk = empire.Chunk;
                var newPos = FindValidPositionNearCentroid(empire, usedTiles);
                if (newPos.HasValue)
                {
                    empire.WorldPosition = newPos.Value;
                    empire.Chunk = WorldToChunkCoord(newPos.Value);
                    usedTiles.Add(SmallHexTile.FromPosition(newPos.Value, Dimensions.OVERWORLD));

                    if (oldChunk != empire.Chunk)
                    {
                        movedCount++;
                        Debug.Log($"[EmpireGrowth] Recalculated centroid for empire {empire.Id}: {oldChunk} -> {empire.Chunk}");

                        // Record capital movement for animation
                        if (Vector3.Distance(oldPosition, newPos.Value) > 0.1f)
                        {
                            _expansionHistory.RecordCapitalMovement(empire.Id, oldPosition, newPos.Value);
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"[EmpireGrowth] Empire {empire.Id} has no valid position after territory change");
                }
            }

            if (movedCount > 0)
            {
                Debug.Log($"[EmpireGrowth] Cascade recalculation moved {movedCount} empire capitals");
            }
        }

        /// <summary>
        /// Assign colors to empires using graph coloring.
        /// Ensures adjacent empires have maximally different colors.
        /// </summary>
        private void AssignEmpireColors()
        {
            if (_empireTree == null || _empireTree.AllNodes.Count == 0) return;

            // Build adjacency graph using ChunkToEmpire (single source of truth)
            var adjacency = new Dictionary<int, HashSet<int>>();
            foreach (var empire in _empireTree.AllNodes)
            {
                adjacency[empire.Id] = new HashSet<int>();
            }

            // Iterate ChunkToEmpire directly instead of OwnedChunks
            foreach (var kvp in _empireTree.ChunkToEmpire)
            {
                var chunk = kvp.Key;
                var empire = kvp.Value;

                foreach (var neighbor in GetNeighborChunks(chunk))
                {
                    if (_empireTree.ChunkToEmpire.TryGetValue(neighbor, out var adjEmpire) &&
                        adjEmpire != empire)
                    {
                        adjacency[empire.Id].Add(adjEmpire.Id);
                        adjacency[adjEmpire.Id].Add(empire.Id);
                    }
                }
            }

            // Generate a palette of maximally distinct colors
            // Using 12 colors with maximally spaced hues
            var palette = new Color[12];
            for (var i = 0; i < palette.Length; i++)
            {
                // Space hues evenly and use high saturation/value for visibility
                var hue = i / (float)palette.Length;
                palette[i] = Color.HSVToRGB(hue, 0.75f, 0.9f);
            }

            // Greedy graph coloring
            var colorIndex = new Dictionary<int, int>();

            // Sort empires by number of neighbors (color highly-connected ones first)
            var sortedEmpires = _empireTree.AllNodes
                .OrderByDescending(e => adjacency[e.Id].Count)
                .ToList();

            foreach (var empire in sortedEmpires)
            {
                // Find colors used by adjacent empires
                var usedColors = new HashSet<int>();
                foreach (var adjId in adjacency[empire.Id])
                {
                    if (colorIndex.TryGetValue(adjId, out var c))
                        usedColors.Add(c);
                }

                // Find first available color index
                var idx = 0;
                while (usedColors.Contains(idx)) idx++;

                colorIndex[empire.Id] = idx;
                empire.ColorIndex = idx;
                empire.Color = palette[idx % palette.Length];
            }

            Debug.Log($"[EmpireGrowth] Assigned colors to {_empireTree.AllNodes.Count} empires using {colorIndex.Values.DefaultIfEmpty(0).Max() + 1} colors");
        }

        /// <summary>
        /// Get the centroid chunk of a landmass. Used by EmpireGrowth for mother placement.
        /// </summary>
        private Vector2Int GetLandmassCentroid(HashSet<Vector2Int> landmass)
        {
            if (landmass.Count == 0)
                return Vector2Int.zero;

            var sumX = 0;
            var sumZ = 0;
            foreach (var chunk in landmass)
            {
                sumX += chunk.x;
                sumZ += chunk.y;
            }

            var centroid = new Vector2Int(sumX / landmass.Count, sumZ / landmass.Count);

            // Find actual landmass chunk nearest to centroid
            var nearest = landmass.First();
            var nearestDist = Vector2Int.Distance(centroid, nearest);
            foreach (var chunk in landmass)
            {
                var dist = Vector2Int.Distance(centroid, chunk);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = chunk;
                }
            }

            return nearest;
        }

        // ============================================================
        // LANDMASS CONNECTIVITY
        // ============================================================

        private void IdentifyLandmasses()
        {
            _chunkToLandmassId.Clear();
            _landmasses.Clear();
            var landmassCount = 0;

            foreach (var chunk in _landChunks)
            {
                if (_chunkToLandmassId.ContainsKey(chunk)) continue;

                var landmassChunks = new HashSet<Vector2Int>();
                FloodFillLandmass(chunk, landmassCount, landmassChunks);
                _landmasses.Add(landmassChunks);
                landmassCount++;
            }

            Debug.Log($"[CoverageDistribution] Identified {landmassCount} distinct landmasses");
        }

        private void FloodFillLandmass(Vector2Int start, int landmassId, HashSet<Vector2Int> landmassChunks)
        {
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            _chunkToLandmassId[start] = landmassId;
            landmassChunks.Add(start);

            var hasGrid = _grid != null;

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                int cx = current.x, cy = current.y;

                for (int d = 0; d < 4; d++)
                {
                    var nx = cx + _dx4[d];
                    var ny = cy + _dy4[d];
                    var neighbor = new Vector2Int(nx, ny);
                    var neighborIsLand = hasGrid ? _grid.IsLandSafe(nx, ny) : _landChunks.Contains(neighbor);
                    if (neighborIsLand && !_chunkToLandmassId.ContainsKey(neighbor))
                    {
                        _chunkToLandmassId[neighbor] = landmassId;
                        landmassChunks.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }
        }

        // ============================================================
        // COORDINATE HELPERS
        // ============================================================

        private bool IsPositionInBounds(Vector3 worldPos) => _terrain.IsPositionInBounds(worldPos);

        private bool IsTooCloseToExistingBuilding(Vector3 position)
        {
            if (Settings.MinDistanceFromBuildings <= 0 || _existingBuildingPositions.Count == 0)
                return false;

            var minDistSq = GetMinBuildingDistanceSquared();

            foreach (var buildingPos in _existingBuildingPositions)
            {
                var dx = position.x - buildingPos.x;
                var dz = position.z - buildingPos.z;
                var distSq = dx * dx + dz * dz;
                if (distSq < minDistSq)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Get minimum building distance squared, based on hex tile setting.
        /// </summary>
        private float GetMinBuildingDistanceSquared()
        {
            // Convert large hex tile distance to world units
            // Distance between adjacent large hex centers is approximately 2 * TerrainInnerRadius
            var worldDistance = Settings.MinDistanceFromBuildings * 2f * HexMetrics.TerrainInnerRadius;
            return worldDistance * worldDistance;
        }

        private bool IsTooCloseToExistingClaim(Vector3 position)
        {
            if (Settings.MinDistanceFromClaims <= 0 || _existingClaimPositions.Count == 0)
                return false;

            var minDistSq = GetMinClaimDistanceSquared();

            foreach (var claimPos in _existingClaimPositions)
            {
                var dx = position.x - claimPos.x;
                var dz = position.z - claimPos.z;
                var distSq = dx * dx + dz * dz;
                if (distSq < minDistSq)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Get minimum claim distance squared, based on large hex tile setting.
        /// </summary>
        private float GetMinClaimDistanceSquared()
        {
            // Convert large hex tile distance to world units
            // Distance between adjacent large hex centers is approximately 2 * TerrainInnerRadius
            var worldDistance = Settings.MinDistanceFromClaims * 2f * HexMetrics.TerrainInnerRadius;
            return worldDistance * worldDistance;
        }

        private void LogMinDistanceInfo() => _terrain.LogMinDistanceInfo(_existingBuildingPositions.Count);

        private void LogLandCheckStats() => _terrain.LogLandCheckStats();

        private Vector2Int WorldToChunkCoord(Vector3 worldPos) => _terrain.WorldToChunkCoord(worldPos);

        private Vector3 ChunkToWorldPosition(Vector2Int chunkCoord) => _terrain.ChunkToWorldPosition(chunkCoord);

        private Vector3 ChunkToWorldPosition(Vector2Int chunkCoord, bool snapToCenter) => _terrain.ChunkToWorldPosition(chunkCoord, snapToCenter);

        private Vector3 ComputePlacementPosition(Vector2Int chunkCoord, out bool foundLand) => _terrain.ComputePlacementPosition(chunkCoord, out foundLand);

        /// <summary>
        /// Compute and cache the world-space size of one chunk from two cardinal-adjacent chunks.
        /// Falls back to default 100f if no adjacent pair is found.
        /// </summary>
        private void ComputeChunkWorldSize()
        {
            var chunks = _globalLandChunks.Count > 0 ? _globalLandChunks : _landChunks;
            bool foundX = false, foundZ = false;
            foreach (var chunk in chunks)
            {
                if (!foundX)
                {
                    var neighbor = new Vector2Int(chunk.x + 1, chunk.y);
                    if (chunks.Contains(neighbor))
                    {
                        var dist = Mathf.Abs(ChunkToWorldPosition(neighbor).x - ChunkToWorldPosition(chunk).x);
                        if (dist > 1f) { ChunkWorldSizeX = dist; foundX = true; }
                    }
                }
                if (!foundZ)
                {
                    var neighbor = new Vector2Int(chunk.x, chunk.y + 1);
                    if (chunks.Contains(neighbor))
                    {
                        var dist = Mathf.Abs(ChunkToWorldPosition(neighbor).z - ChunkToWorldPosition(chunk).z);
                        if (dist > 1f) { ChunkWorldSizeZ = dist; foundZ = true; }
                    }
                }
                if (foundX && foundZ) break;
            }
            // Keep ChunkWorldSize as the larger axis for backwards compat
            ChunkWorldSize = Mathf.Max(ChunkWorldSizeX, ChunkWorldSizeZ);
        }
    }
}