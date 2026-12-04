using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

public static class HexTerrainUtil
{
    const float Sqrt3over2 = 0.866025404f;

    const float l = HexMetrics.TerrainInnerRadius * (1 - HexMetrics.SolidFactor);
    const float h = l * 2 * Sqrt3over2;

    private static Vector3 v11 = new Vector3(-l, 0, h);
    private static Vector3 v12 = new Vector3(l, 0, h);

    private static Vector3 v21 = v12;
    private static Vector3 v22 = new Vector3(2 * l, 0, 0);

    private static Vector3 v31 = v22;
    private static Vector3 v32 = new Vector3(l, 0, -h);

    private static Vector3 v41 = v32;
    private static Vector3 v42 = new Vector3(-l, 0, -h);

    private static Vector3 v51 = v42;
    private static Vector3 v52 = new Vector3(-2 * l, 0, 0);

    private static Vector3 v61 = v52;
    private static Vector3 v62 = v11;

    private static Vector3[] FrameVertices = new Vector3[] {
        HexMetrics.InnerTerrainCorners[0] + v11,
        HexMetrics.InnerTerrainCorners[0] + v12,
        HexMetrics.InnerTerrainCorners[1] + v21,
        HexMetrics.InnerTerrainCorners[1] + v22,
        HexMetrics.InnerTerrainCorners[2] + v31,
        HexMetrics.InnerTerrainCorners[2] + v32,
        HexMetrics.InnerTerrainCorners[3] + v41,
        HexMetrics.InnerTerrainCorners[3] + v42,
        HexMetrics.InnerTerrainCorners[4] + v51,
        HexMetrics.InnerTerrainCorners[4] + v52,
        HexMetrics.InnerTerrainCorners[5] + v61,
        HexMetrics.InnerTerrainCorners[5] + v62
    };

    private static LargeHexTile PositionToCoordinates(Vector3 position, float scale)
    {
        float x = position.x / (HexMetrics.TerrainInnerRadius * scale * 2);
        float y = -x;
        float offset = position.z / (HexMetrics.TerrainOuterRadius * scale * 3);
        x -= offset;
        y -= offset;
        int iX = Mathf.RoundToInt(x);
        int iY = Mathf.RoundToInt(y);
        int iZ = Mathf.RoundToInt(-x - y);

        if (iX + iY + iZ != 0)
        {
            float dX = Mathf.Abs(x - iX);
            float dY = Mathf.Abs(y - iY);
            float dZ = Mathf.Abs(-x - y - iZ);

            if (dX > dY && dX > dZ)
            {
                iX = -iY - iZ;
            }
            else if (dZ > dY)
            {
                iZ = -iX - iY;
            }
        }
        return LargeHexTile.FromOffsetCoordinates(iX, iZ, Dimensions.CurrentDimensionId);
    }

    private static bool PointIsOnFlatHex(Vector3 m)
    {
        var coordinates = LargeHexTile.FromPosition(m, Dimensions.CurrentDimensionId);
        var c1 = coordinates.ToCenterPosition();

        var v = m - c1;
        var c2 = PositionToCoordinates(v, HexMetrics.SolidFactor);
        return new Vector2(c2.Coordinates.X, c2.Coordinates.Y).magnitude < 0.1;
    }

    private static bool pointIsInTri(Vector3 p, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float dX = p.x - p2.x;
        float dY = p.z - p2.z;
        float dX21 = p2.x - p1.x;
        float dY12 = p1.z - p2.z;
        float d = dY12 * (p0.x - p2.x) + dX21 * (p0.z - p2.z);
        float s = dY12 * dX + dX21 * dY;
        float t = (p2.z - p0.z) * dX + (p0.x - p2.x) * dY;
        if (d < 0) return s <= 0 && t <= 0 && s + t >= d;
        return s >= 0 && t >= 0 && s + t <= d;
    }

    private static float BarycentricInterpolation(Vector3 pt, Vector3 v1, Vector3 v2, Vector3 v3)
    {
        float w1 = ((v2.y - v3.y) * (pt.x - v3.x) + (v3.x - v2.x) * (pt.z - v3.y)) / ((v2.y - v3.y) * (v1.x - v3.x) + (v3.x - v2.x) * (v1.y - v3.y));
        float w2 = ((v3.y - v1.y) * (pt.x - v3.x) + (v1.x - v3.x) * (pt.z - v3.y)) / ((v2.y - v3.y) * (v1.x - v3.x) + (v3.x - v2.x) * (v1.y - v3.y));
        float w3 = 1 - w1 - w2;
        return w1 * v1.z + w2 * v2.z + w3 * v3.z;
    }

    private static int mod6(int x)
    {
        return ((x % 6) + 6) % 6;
    }
    private static float NormalizeAngleTo2Pi(float angle)
    {
        return angle + (angle < 0 ? 2 * Mathf.PI : 0);
    }

    public static float GetElevation(Vector3 position)
    {
        return GetElevation_Internal(position, (t) => TerrainChunks.GetElevation(t));
    }

    public static float GetWaterLevel(Vector2 position)
    {
        return GetElevation_Internal(position.xyz(0), TerrainChunks.GetWaterLevel);
    }

    public static float GetElevationOrWaterLevel(Vector3 position)
    {
        return GetElevation_Internal(position, (t) => Mathf.Max(TerrainChunks.GetWaterLevel(t), TerrainChunks.GetElevation(t)));
    }

    public static float GetPlayerSurfaceElevation(Vector2 position)
    {
        return GetElevation_Internal(position.xyz(0), TerrainChunks.PlayerSurfaceElevation);
    }

    internal static float GetElevation_Internal(Vector3 position, System.Func<LargeHexTile, float> getElevation)
    {
        var largeHexTile = LargeHexTile.FromPosition(position, Dimensions.CurrentDimensionId);
        var tileElevation = getElevation(largeHexTile);

        if (PointIsOnFlatHex(position))
        {
            // point is inside the hexagonal are that is always flat
            return tileElevation;
        }
        else
        {
            var center = largeHexTile.ToCenterPosition();
            var v = position - center;

            int idx = 0;
            float minDistance = 1000;
            for (int i = 0; i != 6; ++i)
            {
                float len = (HexMetrics.InnerTerrainCorners[i] - v).magnitude;
                if (len < minDistance)
                {
                    minDistance = len;
                    idx = i;
                }
            }

            if (pointIsInTri(v, HexMetrics.InnerTerrainCorners[idx], FrameVertices[idx * 2], FrameVertices[idx * 2 + 1]))
            {
                // point is inside one of the 6 triangles that connect a hexagon to two neighbors
                var neighbor1 = largeHexTile.Neighbor(HexDirectionExtensions.Flat[mod6(idx - 1)]);
                var neighbor2 = largeHexTile.Neighbor(HexDirectionExtensions.Flat[idx]);
                var h1 = tileElevation;
                var h2 = getElevation(neighbor1);
                var h3 = getElevation(neighbor2);
                var v1 = new Vector3(HexMetrics.InnerTerrainCorners[idx].x, HexMetrics.InnerTerrainCorners[idx].z, h1);
                var v2 = new Vector3(FrameVertices[idx * 2].x, FrameVertices[idx * 2].z, h2);
                var v3 = new Vector3(FrameVertices[idx * 2 + 1].x, FrameVertices[idx * 2 + 1].z, h3);
                return BarycentricInterpolation(v, v1, v2, v3);
            }
            else
            {
                // point is inside one of the 6 rectangles that connect a hexagon to one neighbor
                float angle = NormalizeAngleTo2Pi(Mathf.Atan2(v.x, v.z));

                var neighborDirection = Mathf.FloorToInt(angle / (Mathf.PI / 3));
                var neighborCoordinates = largeHexTile.Neighbor(HexDirectionExtensions.Flat[neighborDirection]);

                var h1 = tileElevation;
                var h2 = getElevation(neighborCoordinates);

                var neighborCenter = neighborCoordinates.ToCenterPosition();
                float proj = Vector3.Dot(v, (neighborCenter - center).normalized);

                float t = (proj - HexMetrics.TerrainInnerRadius * HexMetrics.SolidFactor) / (HexMetrics.TerrainInnerRadius * (1 - HexMetrics.SolidFactor) * 2);
                return Mathf.Lerp(h1, h2, t);
            }
        }
    }

    struct Segment
    {
        public Vector2 Start;
        public Vector2 End;
    };

    private static Segment GetSmallHexTileSide(SmallHexTile tile, int directionIndex)
    {
        var center = tile.ToCenterPosition();
        return new Segment
        {
            Start = (center + HexMetrics.SmallHexTileCorners[directionIndex]).Flatten(),
            End = (center + HexMetrics.SmallHexTileCorners[(directionIndex + 1) % 6]).Flatten()
        };
    }

    private static Segment GetLargeHexTileSide(LargeHexTile tile, int directionIndex)
    {
        var center = tile.ToCenterPosition();
        return new Segment
        {
            Start = (center + HexMetrics.LargeHexTileCorners[directionIndex]).Flatten(),
            End = (center + HexMetrics.LargeHexTileCorners[(directionIndex + 1) % 6]).Flatten()
        };
    }

    private static (Segment, Segment) GetSmallHexTileSpokes(SmallHexTile tile, int directionIndex)
    {
        var center = tile.ToCenterPosition();
        var direction = HexDirectionExtensions.Flat[directionIndex];
        var spokeA = new Segment
        {
            Start = (center + HexMetrics.SmallHexTileCorners[directionIndex]).Flatten(),
            End = (tile.Neighbor(direction).ToCenterPosition() + HexMetrics.SmallHexTileCorners[(directionIndex + 5) % 6]).Flatten()
        };
        var spokeB = new Segment
        {
            Start = (center + HexMetrics.SmallHexTileCorners[(directionIndex + 1) % 6]).Flatten(),
            End = (tile.Neighbor(direction).ToCenterPosition() + HexMetrics.SmallHexTileCorners[(directionIndex + 2) % 6]).Flatten()
        };

        return (spokeA, spokeB);
    }

    private static (Segment, Segment) GetLargeHexTileSpokes(LargeHexTile tile, int directionIndex)
    {
        var center = tile.ToCenterPosition();
        var direction = HexDirectionExtensions.Flat[directionIndex];
        var spokeA = new Segment
        {
            Start = (center + HexMetrics.LargeHexTileCorners[directionIndex]).Flatten(),
            End = (tile.Neighbor(direction).ToCenterPosition() + HexMetrics.LargeHexTileCorners[(directionIndex + 5) % 6]).Flatten()
        };
        var spokeB = new Segment
        {
            Start = (center + HexMetrics.LargeHexTileCorners[(directionIndex + 1) % 6]).Flatten(),
            End = (tile.Neighbor(direction).ToCenterPosition() + HexMetrics.LargeHexTileCorners[(directionIndex + 2) % 6]).Flatten()
        };

        return (spokeA, spokeB);
    }

    public static IEnumerable<(SmallHexTile, Vector3)> GetIntersectingSmallHexTiles((Vector3 p0, Vector3 p1) segment)
    {
        var p0HexTile = SmallHexTile.FromPosition(segment.p0, Dimensions.CurrentDimensionId);
        var s = new Segment
        {
            Start = segment.p0.Flatten(),
            End = segment.p1.Flatten()
        };

        for (var i = 0; i < 6; i++)
        {
            var direction = HexDirectionExtensions.Flat[i];
            var side = GetSmallHexTileSide(p0HexTile, i);
            Vector3 intersectionPoint;
            if (GetIntersectionPoint(s, side, out intersectionPoint))
            {
                intersectionPoint.y = segment.p0.y;
                yield return (p0HexTile.Neighbor(direction), intersectionPoint);

                var spokes = GetSmallHexTileSpokes(p0HexTile, i);
                if (GetIntersectionPoint(s, spokes.Item1, out intersectionPoint))
                {
                    intersectionPoint.y = segment.p1.y;
                    yield return (p0HexTile.Neighbor(direction.PreviousFlat()), intersectionPoint);
                }
                else if (GetIntersectionPoint(s, spokes.Item2, out intersectionPoint))
                {
                    intersectionPoint.y = segment.p1.y;
                    yield return (p0HexTile.Neighbor(direction.NextFlat()), intersectionPoint);
                }
            }
        }
    }

    public static IEnumerable<(LargeHexTile, Vector3)> GetIntersectingLargeHexTiles((Vector3 p0, Vector3 p1) segment)
    {
        var p0HexTile = LargeHexTile.FromPosition(segment.p0, Dimensions.CurrentDimensionId);
        var s = new Segment
        {
            Start = segment.p0.Flatten(),
            End = segment.p1.Flatten()
        };

        for (var i = 0; i < 6; i++)
        {
            var direction = HexDirectionExtensions.Flat[i];
            var side = GetLargeHexTileSide(p0HexTile, i);
            Vector3 intersectionPoint;
            if (GetIntersectionPoint(s, side, out intersectionPoint))
            {
                intersectionPoint.y = segment.p0.y;
                yield return (p0HexTile.Neighbor(direction), intersectionPoint);

                var spokes = GetLargeHexTileSpokes(p0HexTile, i);
                if (GetIntersectionPoint(s, spokes.Item1, out intersectionPoint))
                {
                    intersectionPoint.y = segment.p1.y;
                    yield return (p0HexTile.Neighbor(direction.PreviousFlat()), intersectionPoint);
                }
                else if (GetIntersectionPoint(s, spokes.Item2, out intersectionPoint))
                {
                    intersectionPoint.y = segment.p1.y;
                    yield return (p0HexTile.Neighbor(direction.NextFlat()), intersectionPoint);
                }
            }
        }
    }

    private static bool GetIntersectionPoint(Segment segment1, Segment segment2, out Vector3 intersection)
    {
        var s1_x = segment1.End.x - segment1.Start.x;
        var s1_y = segment1.End.y - segment1.Start.y;
        var s2_x = segment2.End.x - segment2.Start.x;
        var s2_y = segment2.End.y - segment2.Start.y;

        var s = (-s1_y * (segment1.Start.x - segment2.Start.x) + s1_x * (segment1.Start.y - segment2.Start.y)) / (-s2_x * s1_y + s1_x * s2_y);
        var t = (s2_x * (segment1.Start.y - segment2.Start.y) - s2_y * (segment1.Start.x - segment2.Start.x)) / (-s2_x * s1_y + s1_x * s2_y);

        if (s >= 0 && s <= 1 && t >= 0 && t <= 1)
        {
            // Intersection found
            intersection = new Vector3(segment1.Start.x + (t * s1_x), 0, segment1.Start.y + (t * s1_y));
            return true;
        }

        intersection = Vector3.zero;
        return false;
    }
}