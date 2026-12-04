using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft
{
    public static class EmpireLabelUtilities
    {
        /// <summary>
        /// Returns one EmpireWorldLabelPathPoint per glyph, laid out on the curved path
        /// with spacing=baseSpacing*zoom and correct per‐glyph rotation.
        /// </summary>
        public static List<EmpireWorldLabelPathPoint> GenerateCurvedLabelPoints(
            List<GWM_Vector2> rawPoints,
            string text,
            float baseSpacing,
            float scale, int smoothingIterations)
        {
            var spacing = baseSpacing * scale;
            var layout = CreateSmoothedTextOnPath(rawPoints, text, spacing, smoothingIterations);
            if (layout.First().X > layout.Last().X)
            {
                rawPoints.Reverse();
                layout = CreateSmoothedTextOnPath(rawPoints, text, spacing, smoothingIterations);
            }

            return layout;
        }

        /// <summary>
        /// Applies Chaikin’s corner-cutting algorithm to produce a smoother curve.
        /// Each iteration replaces every segment [P0→P1] with two points:
        ///   Q = 0.75*P0 + 0.25*P1
        ///   R = 0.25*P0 + 0.75*P1
        /// Leaving the first and last point unchanged preserves endpoints.
        /// </summary>
        private static List<GWM_Vector2> ChaikinSmooth(List<GWM_Vector2> raw, int iterations)
        {
            if (iterations <= 1) return raw;

            var pts = raw.ToList();
            for (var iter = 0; iter < iterations; iter++)
            {
                if (pts.Count < 2) break;
                var next = new List<GWM_Vector2>(capacity: pts.Count * 2)
                {
                    // Always keep first point
                    pts[0]
                };

                // For each adjacent pair, insert Q and R
                for (var i = 0; i < pts.Count - 1; i++)
                {
                    var p0 = pts[i];
                    var p1 = pts[i + 1];
                    var qx = 0.75f * p0.x + 0.25f * p1.x;
                    var qy = 0.75f * p0.y + 0.25f * p1.y;
                    var rx = 0.25f * p0.x + 0.75f * p1.x;
                    var ry = 0.25f * p0.y + 0.75f * p1.y;
                    next.Add(new GWM_Vector2(qx, qy));
                    next.Add(new GWM_Vector2(rx, ry));
                }

                // Always keep last point
                next.Add(pts[^1]);
                pts = next;
            }

            return pts;
        }

        /// <summary>
        /// Lays out text along a (now-smoothed) path. Call this instead of CreateTextOnPath
        /// if you want each glyph to follow the gentler, smoothed polyline.
        /// </summary>
        private static List<EmpireWorldLabelPathPoint> CreateSmoothedTextOnPath(
            List<GWM_Vector2> rawPath,
            string text,
            float desiredSpacing, int smoothingIterations)
        {
            //chalkin
            var smoothed = ChaikinSmooth(rawPath, iterations: smoothingIterations);

            var result = new List<EmpireWorldLabelPathPoint>();
            if (smoothed.Count < 2 || string.IsNullOrEmpty(text))
                return result;

            var n = smoothed.Count;
            var m = text.Length;

            // build segment lengths & cumulative distances
            var segLengths = new float[n - 1];
            var cum = new float[n];
            cum[0] = 0f;
            for (var i = 1; i < n; i++)
            {
                segLengths[i - 1] = GWM_Vector2.Distance(smoothed[i - 1], smoothed[i]);
                cum[i] = cum[i - 1] + segLengths[i - 1];
            }

            var pathLen = cum[n - 1];

            // clamp spacing so (m – 1)*spacing <= pathLen
            var maxSpacing = (m > 1) ? (pathLen / (m - 1)) : desiredSpacing;
            var spacing = Mathf.Min(desiredSpacing, maxSpacing);

            var textSpan = spacing * (m - 1);
            var startOff = (pathLen - textSpan) * 0.5f;

            // helper: get unit‐tangent at distance d along the smoothed path
            GWM_Vector2 GetTangent(float d)
            {
                var dd = Mathf.Clamp(d, 0f, pathLen);
                var si = Array.BinarySearch(cum, dd);
                if (si < 0) si = ~si - 1;
                si = Mathf.Clamp(si, 0, n - 2);

                var p0 = smoothed[si];
                var p1 = smoothed[si + 1];
                return (p1 - p0).normalized;
            }

            // lay out each character
            for (var i = 0; i < m; i++)
            {
                var d = startOff + i * spacing;

                var si = Array.BinarySearch(cum, d);
                if (si < 0) si = ~si - 1;
                si = Mathf.Clamp(si, 0, n - 2);

                var segStart = cum[si];
                var t = (segLengths[si] > 0f) ? (d - segStart) / segLengths[si] : 0f;

                // interpolate exact float position
                var a = smoothed[si];
                var b = smoothed[si + 1];
                var px = a.x + (b.x - a.x) * t;
                var py = a.y + (b.y - a.y) * t;

                // rotation from tangent (no +90°, as requested)
                var tan = GetTangent(d);
                var rot = Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg;

                // round to ints for grid
                var ix = Mathf.RoundToInt(px);
                var iy = Mathf.RoundToInt(py);

                result.Add(new EmpireWorldLabelPathPoint(
                    ix,
                    iy,
                    text[i].ToString(),
                    rot));
            }

            return result;
        }
    }
}