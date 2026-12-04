using SkiaSharp;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Source.WorldMap.AreaLabels;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class FontUtilities
{
    public static double CalculateLetterSpacing(string text, double pathLength, double widthPerSvgUnit, double fontSize)
    {
        return fontSize;
    }

    public static (float widthPerFontUnit, float aspectRatio) GetFontMetrics(string text, string fontFamily)
    {
        const float referenceFontSize = 100f;

        var typeface = FontManager.GetCustomFont(fontFamily);
        using var font = new SKFont(typeface, referenceFontSize);

        // Measure text width
        var textWidth = font.MeasureText(text);

        // Get font metrics for height measurement
        font.GetFontMetrics(out var metrics);
        var textHeight = metrics.Descent - metrics.Ascent; // Total height of text

        // Compute scaling values
        var widthPerFontUnit = textWidth / referenceFontSize;
        var aspectRatio = textWidth / textHeight;

        return (widthPerFontUnit, aspectRatio);
    }

    public static List<List<FontMeasurement>> GetMeasurements(
        SKPath centerline, List<Vector2> polygon, float measurementStep, float offset, float rayLength = 1000f)
    {
        using var pathMeasure = new SKPathMeasure(centerline, false);
        var length = pathMeasure.Length;
        var measurements = new List<List<FontMeasurement>>();

        var maxHalfWidth = Math.Min(length * offset, length * (1 - offset));

        for (float halfWidth = 0; halfWidth < maxHalfWidth; halfWidth += measurementStep)
        {
            var measurementPair = new List<FontMeasurement>();

            foreach (var l in new[] { length * offset + halfWidth, length * offset - halfWidth })
            {
                if (!pathMeasure.GetPositionAndTangent(l, out var point, out var tangentVector))
                    continue;

                var tangentAngle = MathF.Atan2(tangentVector.Y, tangentVector.X);

                // Generate perpendicular rays
                var perpendicularAngles = new[] { tangentAngle - MathF.PI / 2, tangentAngle + MathF.PI / 2 };

                var intersections = perpendicularAngles
                                    .Select(angle => FindClosestPolygonIntersection(
                                        new Vector2(point.X, point.Y),
                                        RotatePoint(new Vector2(point.X + rayLength, point.Y), angle,
                                            new Vector2(point.X, point.Y)),
                                        polygon))
                                    .Where(result => result.HasValue)
                                    .OrderBy(result => result!.Value.Distance)
                                    .ToList();

                if (intersections.Count == 0)
                    continue;

                var closest = intersections[0]!.Value;

                measurementPair.Add(new FontMeasurement
                {
                    Distance = closest.Distance, Intersection = closest.IntersectionPoint // Optional
                });
            }

            if (measurementPair.Count > 0)
            {
                measurements.Add(measurementPair);
            }
        }

        return measurements;
    }


    public static double GetMaxFontSize(
        List<List<FontMeasurement>> measurements,
        float measurementStep,
        float aspectRatio,
        float widthPerFontUnit)
    {
        var ceiling = double.PositiveInfinity;
        var maxWidth = 0d;

        for (var i = 0; i < measurements.Count; i++)
        {
            foreach (var measurement in measurements[i])
            {
                // Maintain the GLOBAL minimum (ceiling) across ALL previous steps
                ceiling = Math.Min(ceiling, measurement.Distance);
            }

            // Calculate width limited by either:
            //  - distance traveled along the path (i * step)
            //  - current narrowest polygon width (ceiling)
            var widthAtStep = 2f * Math.Min(i * measurementStep, ceiling * aspectRatio);

            // Keep track of largest achievable width
            maxWidth = Math.Max(maxWidth, widthAtStep);
        }

        // Convert the measured width to SVG font size units
        return maxWidth / widthPerFontUnit;
    }
    
    private static Vector2 RotatePoint(Vector2 point, float angle, Vector2 pivot)
    {
        var s = MathF.Sin(angle);
        var c = MathF.Cos(angle);

        // Translate point back to origin
        var x = point.x - pivot.x;
        var y = point.y - pivot.y;

        // Rotate point
        var xNew = x * c - y * s;
        var yNew = x * s + y * c;

        // Translate point back
        return new Vector2(xNew + pivot.x, yNew + pivot.y);
    }

    private static (double Distance, Vector2 IntersectionPoint)? FindClosestPolygonIntersection(Vector2 start, Vector2 end, List<Vector2> polygon)
    {
        var minDistance = double.MaxValue;
        Vector2 closestIntersection = default;
        var found = false;

        for (var i = 0; i < polygon.Count; i++)
        {
            var p1 = polygon[i];
            var p2 = polygon[(i + 1) % polygon.Count];

            var intersection = GetLineIntersection(start, end, p1, p2);
            if (intersection.HasValue)
            {
                var distance = Vector2.Distance(start, intersection.Value);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestIntersection = intersection.Value;
                    found = true;
                }
            }
        }

        return found ? (minDistance, closestIntersection) : null;
    }

    private static Vector2? GetLineIntersection(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
    {
        var a1 = p2.y - p1.y;
        var b1 = p1.x - p2.x;
        var c1 = a1 * p1.x + b1 * p1.y;

        var a2 = q2.y - q1.y;
        var b2 = q1.x - q2.x;
        var c2 = a2 * q1.x + b2 * q1.y;

        var det = a1 * b2 - a2 * b1;

        if (Math.Abs(det) < 1e-6f) // Parallel lines
            return null;

        var x = (b2 * c1 - b1 * c2) / det;
        var y = (a1 * c2 - a2 * c1) / det;

        if (IsPointOnSegment(x, y, p1, p2) && IsPointOnSegment(x, y, q1, q2))
            return new Vector2(x, y);

        return null;
    }

    private static bool IsPointOnSegment(double x, double y, Vector2 a, Vector2 b)
    {
        return Math.Min(a.x, b.x) <= x && x <= Math.Max(a.x, b.x) &&
               Math.Min(a.y, b.y) <= y && y <= Math.Max(a.y, b.y);
    }
}


public class FontMeasurement
{
    public double Distance { get; set; }
    public Vector2 Intersection { get; set; } // Optional, only if needed
}
