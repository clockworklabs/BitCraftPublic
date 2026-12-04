using BitCraft;
using BitCraft.Spacetime;
using WorldMapClient.Source.Lib.Utils;
namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class CoordinateUtilities
{
    /// <summary>
    /// Maps a rotated/flipped mega-hex coordinate into its TerrainChunkState and LargeHexTile.
    /// Guaranteed to cover every row/column exactly once.
    /// </summary>
    public static bool GetChunk(
        int pixelX,
        int pixelY,
        int imageScale, // = megaHexWidth
        int worldSize, // number of chunks per side
        out TerrainChunkState chunk,
        out LargeHexTile largeHexTile,
        float rowScale = 1f // = OneDivSqrt3Div2 for empire, 1 or 0 for terrain
    )
    {
        // 1) normalize to [0,1), centering in the middle of the pixel:
        var u = (pixelX + 0.5f) / imageScale;
        var v = (pixelY + 0.5f) / imageScale * rowScale;
        u = Mathf.Clamp01(u);
        v = Mathf.Clamp01(v);

        // 2) pick chunk via deterministic floor → [0..worldSize-1]
        var chunkX = Mathf.Clamp((int)(u * worldSize), 0, worldSize - 1);
        var chunkY = Mathf.Clamp((int)(v * worldSize), 0, worldSize - 1);

        if (!TerrainChunkState.TryGet(
                chunkX, chunkY,
                Dimensions.CurrentDimensionId,
                out chunk
            ))
        {
            largeHexTile = default;
            return false;
        }

        // 3) compute global hex offset using the same u,v
        var totalCols = worldSize * TerrainChunkState.Width;
        var totalRows = worldSize * TerrainChunkState.Height;

        var hexX = Mathf.Clamp((int)(u * totalCols), 0, totalCols - 1);
        var hexY = Mathf.Clamp((int)(v * totalRows), 0, totalRows - 1);

        largeHexTile = LargeHexTile.FromOffsetCoordinates(
            hexX, hexY,
            Dimensions.CurrentDimensionId
        );
        
        return true;
    }

    public static LargeHexTile GetLargeHexTileFromT(float xT, float yT, int worldSize)
    {
        var largeHexX = (int)Mathf.Lerp(0, worldSize * TerrainChunkState.Width, xT);
        var largeHexY = (int)Mathf.Lerp(0, worldSize * TerrainChunkState.Height, yT);
        var largeHexTile = LargeHexTile.FromOffsetCoordinates(largeHexX, largeHexY, Dimensions.CurrentDimensionId);
        return largeHexTile;
    }

    public static Vector2 GetPixelPositionForLargeHexTile(LargeHexTile largeHexTile, float hexSize, int imageSize)
    {
        var coords = largeHexTile.ToOffsetCoordinates();

        return GetPixelPositionForOffsetCoordinates(coords, hexSize, imageSize);
    }

    public static Vector2 GetPixelPositionForOffsetCoordinates(OffsetCoordinates coords, float hexSize, int imageSize)
    {
        var pixelX = hexSize * coords.X;
        var pixelY = hexSize * coords.Z * .866f;

        if (coords.Z % 2 == 1)
        {
            pixelX += hexSize * 0.5f;
        }

        pixelY = imageSize - pixelY;

        // Logger.Info($"Hex ({coords.X},{coords.Z}) -> Pixel: ({pixelX}, {pixelY})");

        return new Vector2(pixelX, pixelY);
    }
    
    public static OffsetCoordinates GetOffsetCoordinatesForPixelPosition(Vector2 pixelPos, float hexSize, int imageSize)
    {
        // undo the vertical flip
        var yUnflipped = imageSize - pixelPos.y;
        // each row is hexSize * 0.866 (√3/2) high
        var rowHeight = hexSize * 0.866f;
        // compute a floating‐point Z, then round to nearest row
        var z = (int)Math.Round(yUnflipped / rowHeight);

        // odd‐row X’s are shifted right by half a hex
        var xOffset = (z % 2 == 1) ? hexSize * 0.5f : 0f;
        // undo that shift
        var xUnshifted = pixelPos.x - xOffset;
        // compute a floating‐point X, then round to nearest column
        var x = (int)Math.Round(xUnshifted / hexSize);

        return new OffsetCoordinates { X = x, Z = z };
    }

    public static List<Vector2> GetPointsAlongAreaPerimeter(List<LargeHexTile> hull, int pointsCountMin, int pointsCountMax,
        float pointCountAreaMultiplier, float hexSize, int imageSize)
    {
        var hullPoints = hull.Select(a => GetPixelPositionForLargeHexTile(a, hexSize, imageSize))
                             .ToList();
        if (hullPoints.Count < 2)
            return [];

        var minX = hullPoints.Min(p => p.x);
        var maxX = hullPoints.Max(p => p.x);
        var minY = hullPoints.Min(p => p.y);
        var maxY = hullPoints.Max(p => p.y);

        var boundaryPoints = (new Vector2(minX, minY), new Vector2(maxX, maxY));
        return GetPointsAlongAreaPerimeter(hullPoints, boundaryPoints, pointsCountMin, pointsCountMax, pointCountAreaMultiplier);
    }

    public static List<Vector2> GetPointsAlongAreaPerimeter(
        List<Vector2> hullPoints,
        (Vector2 min, Vector2 max) boundaryPoints,
        int pointsCountMin,
        int pointsCountMax,
        float pointCountAreaMultiplier)
    {
        if (hullPoints.Count < 2)
            return [];

        // Compute bounding box area and determine the number of points dynamically
        var width = Math.Abs(boundaryPoints.max.x - boundaryPoints.min.x);
        var height = Math.Abs(boundaryPoints.max.y - boundaryPoints.min.y);
        var area = width * height;

        var pointsCount =
            Math.Max(pointsCountMin, Math.Max(1, (int)(area * pointCountAreaMultiplier))); // Ensure at least 1 point

        //limit max point count
        pointsCount = Math.Min(pointsCount, pointsCountMax);
        
        // Compute total perimeter length and segment distances in a single pass
        var distances = new double[hullPoints.Count];
        var totalLength = 0d;

        for (var i = 0; i < hullPoints.Count; i++)
        {
            var nextIndex = (i + 1) % hullPoints.Count;
            var segmentLength = Vector2.Distance(hullPoints[i], hullPoints[nextIndex]);
            distances[i] = segmentLength;
            totalLength += segmentLength;
        }

        var step = totalLength / pointsCount; // Distance between interpolated points
        var traversed = 0d;
        var next = step / 2;

        var interpolatedPoints = new List<Vector2>();

        for (var i = 0; i < hullPoints.Count; i++)
        {
            var nextIndex = (i + 1) % hullPoints.Count;
            var a = hullPoints[i];
            var b = hullPoints[nextIndex];
            var segmentLength = distances[i];

            while (next < traversed + segmentLength)
            {
                var pct = (next - traversed) / segmentLength;
                var interpolated = new Vector2(
                    a.x + (b.x - a.x) * (float)pct,
                    a.y + (b.y - a.y) * (float)pct
                );

                interpolatedPoints.Add(interpolated);
                next += step;
            }

            traversed += segmentLength;
        }

        return interpolatedPoints;
    }
    
    /// <summary>
    /// Walks chunkWidthMegaHex steps in each of the six hex directions,
    /// yielding exactly the six true mega-neighbors.
    /// </summary>
    public static IEnumerable<LargeHexTile> MegaNeighbors(
        this LargeHexTile center,
        int chunkWidthMegaHex
    )
    {
        // For each of the six hex directions
        foreach (var dir in HexDirectionExtensions.All)
        {
            var cursor = center;
            // walk exactly chunkWidthMegaHex large-hex steps
            for (int i = 0; i < chunkWidthMegaHex; i++)
                cursor = cursor.Neighbor(dir);
            yield return cursor;
        }
    }
}