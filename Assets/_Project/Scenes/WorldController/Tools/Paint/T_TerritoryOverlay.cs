using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Standalone territory visualization that reads empire data from the global DB
    /// and draws chunk fills, border walls, and watchtower markers as gizmos.
    /// Active when the ChunkEditor tool is selected.
    /// </summary>
    public class T_TerritoryOverlay : MonoBehaviour
    {
        public static T_TerritoryOverlay Instance;

        [Header("Chunk Fills")]
        [Tooltip("Draw filled quads for owned chunks")]
        public bool ShowOwnedChunks = true;
        [Range(0.05f, 0.8f)]
        public float ChunkFillAlpha = 0.25f;

        [Header("Territory Borders")]
        [Tooltip("Draw border walls on exposed territory edges")]
        public bool ShowTerritoryBorders = true;
        public float BorderWallHeight = 40f;
        public float BorderWallThickness = 2f;

        [Header("Watchtower Markers")]
        [Tooltip("Draw wire spheres at watchtower positions")]
        public bool ShowWatchtowerMarkers = true;

        [Header("Selection")]
        [Tooltip("Highlight color for the currently selected watchtower")]
        public Color SelectedTowerHighlight = new(1f, 1f, 0f, 0.8f);

        /// <summary>Set by the panel to highlight a specific watchtower's territory.</summary>
        [NonSerialized] public ulong SelectedWatchtowerEntityId;

        // === Cache ===

        private struct TowerCache
        {
            public ulong EntityId;
            public Vector3 WorldPosition;
            public Color Color;
            public HashSet<Vector2Int> OwnedChunks;
        }

        private readonly List<TowerCache> _towerCaches = new();
        private bool _cacheValid;
        private float _chunkSizeX = 100f;
        private float _chunkSizeZ = 100f;

        /// <summary>Computed chunk world size on the X axis. Used by T_ChunkPaintTool for brush gizmos.</summary>
        public float CachedChunkSizeX => _chunkSizeX;
        /// <summary>Computed chunk world size on the Z axis. Used by T_ChunkPaintTool for brush gizmos.</summary>
        public float CachedChunkSizeZ => _chunkSizeZ;

        void Awake()
        {
            Instance = this;
        }

        void OnEnable()
        {
            T_WorldController.OnInitialized += OnWorldInitialized;
            SubscribeToChunkEvents();
        }

        void OnDisable()
        {
            T_WorldController.OnInitialized -= OnWorldInitialized;
            UnsubscribeFromChunkEvents();
        }

        private void OnWorldInitialized()
        {
            SubscribeToChunkEvents();
            _cacheValid = false;
        }

        private bool _subscribed;

        private void SubscribeToChunkEvents()
        {
            if (_subscribed) return;
            var conn = T_WorldControllerConnection.GlobalConnection;
            if (conn == null) return;
            conn.Db.EmpireChunkState.OnInsert += OnChunkChanged;
            conn.Db.EmpireChunkState.OnUpdate += OnChunkUpdated;
            conn.Db.EmpireChunkState.OnDelete += OnChunkChanged;
            _subscribed = true;
        }

        private void UnsubscribeFromChunkEvents()
        {
            if (!_subscribed) return;
            var conn = T_WorldControllerConnection.GlobalConnection;
            if (conn == null) return;
            conn.Db.EmpireChunkState.OnInsert -= OnChunkChanged;
            conn.Db.EmpireChunkState.OnUpdate -= OnChunkUpdated;
            conn.Db.EmpireChunkState.OnDelete -= OnChunkChanged;
            _subscribed = false;
        }

        private void OnChunkChanged(Global.EventContext ctx, Global.EmpireChunkState row)
        {
            _cacheValid = false;
        }

        private void OnChunkUpdated(Global.EventContext ctx, Global.EmpireChunkState oldRow, Global.EmpireChunkState newRow)
        {
            _cacheValid = false;
        }

        /// <summary>
        /// Rebuild the territory visualization cache from the global DB.
        /// </summary>
        public void RefreshView()
        {
            RebuildCache();
        }

        private void RebuildCache()
        {
            _towerCaches.Clear();
            _cacheValid = false;

            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null) return;

            var nodes = globalConn.Db.EmpireNodeState.Iter().ToList();
            if (nodes.Count == 0) return;

            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                SmallHexTile tile = node.Location;

                var hue = (i * 0.618034f) % 1f;
                var color = Color.HSVToRGB(hue, 0.8f, 0.9f);

                var cache = new TowerCache
                {
                    EntityId = node.EntityId,
                    WorldPosition = tile.ToCenterPosition(),
                    Color = color,
                    OwnedChunks = new HashSet<Vector2Int>()
                };

                foreach (var ecs in globalConn.Db.EmpireChunkState.WatchtowerEntityId.Filter(node.EntityId))
                {
                    var coord = TerrainChunkState.ChunkCoordinatesFromChunkIndex(ecs.ChunkIndex);
                    cache.OwnedChunks.Add(new Vector2Int(coord.X, coord.Z));
                }

                _towerCaches.Add(cache);
            }

            // Compute chunk world size from two adjacent owned chunks
            ComputeChunkWorldSize();

            _cacheValid = true;
        }

        /// <summary>
        /// Compute chunk world sizes from two adjacent owned chunks (hex chunks are not square).
        /// Same approach as CoverageDistribution.ComputeChunkWorldSize().
        /// </summary>
        private void ComputeChunkWorldSize()
        {
            // Gather all owned chunks across all towers
            var allChunks = new HashSet<Vector2Int>();
            foreach (var tower in _towerCaches)
                foreach (var c in tower.OwnedChunks)
                    allChunks.Add(c);

            bool foundX = false, foundZ = false;
            foreach (var chunk in allChunks)
            {
                if (!foundX)
                {
                    var neighbor = new Vector2Int(chunk.x + 1, chunk.y);
                    if (allChunks.Contains(neighbor))
                    {
                        var dist = Mathf.Abs(ChunkCenter(neighbor).x - ChunkCenter(chunk).x);
                        if (dist > 1f) { _chunkSizeX = dist; foundX = true; }
                    }
                }
                if (!foundZ)
                {
                    var neighbor = new Vector2Int(chunk.x, chunk.y + 1);
                    if (allChunks.Contains(neighbor))
                    {
                        var dist = Mathf.Abs(ChunkCenter(neighbor).z - ChunkCenter(chunk).z);
                        if (dist > 1f) { _chunkSizeZ = dist; foundZ = true; }
                    }
                }
                if (foundX && foundZ) break;
            }
        }

        // === Gizmo Rendering ===

        void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;
            if (T_ToolManager.Instance == null || !T_ToolManager.Instance.ToolIsSelected(T_ToolTypeCode.ChunkEditor)) return;

            if (!_cacheValid)
                RebuildCache();

            if (_towerCaches.Count == 0) return;

            // Use 90% of actual chunk size so there's a small visual gap between chunks
            var fillX = _chunkSizeX * 0.9f;
            var fillZ = _chunkSizeZ * 0.9f;

            foreach (var tower in _towerCaches)
            {
                var isSelected = tower.EntityId == SelectedWatchtowerEntityId;
                var baseColor = isSelected ? SelectedTowerHighlight : tower.Color;

                // Chunk fills
                if (ShowOwnedChunks)
                {
                    var fillColor = baseColor;
                    fillColor.a = isSelected ? ChunkFillAlpha * 1.5f : ChunkFillAlpha;
                    Gizmos.color = fillColor;

                    foreach (var chunk in tower.OwnedChunks)
                    {
                        var center = ChunkCenter(chunk);
                        Gizmos.DrawCube(new Vector3(center.x, 0.2f, center.z), new Vector3(fillX, 0.1f, fillZ));
                    }
                }

                // Border walls on exposed edges
                if (ShowTerritoryBorders)
                {
                    var borderColor = baseColor;
                    borderColor.a = 0.7f;
                    Gizmos.color = borderColor;

                    var halfX = _chunkSizeX * 0.5f;
                    var halfZ = _chunkSizeZ * 0.5f;
                    var wh = BorderWallHeight;
                    var wt = BorderWallThickness;
                    var y = wh * 0.5f;

                    foreach (var chunk in tower.OwnedChunks)
                    {
                        var center = ChunkCenter(chunk);

                        if (!tower.OwnedChunks.Contains(new Vector2Int(chunk.x + 1, chunk.y)))
                            Gizmos.DrawCube(new Vector3(center.x + halfX, y, center.z),
                                            new Vector3(wt, wh, halfZ * 2f + wt));

                        if (!tower.OwnedChunks.Contains(new Vector2Int(chunk.x - 1, chunk.y)))
                            Gizmos.DrawCube(new Vector3(center.x - halfX, y, center.z),
                                            new Vector3(wt, wh, halfZ * 2f + wt));

                        if (!tower.OwnedChunks.Contains(new Vector2Int(chunk.x, chunk.y + 1)))
                            Gizmos.DrawCube(new Vector3(center.x, y, center.z + halfZ),
                                            new Vector3(halfX * 2f + wt, wh, wt));

                        if (!tower.OwnedChunks.Contains(new Vector2Int(chunk.x, chunk.y - 1)))
                            Gizmos.DrawCube(new Vector3(center.x, y, center.z - halfZ),
                                            new Vector3(halfX * 2f + wt, wh, wt));
                    }
                }

                // Watchtower marker
                if (ShowWatchtowerMarkers)
                {
                    Gizmos.color = baseColor;
                    var sphereSize = isSelected ? 80f : 50f;
                    Gizmos.DrawWireSphere(tower.WorldPosition + Vector3.up * 10f, sphereSize);

                    var coreColor = baseColor;
                    coreColor.a = 0.3f;
                    Gizmos.color = coreColor;
                    Gizmos.DrawSphere(tower.WorldPosition + Vector3.up * 10f, sphereSize * 0.4f);
                }
            }
        }

        private static Vector3 ChunkCenter(Vector2Int chunkCoord)
        {
            var coords = new ChunkCoordinates((short)chunkCoord.x, (short)chunkCoord.y, Dimensions.OVERWORLD);
            return coords.CenterLargeTile().ToCenterPosition(addFloatingOriginOffset: false);
        }
    }
}
