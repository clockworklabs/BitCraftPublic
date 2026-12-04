using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class MathUtilities
{
    public static readonly float Sqrt3Div2 = (float)Math.Sqrt(3) / 2f;
    public static readonly float OneDivSqrt3Div2 = 1f / Sqrt3Div2;

    public static float Remap(float value, float fromMin, float fromMax, float toMin, float toMax)
    {
        return toMin + (value - fromMin) * (toMax - toMin) / (fromMax - fromMin);
    }

    public static bool IsInsidePolygon(List<Vector2> polygon, Vector2 point)
    {
        var crossingNumber = 0;
        var count = polygon.Count;

        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            var v1 = polygon[i];
            var v2 = polygon[j];

            // Check if the point's Y is between the Y range of the edge
            if ((v1.y > point.y) != (v2.y > point.y))
            {
                // Compute intersection of the polygon edge with the horizontal line at point.y
                var xIntersection = v1.x + (point.y - v1.y) * (v2.x - v1.x) / (v2.y - v1.y);

                // If the intersection is to the right of the point, it counts as a crossing
                if (point.x < xIntersection)
                {
                    crossingNumber++;
                }
            }
        }

        return (crossingNumber % 2 == 1); // Odd crossings = inside, even = outside
    }


    public static (float xMin, float xMax, float yMin, float yMax) GetExtent(List<Vector2> polygon)
    {
        var xMin = (float)polygon.Min(p => p.x);
        var xMax = (float)polygon.Max(p => p.x);
        var yMin = (float)polygon.Min(p => p.y);
        var yMax = (float)polygon.Max(p => p.y);

        return (xMin - 1, xMax + 1, yMin - 1, yMax + 1);
    }

    public static bool ClipLineToPolygon(Vector2 start, Vector2 end, List<Vector2> polygon, out Vector2 clippedStart, out Vector2 clippedEnd)
    {
        clippedStart = start;
        clippedEnd = end;

        var intersections = new List<Vector2>();

        for (var i = 0; i < polygon.Count; i++)
        {
            var p1 = polygon[i];
            var p2 = polygon[(i + 1) % polygon.Count];

            if (LineSegmentsIntersect(start, end, p1, p2, out var intersection))
            {
                intersections.Add(intersection);
            }
        }

        if (intersections.Count == 0)
        {
            return false;
        }

        intersections.Sort((a, b) => Vector2.Distance(start, a).CompareTo(Vector2.Distance(start, b)));

        clippedStart = IsInsidePolygon(polygon, start) ? start : intersections[0];
        clippedEnd = IsInsidePolygon(polygon, end) ? end : intersections.Last();

        return true;
    }
    
    public static bool LineSegmentsIntersect(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2, out Vector2 intersection)
    {
        intersection = Vector2.zero;

        var s1_x = p2.x - p1.x;
        var s1_y = p2.y - p1.y;
        var s2_x = q2.x - q1.x;
        var s2_y = q2.y - q1.y;

        var determinant = (-s2_x * s1_y + s1_x * s2_y);

        if (Math.Abs(determinant) < float.Epsilon) return false; // Parallel lines

        var s = (-s1_y * (p1.x - q1.x) + s1_x * (p1.y - q1.y)) / determinant;
        var t = (s2_x * (p1.y - q1.y) - s2_y * (p1.x - q1.x)) / determinant;

        if (s >= 0 && s <= 1 && t >= 0 && t <= 1)
        {
            intersection = new Vector2(p1.x + (t * s1_x), p1.y + (t * s1_y));
            return true;
        }

        return false;
    }
}