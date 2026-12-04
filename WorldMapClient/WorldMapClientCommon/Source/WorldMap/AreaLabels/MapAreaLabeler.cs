using MIConvexHull;
using QuikGraph;
using Simplify.NET;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Source.WorldMap.Utilities;

namespace WorldMapClientCommon.Source.WorldMap.AreaLabels;

public static class MapAreaLabeler
{
    public static List<Vector2> GetAreaLabelPath(List<Vector2> areaPoints,
        UndirectedGraph<VoronoiNode, Edge<VoronoiNode>> voronoiGraph,
        PathfindingStrategyCode areaLabelPathFitnessFunctionStrategy, float areaLabelPathFitnessFunctionBorderPenalty,
        float areaLabelPathFitnessFunctionVerticalPenalty,
        float areaLabelPathFitnessFunctionAnglePenalty,
        int areaLabelLineSimplificationWindow, float areaLabelLineSimplificationTolerance, out bool flipText)
    {
        //generate voronoi edges
        // Logger.Info($"Voronoi graph count { voronoiGraph.Vertices.Count()}");

        var centerline = MapAreaLabelPathfindingUtilities.FindBestCenterlinePath(areaPoints, voronoiGraph,
            areaLabelPathFitnessFunctionStrategy,
            areaLabelPathFitnessFunctionBorderPenalty,
            areaLabelPathFitnessFunctionVerticalPenalty, areaLabelPathFitnessFunctionAnglePenalty);

        // centerline = MathUtilities.GetPointsBetweenEachSegment(centerline, settings.AreaLabelCenterLineMidPointsCount);
        // Logger.Info($"Centerline: {centerline.Count}");

        centerline =
            SmoothPathWithMovingAverage(centerline, areaLabelLineSimplificationWindow);

        centerline = SimplifyPath(centerline, areaLabelLineSimplificationTolerance);

        flipText = ShouldFlipText(centerline);

        if (flipText) centerline.Reverse();

        return centerline;
    }

    public static List<Vector2> SmoothPathWithMovingAverage(List<Vector2> path, int windowSize = 3)
    {
        if (path.Count < windowSize) return path;

        var smoothedPath = new List<Vector2>();

        for (var i = 0; i < path.Count; i++)
        {
            var start = Math.Max(0, i - windowSize / 2);
            var end = Math.Min(path.Count - 1, i + windowSize / 2);

            var avgX = path.Skip(start).Take(end - start + 1).Average(p => p.x);
            var avgY = path.Skip(start).Take(end - start + 1).Average(p => p.y);

            smoothedPath.Add(new Vector2(avgX, avgY));
        }

        return smoothedPath;
    }

    public static UndirectedGraph<VoronoiNode, Edge<VoronoiNode>> GenerateVoronoiGraph(
        List<Vector2> polygonOutline,
        int voronoiBoundaryCountMin,
        int voronoiBoundaryCountMax,
        float voronoiBoundaryPointCountMultiplier,
        float voronoiBoundaryPadding,
        int voronoiInteriorPointCountMin,
        int voronoiInteriorPointCountMax,
        float voronoiInteriorPointCountMultiplier,
        float voronoiInteriorPointPaddingPercentage,
        float voronoiPlaneDistanceToleranceMultiplier)
    {
        var graph = new UndirectedGraph<VoronoiNode, Edge<VoronoiNode>>();
        var boundaryPoints = GetBoundaryPoints(polygonOutline, out var boundaryMinMax, voronoiBoundaryCountMin, voronoiBoundaryCountMax, voronoiBoundaryPointCountMultiplier, voronoiBoundaryPadding);

        if (!boundaryPoints.Any())
            return graph;

        // 2) Add interior sites strictly inside the polygon
        var interiorSites = GenerateInteriorPoints_Even(
            polygonOutline,
            boundaryMinMax,
            voronoiInteriorPointCountMin,
            voronoiInteriorPointCountMax,
            voronoiInteriorPointCountMultiplier,
            voronoiInteriorPointPaddingPercentage
        );
        interiorSites.AddRange(polygonOutline.Select(a => new VoronoiVertex(a.x, a.y)));

        var dx = boundaryMinMax.Item2.x - boundaryMinMax.Item1.x;
        var dy = boundaryMinMax.Item2.y - boundaryMinMax.Item1.y;
        var diagonal = Math.Sqrt(dx*dx + dy*dy);
        var voronoiPlaneDistanceTolerance_Calculated = diagonal * 1.5f * voronoiPlaneDistanceToleranceMultiplier;
        
        // 3) Build the Voronoi mesh
        var voronoi = VoronoiMesh.Create<VoronoiVertex, VoronoiCell>(
            interiorSites,
            voronoiPlaneDistanceTolerance_Calculated
        );

        // 4) Clip edges to polygon and collect segments inside
        var clippedSegments = new List<(Vector2 Start, Vector2 End)>();
        foreach (var edge in voronoi.Edges)
        {
            var a = edge.Source.Circumcenter;
            var b = edge.Target.Circumcenter;

            var aIn = MathUtilities.IsInsidePolygon(polygonOutline, a);
            var bIn = MathUtilities.IsInsidePolygon(polygonOutline, b);

            if (aIn && bIn)
            {
                clippedSegments.Add((a, b));
            }
            else if (aIn || bIn)
            {
                if (MathUtilities.ClipLineToPolygon(a, b, polygonOutline, out var newA, out var newB))
                    clippedSegments.Add((newA, newB));
            }
        }

        // 5) Build graph: add only nodes strictly inside polygon
        var nodeLookup = new Dictionary<Vector2, VoronoiNode>(new Vector2EqualityComparer());
        foreach (var (p1, p2) in clippedSegments)
        {
            if (!nodeLookup.TryGetValue(p1, out var n1))
            {
                n1 = new VoronoiNode(p1);
                nodeLookup[p1] = n1;
                graph.AddVertex(n1);
            }

            if (!nodeLookup.TryGetValue(p2, out var n2))
            {
                n2 = new VoronoiNode(p2);
                nodeLookup[p2] = n2;
                graph.AddVertex(n2);
            }

            graph.AddEdge(new Edge<VoronoiNode>(n1, n2));
        }

        return graph;
    }

    private static List<VoronoiVertex> GenerateInteriorPoints_Even(List<Vector2> polygon,
        (Vector2, Vector2) boundaryMinMax,
        int pointCountMin,
        int pointCountMax,
        float pointCountMultiplier,
        float paddingFactor = 0.25f)
    {
        var results = new List<VoronoiVertex>();

        // Axis-aligned bounding box of the polygon
        var minX = boundaryMinMax.Item1.x;
        var maxX = boundaryMinMax.Item2.x;
        var minY = boundaryMinMax.Item1.y;
        var maxY = boundaryMinMax.Item2.y;

        // Apply padding inward
        var padX = (maxX - minX) * paddingFactor;
        var padY = (maxY - minY) * paddingFactor;
        var ix0 = minX + padX;
        var ix1 = maxX - padX;
        var iy0 = minY + padY;
        var iy1 = maxY - padY;

        // Determine grid resolution
        var xCount = Math.Min(
            pointCountMax,
            Math.Max(pointCountMin, (int)((ix1 - ix0) * pointCountMultiplier))
        );
        var yCount = Math.Min(
            pointCountMax,
            Math.Max(pointCountMin, (int)((iy1 - iy0) * pointCountMultiplier))
        );

        if (xCount <= 0 || yCount <= 0)
            return results;

        var dx = xCount > 1 ? (ix1 - ix0) / (xCount - 1) : 0;
        var dy = yCount > 1 ? (iy1 - iy0) / (yCount - 1) : 0;

        for (var xi = 0; xi < xCount; xi++)
        {
            for (var yi = 0; yi < yCount; yi++)
            {
                var x = ix0 + xi * dx;
                var y = iy0 + yi * dy;
                var candidate = new VoronoiVertex(x, y);

                if (MathUtilities.IsInsidePolygon(polygon, candidate.ToVector2()))
                    results.Add(candidate);
            }
        }

        return results;
    }

    private static List<VoronoiVertex> GetBoundaryPoints(List<Vector2> polygon, out (Vector2, Vector2) boundaryPoints,
        int voronoiBoundaryPointCountMin, int voronoiBoundaryPointCountMax, float voronoiBoundaryPointCountMultiplier,
        float padding = 0)
    {
        boundaryPoints = MapAreaLabelPathfindingUtilities.GetBoundaryBoundingBox(polygon, padding);

        return CoordinateUtilities.GetPointsAlongAreaPerimeter(polygon,
            boundaryPoints, voronoiBoundaryPointCountMin, voronoiBoundaryPointCountMax,
            voronoiBoundaryPointCountMultiplier).Union(new List<Vector2>
        {
            new Vector2(boundaryPoints.Item1.x, boundaryPoints.Item1.y),
            new Vector2(boundaryPoints.Item2.x, boundaryPoints.Item1.y),
            new Vector2(boundaryPoints.Item1.x, boundaryPoints.Item2.y),
            new Vector2(boundaryPoints.Item2.x, boundaryPoints.Item2.y)
        }).Select(a => new VoronoiVertex(a.x, a.y)).ToList();
    }

    private static List<Vector2> SimplifyPath(List<Vector2> path, float tolerance)
    {
        if (path.Count < 3) return path; // Not enough points for simplification

        var coordinateList = path.Select(p => new Point(p.x, p.y)).ToList();
        var simplified = SimplifyNet.Simplify(coordinateList, tolerance);

        return simplified.Select(c => new Vector2((float)c.X, (float)c.Y)).ToList();
    }

    private static bool ShouldFlipText(List<Vector2> path)
    {
        if (path == null || path.Count < 2)
            return false;

        // If we’re drawing from point A to point B,
        // flip only when B lies to the left of A.
        return path.Last().x < path.First().x;
    }
}