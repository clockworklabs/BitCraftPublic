using lisandroct.Core.Utils;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public static class ExtraDebug
    {
        private static readonly Color DefaultColor = Color.white;
        private const float DefaultDuration = 0.0f;
        private const bool DefaultDepthTest = true;

        public static void DrawPointOnXZ(Vector2 point) =>
            DrawPointOnXZ(point, 1, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawPointOnXZ(Vector2 point, Color color) =>
            DrawPointOnXZ(point, 1, color, DefaultDuration, DefaultDepthTest);
        public static void DrawPointOnXZ(Vector2 point, Color color, float duration) =>
            DrawPointOnXZ(point, 1, color, duration, DefaultDepthTest);
        public static void DrawPointOnXZ(Vector2 point, Color color, float duration, bool depthTest) =>
            DrawPointOnXZ(point, 1, color, duration, depthTest);
        public static void DrawPointOnXZ(Vector2 point, float size) =>
            DrawPointOnXZ(point, size, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawPointOnXZ(Vector2 point, float size, Color color) =>
            DrawPointOnXZ(point, size, color, DefaultDuration, DefaultDepthTest);
        public static void DrawPointOnXZ(Vector2 point, float size, Color color, float duration) =>
            DrawPointOnXZ(point, size, color, duration, DefaultDepthTest);
        public static void DrawPointOnXZ(Vector2 point, float size, Color color, float duration, bool depthTest) =>
            DrawPoint(point.sX0Y(), size, color, duration, depthTest);

        public static void DrawPoint(Vector3 point) =>
            DrawPoint(point, 1, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawPoint(Vector3 point, Color color) =>
            DrawPoint(point, 1, color, DefaultDuration, DefaultDepthTest);
        public static void DrawPoint(Vector3 point, Color color, float duration) =>
            DrawPoint(point, 1, color, duration, DefaultDepthTest);
        public static void DrawPoint(Vector3 point, Color color, float duration, bool depthTest) =>
            DrawPoint(point, 1, color, duration, depthTest);
        public static void DrawPoint(Vector3 point, float size) =>
            DrawPoint(point, size, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawPoint(Vector3 point, float size, Color color) =>
            DrawPoint(point, size, color, DefaultDuration, DefaultDepthTest);
        public static void DrawPoint(Vector3 point, float size, Color color, float duration) =>
            DrawPoint(point, size, color, duration, DefaultDepthTest);
        public static void DrawPoint(Vector3 point, float size, Color color, float duration, bool depthTest)
        {
            var hSize = size * 0.5f;

            var a = new Vector3(point.x - hSize, point.y, point.z);
            var b = new Vector3(point.x + hSize, point.y, point.z);
            var c = new Vector3(point.x, point.y - hSize, point.z);
            var d = new Vector3(point.x, point.y + hSize, point.z);
            var e = new Vector3(point.x, point.y, point.z - hSize);
            var f = new Vector3(point.x, point.y, point.z + hSize);

            Debug.DrawLine(a, b, color, duration, depthTest);
            Debug.DrawLine(c, d, color, duration, depthTest);
            Debug.DrawLine(e, f, color, duration, depthTest);
        }

        public static void DrawTriangle(Vector3 a, Vector3 b, Vector3 c) =>
            DrawTriangle(a, b, c, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawTriangle(Vector3 a, Vector3 b, Vector3 c, Color color) =>
            DrawTriangle(a, b, c, color, DefaultDuration, DefaultDepthTest);
        public static void DrawTriangle(Vector3 a, Vector3 b, Vector3 c, Color color, float duration) =>
            DrawTriangle(a, b, c, color, duration, DefaultDepthTest);
        public static void DrawTriangle(Vector3 a, Vector3 b, Vector3 c, Color color, float duration, bool depthTest) =>
            DrawPolygon(ToPolygon(a, b, c), color, duration, depthTest);

        public static void DrawQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) =>
            DrawQuad(a, b, c, d, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) =>
            DrawQuad(a, b, c, d, color, DefaultDuration, DefaultDepthTest);
        public static void DrawQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float duration) =>
            DrawQuad(a, b, c, d, color, duration, DefaultDepthTest);
        public static void DrawQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float duration, bool depthTest) =>
            DrawPolygon(ToPolygon(a, b, c, d), color, duration, depthTest);

        public static void DrawPen(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e) =>
            DrawPen(a, b, c, d, e, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawPen(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Color color) =>
            DrawPen(a, b, c, d, e, color, DefaultDuration, DefaultDepthTest);
        public static void DrawPen(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Color color, float duration) =>
            DrawPen(a, b, c, d, e, color, duration, DefaultDepthTest);
        public static void DrawPen(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Color color, float duration, bool depthTest) =>
            DrawPolygon(ToPolygon(a, b, c, d, e), color, duration, depthTest);

        public static void DrawHex(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Vector3 f) =>
            DrawHex(a, b, c, d, e, f, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawHex(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Vector3 f, Color color) =>
            DrawHex(a, b, c, d, e, f, color, DefaultDuration, DefaultDepthTest);
        public static void DrawHex(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Vector3 f, Color color, float duration) =>
            DrawHex(a, b, c, d, e, f, color, duration, DefaultDepthTest);
        public static void DrawHex(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Vector3 f, Color color, float duration, bool depthTest) =>
            DrawPolygon(ToPolygon(a, b, c, d, e, f), color, duration, depthTest);

        public static void DrawTrapezoidOnXZ(Trapezoid trapezoid) =>
            DrawTrapezoidOnXZ(trapezoid, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawTrapezoidOnXZ(Trapezoid trapezoid, Color color) =>
            DrawTrapezoidOnXZ(trapezoid, color, DefaultDuration, DefaultDepthTest);
        public static void DrawTrapezoidOnXZ(Trapezoid trapezoid, Color color, float duration) =>
            DrawTrapezoidOnXZ(trapezoid, color, duration, DefaultDepthTest);
        public static void DrawTrapezoidOnXZ(Trapezoid trapezoid, Color color, float duration, bool depthTest) =>
            DrawTrapezoid(trapezoid, true, color, duration, depthTest);

        public static void DrawTrapezoid(Trapezoid trapezoid) =>
            DrawTrapezoid(trapezoid, false, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawTrapezoid(Trapezoid trapezoid, Color color) =>
            DrawTrapezoid(trapezoid, false, color, DefaultDuration, DefaultDepthTest);
        public static void DrawTrapezoid(Trapezoid trapezoid, Color color, float duration) =>
            DrawTrapezoid(trapezoid, false, color, duration, DefaultDepthTest);
        public static void DrawTrapezoid(Trapezoid trapezoid, Color color, float duration, bool depthTest) =>
            DrawTrapezoid(trapezoid, false, color, duration, depthTest);
        public static void DrawTrapezoid(Trapezoid trapezoid, bool xzPlane) =>
            DrawTrapezoid(trapezoid, xzPlane, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawTrapezoid(Trapezoid trapezoid, bool xzPlane, Color color) =>
            DrawTrapezoid(trapezoid, xzPlane, color, DefaultDuration, DefaultDepthTest);
        public static void DrawTrapezoid(Trapezoid trapezoid, bool xzPlane, Color color, float duration) =>
            DrawTrapezoid(trapezoid, xzPlane, color, duration, DefaultDepthTest);
        public static void DrawTrapezoid(Trapezoid trapezoid, bool xzPlane, Color color, float duration, bool depthTest)
        {
            Vector3 a, b, c, d;
            if (xzPlane)
            {
                a = trapezoid.topLeft.sX0Y();
                b = trapezoid.topRight.sX0Y();
                c = trapezoid.bottomRight.sX0Y();
                d = trapezoid.bottomLeft.sX0Y();
            }
            else
            {
                a = trapezoid.topLeft;
                b = trapezoid.topRight;
                c = trapezoid.bottomRight;
                d = trapezoid.bottomLeft;
            }

            DrawQuad(a, b, c, d, color, duration, depthTest);
        }

        public static void DrawPolygon(params Vector3[] vertices) =>
            DrawPolygon(vertices, DefaultColor, DefaultDuration, DefaultDepthTest);
        public static void DrawPolygon(Vector3[] vertices, Color color) =>
            DrawPolygon(vertices, color, DefaultDuration, DefaultDepthTest);
        public static void DrawPolygon(Vector3[] vertices, Color color, float duration) =>
            DrawPolygon(vertices, color, duration, DefaultDepthTest);
        public static void DrawPolygon(Vector3[] vertices, Color color, float duration, bool depthTest)
        {
            if (vertices.Length < 3) return;

            for (int i = 0, n = vertices.Length; i < n; i++)
            {
                var a = vertices[i];
                var b = vertices[(i + 1) % n];
                Debug.DrawLine(a, b, color, duration, depthTest);
            }
        }

        private static Vector3[] ToPolygon(params Vector3[] vertices) => vertices;
    }
}