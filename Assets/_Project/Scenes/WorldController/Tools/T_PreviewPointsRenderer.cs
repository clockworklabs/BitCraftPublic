using System.Collections.Generic;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// General preview-point renderer. Draws points from T_SharedPreviewPoints
    /// with GPU instancing, optional status-based colors, basic frustum culling,
    /// and screen-space LOD. No dependency on any specific tool shape.
    /// </summary>
    public class T_PreviewPointsRenderer : MonoBehaviour
    {
        [Header("Camera & Material")] public Camera Cam;
        public Material PreviewMaterial; // unlit/transparent recommended

        [Header("Point Size (screen space)")] public float PreviewScreenRadiusPixels = 6f;
        public float PixelRadiusCompMultiplier = 1f;
        public bool PixelSpaceCompensation = true; // undo parent scaling, etc.
        public Transform ScaleCompensateRoot;

        [Header("Colors")] public bool UseStatusColors = true;
        public Color ColorNone = Color.yellow;
        public Color ColorAccepted = new(0.2f, 1f, 0.2f, 0.95f);
        public Color ColorRejected = new(1.0f, 0.25f, 0.25f, 0.95f);
        public Color ColorBuilding = new(1.0f, 0.5f, 0.0f, 1.0f); // Orange for existing buildings
        public Color ColorClaim = new(0f, 1f, 1f, 1.0f); // Cyan for existing claims

        [Header("Building/Claim Settings")]
        public float BuildingSizeMultiplier = 60.0f; // Buildings multiplier on PreviewScreenRadiusPixels
        public float ClaimSizeMultiplier = 70.0f; // Claims multiplier on PreviewScreenRadiusPixels

        [Header("Drawing")] public bool UseInstancedPreview = true;
        public bool CullOutsideCamera = true; // quick on-screen check
        public int PreviewMaxDrawCount = 8000; // absolute cap for safety

        [Header("LOD")] public bool UseScreenSpaceLOD = true;
        public float PixelsPerDot = 2000f; // lower = denser; based on viewport pixel area

        // --- internals
        static readonly int _ColorID = Shader.PropertyToID("_BaseColor");

        readonly List<Matrix4x4> _matNone = new(1023);
        readonly List<Matrix4x4> _matAccepted = new(1023);
        readonly List<Matrix4x4> _matRejected = new(1023);
        readonly List<Matrix4x4> _matBuilding = new(1023);
        readonly List<Matrix4x4> _matClaim = new(1023);

        MaterialPropertyBlock _mpbNone;
        MaterialPropertyBlock _mpbAccepted;
        MaterialPropertyBlock _mpbRejected;
        MaterialPropertyBlock _mpbBuilding;
        MaterialPropertyBlock _mpbClaim;

        // External building positions to render (set by tools)
        private List<Vector3> _buildingPositions = new();
        private bool _showBuildings = false;

        // External claim positions to render (set by tools)
        private List<Vector3> _claimPositions = new();
        private bool _showClaims = false;

        Mesh _quad; // camera-facing billboard quad
        Mesh _marker; // built-in cube for buildings/claims

        public T_SharedPreviewPoints Shared => T_SharedPreviewPoints.Instance;
        public static T_PreviewPointsRenderer Instance;

        void Awake()
        {
            Instance = this;

            EnsureQuad();
            EnsureMarker();
            _mpbNone = new MaterialPropertyBlock();
            _mpbAccepted = new MaterialPropertyBlock();
            _mpbRejected = new MaterialPropertyBlock();
            _mpbBuilding = new MaterialPropertyBlock();
            _mpbClaim = new MaterialPropertyBlock();
        }

        /// <summary>
        /// Set building positions to render (call from coverage tool).
        /// </summary>
        public void SetBuildingPositions(IReadOnlyList<Vector3> positions, bool show)
        {
            _buildingPositions.Clear();
            if (positions != null)
                _buildingPositions.AddRange(positions);
            _showBuildings = show;
        }

        /// <summary>
        /// Set claim positions to render (call from coverage tool).
        /// </summary>
        public void SetClaimPositions(IReadOnlyList<Vector3> positions, bool show)
        {
            _claimPositions.Clear();
            if (positions != null)
                _claimPositions.AddRange(positions);
            _showClaims = show;
        }

        void LateUpdate()
        {
            if (PreviewMaterial == null || Shared == null || Cam == null) return;
            EnsureQuad();

            // Update color MPBs (reuse each frame; just overwrite values)
            if (UseStatusColors)
            {
                _mpbNone.SetColor(_ColorID, ColorNone);
                _mpbAccepted.SetColor(_ColorID, ColorAccepted);
                _mpbRejected.SetColor(_ColorID, ColorRejected);
            }
            else
            {
                _mpbNone.SetColor(_ColorID, ColorNone);
                _mpbAccepted.SetColor(_ColorID, ColorNone);
                _mpbRejected.SetColor(_ColorID, ColorNone);
            }
            _mpbBuilding.SetColor(_ColorID, ColorBuilding);
            _mpbClaim.SetColor(_ColorID, ColorClaim);

            // LOD step based on viewport area or hard cap
            var total = Shared.Points.Count;
            var step = ComputeLODStep(total);

            // Precompute rotation so quads face the camera
            var rot = Quaternion.LookRotation(Cam.transform.forward, Vector3.up);

            // Clear batches
            _matNone.Clear();
            _matAccepted.Clear();
            _matRejected.Clear();

            // Iterate points (optionally cull + LOD)
            int i = 0, drawn = 0, maxDraw = Mathf.Max(1, PreviewMaxDrawCount);
            foreach (var p in Shared.Points)
            {
                if ((i++ % step) != 0) continue;

                if (CullOutsideCamera && !IsPointVisible(p)) continue;

                // screen-space radius → world diameter at p
                var k = T_ToolCommon.GetScaleCompensation(ScaleCompensateRoot);
                var px = PreviewScreenRadiusPixels;
                if (PixelSpaceCompensation && k > 0.0001f) px /= k;
                px *= Mathf.Max(0.0001f, PixelRadiusCompMultiplier);
                var s = GetWorldSizeFromPixelsAt(p, px) * 2f; // radius→diameter

                var m = Matrix4x4.TRS(p, rot, new Vector3(s, s, s));

                if (UseStatusColors)
                {
                    switch (Shared.GetStatus(p))
                    {
                        case T_SharedPreviewPoints.Status.Accepted: _matAccepted.Add(m); break;
                        case T_SharedPreviewPoints.Status.Rejected: _matRejected.Add(m); break;
                        default: _matNone.Add(m); break;
                    }
                }
                else
                {
                    _matNone.Add(m);
                }

                // flush per 1023

                FlushIfFull(_quad, _matNone, _mpbNone);
                FlushIfFull(_quad, _matAccepted, _mpbAccepted);
                FlushIfFull(_quad, _matRejected, _mpbRejected);

                if (++drawn >= maxDraw) break;
            }

            // final flush
            Flush(_quad, _matNone, _mpbNone);
            Flush(_quad, _matAccepted, _mpbAccepted);
            Flush(_quad, _matRejected, _mpbRejected);

            // Render buildings if enabled (diamond shape, larger, orange)
            if (_showBuildings && _buildingPositions.Count > 0)
            {
                EnsureMarker();
                _matBuilding.Clear();
                foreach (var p in _buildingPositions)
                {
                    if (CullOutsideCamera && !IsPointVisible(p)) continue;

                    var k = T_ToolCommon.GetScaleCompensation(ScaleCompensateRoot);
                    var px = PreviewScreenRadiusPixels * BuildingSizeMultiplier;
                    if (PixelSpaceCompensation && k > 0.0001f) px /= k;
                    px *= Mathf.Max(0.0001f, PixelRadiusCompMultiplier);
                    var s = GetWorldSizeFromPixelsAt(p, px) * 2f;

                    var m = Matrix4x4.TRS(p, rot, new Vector3(s, s, s));
                    _matBuilding.Add(m);
                    FlushIfFull(_marker, _matBuilding, _mpbBuilding);
                }
                Flush(_marker, _matBuilding, _mpbBuilding);
            }

            // Render claims if enabled (diamond shape, larger, cyan)
            if (_showClaims && _claimPositions.Count > 0)
            {
                EnsureMarker();
                _matClaim.Clear();
                foreach (var p in _claimPositions)
                {
                    if (CullOutsideCamera && !IsPointVisible(p)) continue;

                    var k = T_ToolCommon.GetScaleCompensation(ScaleCompensateRoot);
                    var px = PreviewScreenRadiusPixels * ClaimSizeMultiplier;
                    if (PixelSpaceCompensation && k > 0.0001f) px /= k;
                    px *= Mathf.Max(0.0001f, PixelRadiusCompMultiplier);
                    var s = GetWorldSizeFromPixelsAt(p, px) * 2f;

                    var m = Matrix4x4.TRS(p, rot, new Vector3(s, s, s));
                    _matClaim.Add(m);
                    FlushIfFull(_marker, _matClaim, _mpbClaim);
                }
                Flush(_marker, _matClaim, _mpbClaim);
            }
        }

        // ---- helpers ----

        int ComputeLODStep(int totalPoints)
        {
            if (totalPoints <= 0) return 1;

            // Hard cap fallback
            var capStep = Mathf.Max(1, Mathf.CeilToInt((float)totalPoints / Mathf.Max(1, PreviewMaxDrawCount)));
            if (!UseScreenSpaceLOD || !Cam) return capStep;

            // Viewport area heuristic
            var areaPx = (float)Cam.pixelWidth * (float)Cam.pixelHeight;
            if (areaPx <= 1f) return capStep;

            var target = Mathf.Clamp(Mathf.RoundToInt(areaPx / Mathf.Max(1f, PixelsPerDot)), 50, PreviewMaxDrawCount);
            return Mathf.Max(1, Mathf.CeilToInt((float)totalPoints / Mathf.Max(1, target)));
        }

        bool IsPointVisible(Vector3 world)
        {
            var sp = Cam.WorldToScreenPoint(world);
            if (sp.z < 0f) return false; // behind camera
            return sp.x >= 0 && sp.x <= Cam.pixelWidth && sp.y >= 0 && sp.y <= Cam.pixelHeight;
        }

        void FlushIfFull(Mesh mesh, List<Matrix4x4> mats, MaterialPropertyBlock mpb)
        {
            if (mats.Count == 1023)
            {
                Graphics.DrawMeshInstanced(mesh, 0, PreviewMaterial, mats, mpb);
                mats.Clear();
            }
        }

        void Flush(Mesh mesh, List<Matrix4x4> mats, MaterialPropertyBlock mpb)
        {
            if (mats.Count > 0)
            {
                Graphics.DrawMeshInstanced(mesh, 0, PreviewMaterial, mats, mpb);
                mats.Clear();
            }
        }

        void EnsureQuad()
        {
            if (_quad != null) return;
            _quad = new Mesh { name = "PreviewBillboardQuad" };
            var v = new Vector3[4]
            {
                new(-0.5f, -0.5f, 0), new(0.5f, -0.5f, 0), new(0.5f, 0.5f, 0), new(-0.5f, 0.5f, 0)
            };
            var uv = new Vector2[4] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };
            var t = new int[6] { 0, 2, 1, 0, 3, 2 };
            _quad.SetVertices(v);
            _quad.SetUVs(0, uv);
            _quad.SetTriangles(t, 0);
            _quad.RecalculateNormals();
            _quad.RecalculateBounds();
        }

        void EnsureMarker()
        {
            if (_marker != null) return;
            // Use Unity's built-in cube primitive, so no hand-rolled winding order issues
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _marker = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);
        }


        float GetWorldSizeFromPixelsAt(Vector3 worldPos, float pixels)
        {
            if (Cam == null) return pixels * 0.01f; // safe fallback
            var px = Mathf.Max(1f, pixels);
            if (Cam.orthographic)
            {
                var mpp = (Cam.orthographicSize * 2f) / Mathf.Max(1, Cam.pixelHeight);
                return px * mpp;
            }
            else
            {
                var depth = Mathf.Abs(Vector3.Dot(worldPos - Cam.transform.position, Cam.transform.forward));
                var mpp = 2f * depth * Mathf.Tan(Mathf.Deg2Rad * Cam.fieldOfView * 0.5f) /
                          Mathf.Max(1, Cam.pixelHeight);
                return px * mpp;
            }
        }

        public void ClearAll(bool clearShared = true)
        {
            // Clear our local draw batches
            _matNone.Clear();
            _matAccepted.Clear();
            _matRejected.Clear();
            _matBuilding.Clear();
            _matClaim.Clear();
            _buildingPositions.Clear();
            _claimPositions.Clear();
            _showBuildings = false;
            _showClaims = false;

            // Clear the global shared preview points if requested
            if (clearShared && Shared != null)
            {
                Shared.Clear();
            }
        }

        public void SetUseScreenspaceLOD(bool isOn)
        {
            UseScreenSpaceLOD = isOn;
        }

#if UNITY_EDITOR
        // Optional gizmo fallback
        void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            if (Shared == null) return;

            Gizmos.color = UseStatusColors ? ColorNone : ColorNone;

            foreach (var p in Shared.Points)
            {
                var px = PreviewScreenRadiusPixels * Mathf.Max(0.0001f, PixelRadiusCompMultiplier);
                var r = GetWorldSizeFromPixelsAt(p, px) * 0.5f;
                Gizmos.DrawSphere(p, r);
            }
        }
#endif

    }
}