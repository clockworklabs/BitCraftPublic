using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public static class MathUtil
{
    /// <summary>
    /// Assumes ray starts INSIDE the circle
    /// </summary>
    /// <param name="circleCenter"></param>
    /// <param name="circleRadius"></param>
    /// <param name="rayStart"></param>
    /// <param name="rayDirection"></param>
    /// <param name="intersectionPoint"></param>
    /// <returns></returns>
    public static Vector2 CircleRayIntersection(Vector2 circleCenter, float circleRadiusSqr, Vector2 rayStart, Vector2 rayDirection)
    {
#if UNITY_EDITOR
        UnityEngine.Assertions.Assert.IsTrue((circleCenter - rayStart).sqrMagnitude < circleRadiusSqr, "Ray must start inside the circle");
#endif

        //https://www.scratchapixel.com/lessons/3d-basic-rendering/minimal-ray-tracer-rendering-simple-shapes/ray-sphere-intersection
        // geometric solution
        var L = circleCenter - rayStart;
        float tca = Vector2.Dot(L, rayDirection);
        // if (tca < 0) return false;
        float d = L.sqrMagnitude - tca * tca;
        // if (d > radius2) return false; //Our ray starts inside the circle so there's always 1 intersection point
        float thc = Mathf.Sqrt(circleRadiusSqr - d);

        //Solutions
        //Since ray starts inside the circle one point is guaranteed to be behind the ray and one in front of it
        //float t0 = tca - thc; //This is always behind ray in our case
        float t1 = tca + thc;

        return rayStart + rayDirection * t1;
    }

    public static bool LineSegmentIntersection(Vector2 p00, Vector2 p01, Vector2 p10, Vector2 p11, out Vector2 i)
    {
        //https://stackoverflow.com/questions/563198/how-do-you-detect-where-two-line-segments-intersect
        float s1_x, s1_y, s2_x, s2_y;
        s1_x = p01.x - p00.x; s1_y = p01.y - p00.y;
        s2_x = p11.x - p10.x; s2_y = p11.y - p10.y;

        float s, t;
        s = (-s1_y * (p00.x - p10.x) + s1_x * (p00.y - p10.y)) / (-s2_x * s1_y + s1_x * s2_y);
        t = (s2_x * (p00.y - p10.y) - s2_y * (p00.x - p10.x)) / (-s2_x * s1_y + s1_x * s2_y);

        //Using this instead of [0..1] handles cases where line is RIGHT on the edge of a segment
        const float LOW_BOUND = -0.0015f;
        const float HIGH_BOUND = 1.0015f;
        if (s >= LOW_BOUND && s <= HIGH_BOUND && t >= LOW_BOUND && t <= HIGH_BOUND)
        {
            // Collision detected
            i = new Vector2(p00.x + (t * s1_x), p00.y + (t * s1_y));
            return true;
        }

        i = default;
        return false; // No collision
    }

    public static bool HexTileRayIntersection(Vector2 start, Vector2 end, Vector2 tileCenter, float tileInnerRadius, float tileOuterRadius, out Vector2 intersectionPoint)
    {
        var dir = end - start;
        if (dir.sqrMagnitude < 1)
        {
            //Short segments can lead to floating point errors. Make segment longer without creating more intersections
            dir.Normalize();
            if ((start - tileCenter).sqrMagnitude < (end - tileCenter).sqrMagnitude) //Start is closer to tile center, so move end away
            {
                end = start + dir;
            }
            else //End is closer to tile center, so move start away
            {
                start = end - dir;
            }
        }

        var verts = HexMetrics.VertPointyDirectionMultipliers2D;
        var v0 = tileCenter + new Vector2(verts[0].x * tileInnerRadius, verts[0].y * tileOuterRadius);
        var v1 = tileCenter + new Vector2(verts[1].x * tileInnerRadius, verts[1].y * tileOuterRadius);
        var v2 = tileCenter + new Vector2(verts[2].x * tileInnerRadius, verts[2].y * tileOuterRadius);
        var v3 = tileCenter + new Vector2(verts[3].x * tileInnerRadius, verts[3].y * tileOuterRadius);
        var v4 = tileCenter + new Vector2(verts[4].x * tileInnerRadius, verts[4].y * tileOuterRadius);
        var v5 = tileCenter + new Vector2(verts[5].x * tileInnerRadius, verts[5].y * tileOuterRadius);

        //end += end - start; //Extend segment to get around floating point errors
        Vector2 r;
        if (LineSegmentIntersection(start, end, v0, v1, out r)) { intersectionPoint = r; return true; }
        if (LineSegmentIntersection(start, end, v1, v2, out r)) { intersectionPoint = r; return true; }
        if (LineSegmentIntersection(start, end, v2, v3, out r)) { intersectionPoint = r; return true; }
        if (LineSegmentIntersection(start, end, v3, v4, out r)) { intersectionPoint = r; return true; }
        if (LineSegmentIntersection(start, end, v4, v5, out r)) { intersectionPoint = r; return true; }
        if (LineSegmentIntersection(start, end, v5, v0, out r)) { intersectionPoint = r; return true; }

        //Edge case: start-end segment is one of tile's edges
        var dir0 = v1 - v0;
        var dir1 = v2 - v1;
        var dir2 = v3 - v2;
        var dir3 = v4 - v3;
        var dir4 = v5 - v4;
        var dir5 = v0 - v5;

        var minEdgeLength = Mathf.Min(tileInnerRadius, tileOuterRadius);
        var maxDistanceFromVert = Mathf.Pow(minEdgeLength / 2f, 2f) - 0.01f; //Consider start point to be close to a vert if it's less than half an edge distance away
        var isStartNearV0 = (start - v0).sqrMagnitude < maxDistanceFromVert;
        var isStartNearV1 = (start - v1).sqrMagnitude < maxDistanceFromVert;
        var isStartNearV2 = (start - v2).sqrMagnitude < maxDistanceFromVert;
        var isStartNearV3 = (start - v3).sqrMagnitude < maxDistanceFromVert;
        var isStartNearV4 = (start - v4).sqrMagnitude < maxDistanceFromVert;
        var isStartNearV5 = (start - v5).sqrMagnitude < maxDistanceFromVert;

        //Edges are collinear if the angle between them is either 0, or 180
        var isEdgeCollinear0 = Vector2.Angle(dir, dir0) % 179.99f < 0.1f;
        var isEdgeCollinear1 = Vector2.Angle(dir, dir1) % 179.99f < 0.1f;
        var isEdgeCollinear2 = Vector2.Angle(dir, dir2) % 179.99f < 0.1f;
        var isEdgeCollinear3 = Vector2.Angle(dir, dir3) % 179.99f < 0.1f;
        var isEdgeCollinear4 = Vector2.Angle(dir, dir4) % 179.99f < 0.1f;
        var isEdgeCollinear5 = Vector2.Angle(dir, dir5) % 179.99f < 0.1f;

        if (isEdgeCollinear0 & (isStartNearV0 | isStartNearV1)) { intersectionPoint = isStartNearV0 ? v1 : v0; return true; }
        if (isEdgeCollinear1 & (isStartNearV1 | isStartNearV2)) { intersectionPoint = isStartNearV1 ? v2 : v1; return true; }
        if (isEdgeCollinear2 & (isStartNearV2 | isStartNearV3)) { intersectionPoint = isStartNearV2 ? v3 : v2; return true; }
        if (isEdgeCollinear3 & (isStartNearV3 | isStartNearV4)) { intersectionPoint = isStartNearV3 ? v4 : v3; return true; }
        if (isEdgeCollinear4 & (isStartNearV4 | isStartNearV5)) { intersectionPoint = isStartNearV4 ? v5 : v4; return true; }
        if (isEdgeCollinear5 & (isStartNearV5 | isStartNearV0)) { intersectionPoint = isStartNearV5 ? v0 : v5; return true; }

        //Edge case: one of the points is right on the edge
        const float MAX_DISTANCE = 0.01f;
        if (PointDistanceToLine(start, v0, v1) < MAX_DISTANCE ||
            PointDistanceToLine(start, v1, v2) < MAX_DISTANCE ||
            PointDistanceToLine(start, v2, v3) < MAX_DISTANCE ||
            PointDistanceToLine(start, v3, v4) < MAX_DISTANCE ||
            PointDistanceToLine(start, v4, v5) < MAX_DISTANCE ||
            PointDistanceToLine(start, v5, v0) < MAX_DISTANCE)
        {
            intersectionPoint = start;
            return true;
        }

        intersectionPoint = Vector2.zero;
        return false;
    }

    public static bool IsPointInsideTriangle(Vector2 p, Vector2 t0, Vector2 t1, Vector2 t2)
    {
        float dX = p.x - t2.x;
        float dY = p.y - t2.y;
        float dX21 = t2.x - t1.x;
        float dY12 = t1.y - t2.y;
        float d = dY12 * (t0.x - t2.x) + dX21 * (t0.y - t2.y);
        float s = dY12 * dX + dX21 * dY;
        float t = (t2.y - t0.y) * dX + (t0.x - t2.x) * dY;
        if (d < 0) return s <= 0 && t <= 0 && s + t >= d;
        return s >= 0 && t >= 0 && s + t <= d;
    }

    public static List<(Vector2, Vector2, Vector2)> TriangulatePolygon_EarClipping(List<Vector2> polygon)
    {
        //Ear clipping
        //https://swaminathanj.github.io/cg/PolygonTriangulation.html
        //https://github.com/SebLague/Ear-Clipping-Triangulation/blob/master/Scripts/Triangulator.cs
        //Note: this is a pretty slow implementation of ear clipping (O(n^4)) and should only be used for polygons with small number of verts

        //Assumes polygon (convex or concave) doesn't have any holes or intersecting edges
        if (polygon == null || polygon.Count < 3)
        {
            return new List<(Vector2, Vector2, Vector2)>(0);
        }
        if (polygon.Count == 3)
        {
            return new List<(Vector2, Vector2, Vector2)>(1)
            {
                (polygon[0], polygon[1], polygon[2])
            };
        }

        var n = polygon.Count;
        var remainingVerts = polygon.ToList();
        polygon = remainingVerts;

        List<int> C;
        List<int> R = new List<int>(n);
        List<int> E = new List<int>(n);
        UpdateCRE();
        void UpdateCRE()
        {
            C = ConvexHullForPolygon_JarvisMarch(remainingVerts);

            R.Clear();
            for (int i = 0; i < n; i++)
            {
                if (!C.Contains(i))
                {
                    R.Add(i);
                }
            }

            E.Clear();
            var ccount = C.Count;
            for (int i = 0; i < ccount; i++)
            {
                var ic = C[i];
                var iprev = (ic - 1 + n) % n;
                var inext = (ic + 1) % n;
                if (R.Contains(iprev) || R.Contains(inext))
                {
                    E.Add(ic);
                }
            }
        }

        List<(Vector2, Vector2, Vector2)> result = new List<(Vector2, Vector2, Vector2)>(n - 2);
        List<int> ind = new List<int>();
        while (polygon.Count > 3)
        {
            if (E.Count != 0)
            {
                for (int ei = 0; ei < E.Count; ei++)
                {
                    var ear = E[ei];
                    (int prevInd, int nextInd) = prevAndNextVertIndices(ear);
                    if (!doesTriangleContainRVerts(prevInd, ear, nextInd))
                    {
                        clipEar(ear);
                        break;
                    }
                }
            }
            else //Polygon is convex
            {
                clipEar(C[0]);
            }


            (int, int) prevAndNextVertIndices(int ind)
            {
                return ((ind - 1 + n) % n, (ind + 1) % n);
            }
            bool doesTriangleContainRVerts(int i1, int i2, int i3)
            {
                var v1 = polygon[i1];
                var v2 = polygon[i2];
                var v3 = polygon[i3];
                foreach (var ri in R)
                {
                    if (ri == i1 || ri == i2 || ri == i3)
                    {
                        continue;
                    }
                    var r = polygon[ri];
                    if (IsPointInsideTriangle(r, v1, v2, v3))
                    {
                        return true;
                    }
                }
                return false;
            }
            void clipEar(int earIndex)
            {
                //Clip ear
                (int prevVertIndex, int nextVertIndex) = prevAndNextVertIndices(earIndex);
                result.Add((polygon[prevVertIndex], polygon[earIndex], polygon[nextVertIndex]));
                ind.Add(earIndex);

                remainingVerts.RemoveAt(earIndex);
                n--;

                //Doing this is slower than what the link suggests, but it's much more readable and reliable
                UpdateCRE();
            }
        }

        result.Add((polygon[C[0]], polygon[C[1]], polygon[C[2]]));
        return result;
    }

    //Returns points from a polygon that form a convex hull
    public static List<int> ConvexHullForPolygon_JarvisMarch(List<Vector2> points)
    {
        //https://algorithmtutor.com/Computational-Geometry/Convex-Hull-Algorithms-Jarvis-s-March/
        //Find point with min x
        float minX = points.Min(a => a.x);
        int startIndex = points.FindIndex(a => a.x == minX);
        var start = points[startIndex];

        int l = startIndex;
        var pl = points[l];
        var c = points.Count;
        var result = new List<int>(c / 2);
        result.Add(startIndex);
        while (true)
        {
            var q = (l + 1) % c;
            var pq = points[q];
            for (int i = 0; i < c; i++)
            {
                if (i == l)
                {
                    continue;
                }
                var pi = points[i];
                var v1 = pi - pl;
                var v2 = pq - pl;
                var d = Vector2CrossProduct(v1, v2);
                if (d > 0 || (d == 0 && v1.sqrMagnitude > v2.sqrMagnitude))
                {
                    q = i;
                    pq = pi;
                }
            }
            l = q;
            pl = pq;
            if (l == startIndex)
            {
                break;
            }
            result.Add(q);
        }

        return result;
    }

    public static float Vector2CrossProduct(Vector2 qp, Vector2 rp)
    {
        return qp.x * rp.y - rp.x * qp.y;
    }

    /// <summary>
    /// Returns angle (in degrees) between the two sides of equal length
    /// </summary>
    /// <param name="sameLengthSides"></param>
    /// <param name="baseSide"></param>
    /// <returns></returns>
    public static float IsoscelesTriangle_AngleBetweenSameLengthSides(float sameLengthSides, float baseSide)
    {
        var d = baseSide * baseSide / 2 / sameLengthSides;
        var h = Mathf.Sqrt(baseSide * baseSide - d * d);
        var angle = Mathf.Atan2(h, sameLengthSides - d) * Mathf.Rad2Deg;
        return angle;
    }

    /// <summary>
    /// Returns angle (in degrees) between the "base" and one of the sides
    /// </summary>
    /// <param name="sameLengthSides"></param>
    /// <param name="baseSide"></param>
    /// <returns></returns>
    public static float IsoscelesTriangle_AngleBetweenDifferentLengthSides(float sameLengthSides, float baseSide)
    {
        return (180f - IsoscelesTriangle_AngleBetweenSameLengthSides(sameLengthSides, baseSide)) / 2f;
    }

    public static float PointDistanceToLine(Vector2 p, Vector2 line1, Vector2 line2)
    {
        var x_diff = line2.x - line1.x;
        var y_diff = line2.y - line1.y;
        var num = Mathf.Abs(y_diff * p.x - x_diff * p.y + line2.x * line1.y - line2.y * line1.x);
        var den = Mathf.Sqrt(y_diff * y_diff + x_diff * x_diff);
        return num / den;
    }

    public static Vector2 NearestPointOnLineSegmentToAPoint(Vector2 p, Vector2 line1, Vector2 line2)
    {
        //https://forum.unity.com/threads/how-do-i-find-the-closest-point-on-a-line.340058/
        var dir = line2 - line1;
        var mag = dir.magnitude;
        dir /= mag;

        var v = p - line1;
        var d = Vector2.Dot(v, dir);
        d = Mathf.Clamp(d, 0f, mag);

        var r = line1 + dir * d;
        return r;
    }

    public static (Vector2 point, float distance) NearestPointToHexTileEdge(Vector2 p, Vector2 tileCenter, float tileInnerRadius, float tileOuterRadius)
    {
        var verts = HexMetrics.VertPointyDirectionMultipliers2D;
        var v0 = tileCenter + new Vector2(verts[0].x * tileInnerRadius, verts[0].y * tileOuterRadius);
        var v1 = tileCenter + new Vector2(verts[1].x * tileInnerRadius, verts[1].y * tileOuterRadius);
        var v2 = tileCenter + new Vector2(verts[2].x * tileInnerRadius, verts[2].y * tileOuterRadius);
        var v3 = tileCenter + new Vector2(verts[3].x * tileInnerRadius, verts[3].y * tileOuterRadius);
        var v4 = tileCenter + new Vector2(verts[4].x * tileInnerRadius, verts[4].y * tileOuterRadius);
        var v5 = tileCenter + new Vector2(verts[5].x * tileInnerRadius, verts[5].y * tileOuterRadius);

        var c0 = NearestPointOnLineSegmentToAPoint(p, v0, v1);
        var c1 = NearestPointOnLineSegmentToAPoint(p, v1, v2);
        var c2 = NearestPointOnLineSegmentToAPoint(p, v2, v3);
        var c3 = NearestPointOnLineSegmentToAPoint(p, v3, v4);
        var c4 = NearestPointOnLineSegmentToAPoint(p, v4, v5);
        var c5 = NearestPointOnLineSegmentToAPoint(p, v5, v0);

        var d0 = (p - c0).magnitude;
        var d1 = (p - c1).magnitude;
        var d2 = (p - c2).magnitude;
        var d3 = (p - c3).magnitude;
        var d4 = (p - c4).magnitude;
        var d5 = (p - c5).magnitude;

        var minDistance = Mathf.Min(d0, Mathf.Min(d1, Mathf.Min(d2, Mathf.Min(d3, Mathf.Min(d4, d5)))));
        if (minDistance == d0) { return (c0, d0); }
        if (minDistance == d1) { return (c1, d1); }
        if (minDistance == d2) { return (c2, d2); }
        if (minDistance == d3) { return (c3, d3); }
        if (minDistance == d4) { return (c4, d4); }
        return (c5, d5);
    }
}