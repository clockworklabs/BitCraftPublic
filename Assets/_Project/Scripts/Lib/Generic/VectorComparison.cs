using UnityEngine;

namespace BitCraft
{
    public static class VectorComparison
    {
        public static bool Approximately(this Vector2 a, Vector2 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y);
        public static bool Approximately(this Vector2 a, Vector3 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) && Mathf.Approximately(b.z, 0);
        public static bool Approximately(this Vector2 a, Vector4 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) && Mathf.Approximately(b.z, 0) &&
            Mathf.Approximately(b.w, 0);

        public static bool Approximately(this Vector3 a, Vector2 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) && Mathf.Approximately(a.z, 0);
        public static bool Approximately(this Vector3 a, Vector3 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) && Mathf.Approximately(a.z, b.z);
        public static bool Approximately(this Vector3 a, Vector4 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) && Mathf.Approximately(a.z, b.z) &&
            Mathf.Approximately(b.w, 0);

        public static bool Approximately(this Vector4 a, Vector2 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) && Mathf.Approximately(a.z, 0) &&
            Mathf.Approximately(a.w, 0);
        public static bool Approximately(this Vector4 a, Vector3 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) && Mathf.Approximately(a.z, b.z) &&
            Mathf.Approximately(a.w, 0);
        public static bool Approximately(this Vector4 a, Vector4 b) =>
            Mathf.Approximately(a.x, b.x) && Mathf.Approximately(a.y, b.y) && Mathf.Approximately(a.z, b.z) &&
            Mathf.Approximately(a.w, b.w);
    }
}