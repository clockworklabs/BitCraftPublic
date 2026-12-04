using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BitCraft
{
    /// <summary>
    /// Map-based chunk paint/erase tool for assigning or unassigning empire chunks.
    /// LMB = paint (assign), Ctrl + LMB = erase (unassign), Alt + LMB = eyedropper (select owning watchtower).
    /// Shift+Scroll = brush size. Commits batch reducer call on mouse-up.
    /// Territory visualization is handled by T_TerritoryOverlay.
    /// </summary>
    public class T_ChunkPaintTool : T_PointTool
    {
        public static T_ChunkPaintTool Instance;

        [Header("Scene")]
        public Camera Cam;

        [Header("Brush")]
        public int BrushSize = 1;

        [Header("Constraints")]
        [Tooltip("When enabled, only chunks already owned by an empire (in the DB) can be painted.")]
        public bool OnlyOwnedChunks = false;

        [Header("Brush Visuals")]
        public Color PaintColor = new(0.2f, 0.8f, 1f, 0.6f);
        public Color EraseColor = new(1f, 0.3f, 0.3f, 0.6f);
        public Color HoverColor = new(1f, 1f, 0.4f, 0.5f);
        public Color EyedropperColor = new(1f, 0.5f, 1f, 0.6f);

        private ulong SelectedWatchtowerEntityId =>
            T_TerritoryOverlay.Instance != null ? T_TerritoryOverlay.Instance.SelectedWatchtowerEntityId : 0;

        private readonly HashSet<ulong> _pendingChunkIndexes = new();
        private readonly HashSet<Vector2Int> _pendingChunkCoords = new();
        private Vector2Int _hoverChunk;
        private bool _hoverValid;
        private bool _painting;
        private bool _erasing;
        private bool _landChunksChecked;

        public static event Action<int> OnChunksCommitted;

        public bool IsErasing => Input.GetKey(KeyCode.LeftControl);
        public bool IsEyedropping => Input.GetKey(KeyCode.LeftAlt);

        void Awake()
        {
            Instance = this;
            ToolType = T_ToolTypeCode.ChunkEditor;
        }

        void OnDisable()
        {
            _landChunksChecked = false;
        }

        void Update()
        {
            if (!IsActive) return;

            // Ensure land chunks are loaded for filtering
            if (!_landChunksChecked)
            {
                _landChunksChecked = true;
                var coverage = CoverageDistribution.Instance;
                if (coverage != null && coverage.LandChunksSet.Count == 0)
                {
                    coverage.DetectLandChunks();
                }
            }

            if (EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return;

            _hoverValid = RaycastPlane(out var hit);
            if (_hoverValid)
                _hoverChunk = WorldToChunkCoord(hit);

            // Shift + scroll = brush size
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                var scroll = Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll) > 0.01f)
                    BrushSize = Mathf.Clamp(BrushSize + (scroll > 0 ? 1 : -1), 1, 10);
            }

            if (Input.GetMouseButtonDown(0) && _hoverValid)
            {
                // Eyedropper: Alt+click picks the watchtower that owns the hovered chunk
                if (IsEyedropping)
                {
                    PerformEyedrop(_hoverChunk);
                    return;
                }

                _painting = true;
                _erasing = IsErasing;
            }

            if (Input.GetMouseButton(0) && _painting && _hoverValid)
                AddChunksAtBrush(_hoverChunk);

            if (Input.GetMouseButtonUp(0) && _painting)
            {
                _painting = false;
                CommitPendingChunks();
            }
        }

        private void PerformEyedrop(Vector2Int chunkCoord)
        {
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null || T_NpcEmpireEditorPanel.Instance == null) return;

            var chunkCoords = new ChunkCoordinates((short)chunkCoord.x, (short)chunkCoord.y, Dimensions.OVERWORLD);
            var chunkState = globalConn.Db.EmpireChunkState.ChunkIndex.Find(chunkCoords.ChunkIndex);
            if (chunkState != null)
            {
                T_NpcEmpireEditorPanel.Instance.SelectWatchtower(chunkState.WatchtowerEntityId);
                return;
            }

            var npcEmpire = globalConn.Db.EmpireState.Iter().FirstOrDefault(e => e.OwnerType == Global.EmpireOwnerType.Npc);
            var tower = npcEmpire == null ? null : globalConn.Db.EmpireNodeState.EmpireEntityId
                .Filter(npcEmpire.EntityId)
                .Where(n => ((SmallHexTile)n.Location).ChunkCoordinates.ChunkIndex == chunkCoords.ChunkIndex)
                .OrderBy(n => n.EntityId)
                .FirstOrDefault();

            if (tower != null)
            {
                T_NpcEmpireEditorPanel.Instance.SelectWatchtower(tower.EntityId);
            }
        }

        private void AddChunksAtBrush(Vector2Int center)
        {
            var landChunks = CoverageDistribution.Instance?.LandChunksSet;
            var globalConn = OnlyOwnedChunks ? T_WorldControllerConnection.GlobalConnection : null;
            var half = BrushSize / 2;

            for (var dx = -half; dx <= half; dx++)
                for (var dz = -half; dz <= half; dz++)
                {
                    var coord = new Vector2Int(center.x + dx, center.y + dz);

                    if (!_erasing && landChunks != null && landChunks.Count > 0 && !landChunks.Contains(coord))
                        continue;

                    var chunkCoords = new ChunkCoordinates((short)coord.x, (short)coord.y, Dimensions.OVERWORLD);

                    // Skip chunks not already owned by an empire in the DB
                    if (globalConn != null)
                    {
                        var chunkState = globalConn.Db.EmpireChunkState.ChunkIndex.Find(chunkCoords.ChunkIndex);
                        if (chunkState == null)
                            continue;
                    }

                    if (_pendingChunkIndexes.Add(chunkCoords.ChunkIndex))
                        _pendingChunkCoords.Add(coord);
                }
        }

        private void CommitPendingChunks()
        {
            if (_pendingChunkIndexes.Count == 0) return;

            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null)
            {
                Debug.LogError("[ChunkPaint] No global connection");
                ClearPending();
                return;
            }

            var chunkList = new List<ulong>(_pendingChunkIndexes);

            if (_erasing)
            {
                globalConn.Reducers.AdminUnassignEmpireChunks(chunkList);
            }
            else
            {
                if (SelectedWatchtowerEntityId == 0)
                {
                    Debug.LogError("[ChunkPaint] No watchtower selected for painting");
                    ClearPending();
                    return;
                }

                globalConn.Reducers.AdminAssignEmpireChunks(chunkList, SelectedWatchtowerEntityId);
            }

            var committed = _pendingChunkIndexes.Count;
            ClearPending();
            OnChunksCommitted?.Invoke(committed);
        }

        public void ClearPending()
        {
            _pendingChunkIndexes.Clear();
            _pendingChunkCoords.Clear();
        }

        private Vector2Int WorldToChunkCoord(Vector3 worldPos)
        {
            var smallHex = SmallHexTile.FromPosition(worldPos, Dimensions.OVERWORLD);
            var c = smallHex.ChunkCoordinates;
            return new Vector2Int(c.X, c.Z);
        }

        private bool RaycastPlane(out Vector3 hit, float planeY = 0f)
        {
            hit = default;
            if (!Cam) return false;

            var ray = Cam.ScreenPointToRay(Input.mousePosition);
            var plane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
            if (!plane.Raycast(ray, out var d)) return false;

            hit = ray.GetPoint(d);
            hit.y = 0f;
            return true;
        }

        // === Gizmos (pending stroke + hover only) ===

        void OnDrawGizmos()
        {
            if (!Application.isPlaying || !IsActive) return;

            // Pending chunks from current stroke
            Gizmos.color = _erasing ? EraseColor : PaintColor;
            foreach (var coord in _pendingChunkCoords)
                DrawChunkFill(coord);

            // Hover cursor
            if (_hoverValid)
            {
                Gizmos.color = IsEyedropping ? EyedropperColor : IsErasing ? EraseColor : HoverColor;
                var half = BrushSize / 2;
                for (var dx = -half; dx <= half; dx++)
                    for (var dz = -half; dz <= half; dz++)
                        DrawChunkFill(new Vector2Int(_hoverChunk.x + dx, _hoverChunk.y + dz));
            }
        }

        private static void DrawChunkFill(Vector2Int chunkCoord)
        {
            var coords = new ChunkCoordinates((short)chunkCoord.x, (short)chunkCoord.y, Dimensions.OVERWORLD);
            var center = coords.CenterLargeTile().ToCenterPosition(addFloatingOriginOffset: false);
            var sizeX = T_TerritoryOverlay.Instance != null ? T_TerritoryOverlay.Instance.CachedChunkSizeX : 100f;
            var sizeZ = T_TerritoryOverlay.Instance != null ? T_TerritoryOverlay.Instance.CachedChunkSizeZ : 100f;
            Gizmos.DrawCube(new Vector3(center.x, 0.5f, center.z), new Vector3(sizeX * 0.9f, 0.1f, sizeZ * 0.9f));
        }
    }
}