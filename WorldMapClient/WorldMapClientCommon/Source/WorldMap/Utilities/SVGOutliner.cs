using Clipper2Lib;
using SkiaSharp;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class SvgHexOutliner
{
    public static SKPath OutlineHexagonGroups(List<SKPath> hexPaths, out PathsD mergedPolygons)
    {
        var polygonPaths = new PathsD();

        // Convert each SKPath to Clipper2 format (PathsD)
        polygonPaths.AddRange(hexPaths.Select(ConvertSKPathToPathD));

        // Merge overlapping polygons using Clipper2
        mergedPolygons = MergePolygons(polygonPaths);

        // Convert merged shape to an SKPath outline
        return CreateOutlinePath(mergedPolygons);
    }

    private static PathD ConvertSKPathToPathD(SKPath path)
    {
        var pathD = new PathD();
        using var pathIter = path.CreateIterator(false);
        var points = new SKPoint[4];

        SKPathVerb verb;
        while ((verb = pathIter.Next(points)) != SKPathVerb.Done)
        {
            if (verb is SKPathVerb.Move or SKPathVerb.Line)
            {
                pathD.Add(new PointD(points[0].X, points[0].Y));
            }
        }

        return pathD;
    }

    private static PathsD MergePolygons(PathsD polygons)
    {
        var clipper = new ClipperD();
        clipper.AddSubject(polygons);

        var mergedPolygons = new PathsD();
        clipper.Execute(ClipType.Union, FillRule.NonZero, mergedPolygons);

        return mergedPolygons;
    }

    private static SKPath CreateOutlinePath(PathsD mergedPolygons)
    {
        var outline = new SKPath();

        foreach (var polygon in mergedPolygons)
        {
            if (polygon.Count <= 0) continue;

            // Start path with MoveTo
            outline.MoveTo((float)polygon[0].x, (float)polygon[0].y);

            // Add Line Segments
            for (var i = 1; i < polygon.Count; i++)
            {
                outline.LineTo((float)polygon[i].x, (float)polygon[i].y);
            }

            // Close the path to complete the polygon
            outline.Close();
        }

        return outline;
    }

}



