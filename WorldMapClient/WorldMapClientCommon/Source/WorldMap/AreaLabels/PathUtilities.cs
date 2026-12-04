
using WorldMapClient.Source.Lib.Utils;

namespace WorldMapClientCommon.Source.WorldMap.AreaLabels;

public static class PathUtilities
{
    public static List<Vector2> GetPointsBetweenEachSegment(List<Vector2> path, int pointsBetween)
    {
        if (path.Count < 2 || pointsBetween < 1) return path; // No need to interpolate

        var result = new List<Vector2>();

        for (var i = 0; i < path.Count - 1; i++)
        {
            var p1 = path[i];
            var p2 = path[i + 1];

            result.Add(p1); // Always add the original point

            for (var j = 1; j <= pointsBetween; j++)
            {
                var t = (float)j / (pointsBetween + 1); // Normalize between 0 and 1

                var interpolatedPoint = new Vector2(
                    p1.x + t * (p2.x - p1.x),
                    p1.y + t * (p2.y - p1.y)
                );

                result.Add(interpolatedPoint); // Add the interpolated point
            }
        }

        result.Add(path[^1]); // Add the last point
        return result;
    }
    
    public static float GetTotalPathLength(List<Vector2> path)
    {
        var length = 0d;
        for (var i = 1; i < path.Count; i++)
        {
            length += Vector2.Distance(path[i - 1], path[i]);
        }
        return (float)length;
    }
    
    public static List<(Vector2, Vector2)> SubdivideEdges(List<(Vector2, Vector2)> edges, int subSegments)
    {
        var newEdges = new List<(Vector2, Vector2)>();

        foreach (var (start, end) in edges)
        {
            var previousPoint = start;

            for (var i = 1; i <= subSegments; i++)
            {
                var t = (float)i / (subSegments + 1); // Normalize between 0 and 1

                var interpolatedPoint = new Vector2(
                    start.x + t * (end.x - start.x),
                    start.y + t * (end.y - start.y)
                );

                newEdges.Add((previousPoint, interpolatedPoint));
                previousPoint = interpolatedPoint;
            }

            newEdges.Add((previousPoint, end)); // Add the last segment to the end point
        }

        return newEdges;
    }
}