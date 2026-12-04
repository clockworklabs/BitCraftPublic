using BitCraft;
using MIConvexHull;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class ConvexHullUtility
{
    public static List<LargeHexTile> GetConvexHull(List<LargeHexTile> points, float convexHullTolerance)
    {
        if (points.Count < 3)
            return [..points]; // Convex hull is the same as input for 2 or fewer points.

        var vertices = points.Select(p => new ConvexHullVertex(p)).ToArray();
        var hullResult = ConvexHull.Create2D(vertices, convexHullTolerance);

        if (hullResult.Outcome != ConvexHullCreationResultOutcome.Success)
        {
            // Logger.Info($"Failed to create convex hull: {hullResult.Outcome} - {hullResult.ErrorMessage}");            
            return points;
        }

        return hullResult.Result.Select(p => p.OriginalCoordinates).ToList();
    }
}