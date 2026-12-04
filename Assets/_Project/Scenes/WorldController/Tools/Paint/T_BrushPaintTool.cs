using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BitCraft
{
    /// <summary>
    /// Freehand brush that directly edits SharedPreviewPoints.
    /// Shift+Scroll = radius, Ctrl/Alt = remove, LMB = paint.
    /// </summary>
    public class T_BrushPaintTool : T_PointTool
    {
        public Camera SceneCamera;
        public T_SharedPreviewPoints Shared => T_SharedPreviewPoints.Instance;

        [Header("Brush")] public float BrushRadius = 12f;
        public float BrushStep = 2f;
        public int SamplesPerStroke = 96;
        public KeyCode RemoveModifier1 = KeyCode.LeftControl;
        public KeyCode RemoveModifier2 = KeyCode.LeftAlt;

        [Header("Visuals")] public bool DrawRing = true;
        public Color RingColor = new(0.2f, 1f, 0.6f, 0.9f);
        public Color RemoveRingColor = new(1f, 0.3f, 0.3f, 0.9f);

        public Camera Cam;

        void Update()
        {
            if (!IsActive) return;
            if (EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return;

            // Shift + scroll to resize
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                var s = Input.mouseScrollDelta.y;
                if (Mathf.Abs(s) > 0.0001f)
                    SetBrushRadius(Mathf.Max(0.25f, BrushRadius + Mathf.Sign(s) * BrushStep));
            }

            if (Input.GetMouseButton(0) && RaycastPlane(out var hit))
            {
                if (!Shared) return;
                var remove = Input.GetKey(RemoveModifier1) || Input.GetKey(RemoveModifier2);

                if (remove)
                {
                    Shared.RemoveInRadius(hit, BrushRadius);
                }
                else
                {
                    var seed = Mathf.FloorToInt(Time.realtimeSinceStartup * 1000f) ^ SamplesPerStroke;
                    AddRandomInRadius(hit, BrushRadius, SamplesPerStroke, seed);
                }
            }
        }

        void OnDrawGizmos()
        {
            if (!Application.isPlaying || !DrawRing) return;
            if (!IsActive) return;
            if (!Cam) return;
            if (!RaycastPlane(out var hit)) return;

            // Use negative color if removing
            var remove = Input.GetKey(RemoveModifier1) || Input.GetKey(RemoveModifier2);
            Gizmos.color = remove ? RemoveRingColor : RingColor;

            const int steps = 64;
            var c = new Vector3(hit.x, 0, hit.z);
            var prev = c + new Vector3(BrushRadius, 0, 0);
            for (var i = 1; i <= steps; i++)
            {
                var t = (i / (float)steps) * Mathf.PI * 2f;
                var p = c + new Vector3(Mathf.Cos(t) * BrushRadius, 0, Mathf.Sin(t) * BrushRadius);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }

        bool RaycastPlane(out Vector3 hit, float planeY = 0f)
        {
            hit = default;
            var cam = Cam;
            if (!cam) return false;

            var ray = cam.ScreenPointToRay(Input.mousePosition);
            var plane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
            if (plane.Raycast(ray, out var d))
            {
                hit = ray.GetPoint(d);
                hit.y = 0f;
                return true;
            }

            return false;
        }

        void AddRandomInRadius(Vector3 center, float radius, int samples, int seed)
        {
            var rng = new System.Random(seed);
            for (var i = 0; i < samples; i++)
            {
                var u = (float)rng.NextDouble();
                var v = (float)rng.NextDouble();
                var r = radius * Mathf.Sqrt(u);
                var t = 2f * Mathf.PI * v;
                var x = center.x + r * Mathf.Cos(t);
                var z = center.z + r * Mathf.Sin(t);
                Shared.TryAdd(new Vector3(x, 0f, z));
            }
        }

        public static event Action<float, float> OnBrushRadiusUpdated;

        public void SetBrushRadius(float value)
        {
            var prevVal = BrushRadius;
            BrushRadius = value;
            OnBrushRadiusUpdated?.Invoke(prevVal, BrushRadius);
        }
    }
}