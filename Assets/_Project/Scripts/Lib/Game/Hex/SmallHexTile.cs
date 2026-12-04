using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft
{
    public struct SmallHexTile : IComparable<SmallHexTile>, IEquatable<SmallHexTile>, IConvertableToWorldPosition
    {
        public HexCoordinates Coordinates;

        public LargeHexTile ParentLargeTile
        {
            get
            {
                //return new LargeHexTile(Coordinates.Scale(1 / 3f));

                int scaleCoord3(int v)
                {
                    //Produces same result as `(int)Mathf.RoundToInt(X / 3f)`, but without floating point operations
                    var sig = (v >> 31) | 1; //-1 for negative numbers, 1 otherwise
                    return (v + sig) / 3;
                }
                var c = Coordinates;
                int x = scaleCoord3(c.X);
                int z = scaleCoord3(c.Z);
                return new LargeHexTile(x, z, c.Dimension);
            }
        }

        public ChunkCoordinates ChunkCoordinates => ChunkCoordinates.FromLargeHexTile(ParentLargeTile);
        public RegionCoordinates Region => ChunkCoordinates.Region;

        public uint Dimension => Coordinates.Dimension;
        public bool IsCorner => Coordinates.IsCorner();

        public IEnumerable<SmallHexTile> ImmediateNeighbors
        {
            get
            {
                foreach (var direction in HexDirectionExtensions.Flat)
                    yield return Neighbor(direction);
            }
        }

        public IEnumerable<(SmallHexTile Neighbor, HexDirection Direction)> ImmediateNeighborsWithDirection
        {
            get
            {
                foreach (var direction in HexDirectionExtensions.Flat)
                    yield return (Neighbor(direction), direction);
            }
        }



        public SmallHexTile(HexCoordinates coord)
        {
            Coordinates = coord;
        }

        public SmallHexTile(OffsetCoordinates coord)
        {
            Coordinates = (HexCoordinates)coord;
        }

        public SmallHexTile(int x, int z, uint dimension)
        {
            Coordinates = new HexCoordinates(x, z, dimension);
        }

        public static SmallHexTile operator +(SmallHexTile a, SmallHexTile b) => new SmallHexTile(a.Coordinates + b.Coordinates);

        public static SmallHexTile operator -(SmallHexTile a, SmallHexTile b) => new SmallHexTile(a.Coordinates - b.Coordinates);

        public static bool operator ==(SmallHexTile a, SmallHexTile b) => a.Coordinates == b.Coordinates;

        public static bool operator !=(SmallHexTile a, SmallHexTile b) => a.Coordinates != b.Coordinates;

        public static explicit operator SmallHexTile(HexCoordinates coord)
        {
            return new SmallHexTile(coord);
        }

        public override bool Equals(object obj)
        {
            return obj is SmallHexTile c && c.Coordinates == Coordinates;
        }

        public override int GetHashCode() => Coordinates.GetHashCode();

        public long GetLongHashCode() => Coordinates.GetLongHashCode();

        public static SmallHexTile FromHashCode(long hashcode) => new SmallHexTile(HexCoordinates.FromHashCode(hashcode));
        public static SmallHexTile FromHashCode(long hashcode, uint dimension) => new SmallHexTile(HexCoordinates.FromHashCode(hashcode, dimension));

        public int CompareTo(SmallHexTile other) => Coordinates.CompareTo(other.Coordinates);

        public bool Equals(SmallHexTile other)
        {
            return Coordinates == other.Coordinates;
        }

        public static IEnumerable<SmallHexTile> CoordinatesInRadius(SmallHexTile center, int radius)
        {
            foreach (var coord in HexCoordinates.CoordinatesInRadius(center.Coordinates, radius))
            {
                yield return (SmallHexTile)coord;
            }
        }

        public Vector3 ToCenterPosition(bool addFloatingOriginOffset = true) => Coordinates.ToCenterPosition(addFloatingOriginOffset: addFloatingOriginOffset);

        public Vector2 ToCenterPositionVector2()
        {
            var iX = Coordinates.X;
            var iZ = Coordinates.Z;

            var x = 2f * iX * HexMetrics.InnerRadius + iZ * HexMetrics.InnerRadius;
            var z = 1.5f * iZ * HexMetrics.OuterRadius;

            x += FloatingOriginManager.Offset.Data.x;
            z += FloatingOriginManager.Offset.Data.z;

            return new Vector2(x, z);
        }

        public Vector2 ToCenterPositionVector2NoOriginOffset()
        {
            var iX = Coordinates.X;
            var iZ = Coordinates.Z;

            var x = 2f * iX * HexMetrics.InnerRadius + iZ * HexMetrics.InnerRadius;
            var z = 1.5f * iZ * HexMetrics.OuterRadius;

            return new Vector2(x, z);
        }

        Vector3 IConvertableToWorldPosition.ToWorldPosition() => TerrainChunks.Position(this);
        Vector2 IConvertableToWorldPosition.ToWorldPosition2() => ToCenterPositionVector2();

        public Vector3 ToCenterPosition(float elevation, bool addFloatingOriginOffset = true) => Coordinates.ToCenterPosition(elevation: elevation, addFloatingOriginOffset: addFloatingOriginOffset);

        public static SmallHexTile FromPosition(Vector3 position, uint dimension) => (SmallHexTile)HexCoordinates.FromPosition(position, dimension, false);

        public static SmallHexTile FromPosition(Vector2 position, uint dimension) => (SmallHexTile)HexCoordinates.FromPosition(position.x, position.y, dimension, false);

        public static SmallHexTile FromOffsetCoordinates(OffsetCoordinates oc) => (SmallHexTile)HexCoordinates.FromOffsetCoordinates(oc);

        public static SmallHexTile FromOffsetCoordinates(int x, int z, uint dimension) => (SmallHexTile)HexCoordinates.FromOffsetCoordinates(x, z, dimension);

        public OffsetCoordinates ToOffsetCoordinates() => Coordinates.ToOffsetCoordinates();
        public bool IsCenter() => Coordinates.IsCenter();
        public SmallHexTile ToLargeTileCenter() => ParentLargeTile.CenterTile;



        public int DistanceTo(SmallHexTile other) => Coordinates.DistanceTo(other.Coordinates);

        public int DistanceTo(List<(SmallHexTile, FootprintType)> footprint)
        {
            var min = int.MaxValue;
            for (int i = 0, n = footprint.Count; i < n; i++)
            {
                var distance = DistanceTo(footprint[i].Item1);
                if (distance < min)
                {
                    min = distance;
                }
            }

            return min;
        }

        public SmallHexTile Neighbor(HexDirection direction) => new SmallHexTile(Coordinates.Neighbor(direction));

        public SmallHexTile Neighbor(HexDirection direction, int steps) => new SmallHexTile(Coordinates.Neighbor(direction, steps));

        public HexDirection? DirectionOfNeighbor(SmallHexTile neighbor) => Coordinates.DirectionOfNeighbor(neighbor.Coordinates);
        public HexDirection? DirectionOfImmediateNeighbor(SmallHexTile neighbor) => Coordinates.DirectionOfImmediateNeighbor(neighbor.Coordinates);
        public bool TryGetDirectionOfImmediateNeighbor(SmallHexTile neighbor, out HexDirection direction) => Coordinates.TryGetDirectionOfImmediateNeighbor(neighbor.Coordinates, out direction);
        public SmallHexTile RotateAround(SmallHexTile center, int steps) => (SmallHexTile)Coordinates.RotateAround(center.Coordinates, steps);

        public (LargeHexTile, LargeHexTile, LargeHexTile) TerrainCoordinates()
        {
            var (a, b, c) = Coordinates.TerrainCoordinates();
            return (new LargeHexTile(a), new LargeHexTile(b), new LargeHexTile(c));
        }

        public ((short elevation, short waterLevel), (short elevation, short waterLevel), (short elevation, short waterLevel)) TerrainElevationAndWaterLevel()
        {
            var (a, b, c) = TerrainCoordinates();
            var c1 = a.ChunkCoordinates;
            var c2 = b.ChunkCoordinates;
            var c3 = c.ChunkCoordinates;
            if (c1 == c2 & c2 == c3)
            {
                var chunk = TerrainChunks.GetTerrainChunk(c1);
                return (chunk.GetElevationAndWaterLevel(a), chunk.GetElevationAndWaterLevel(b), chunk.GetElevationAndWaterLevel(c));
            }
            else
            {
                return (TerrainChunks.GetElevationAndWaterLevelShort(a), TerrainChunks.GetElevationAndWaterLevelShort(b), TerrainChunks.GetElevationAndWaterLevelShort(c));
            }
        }

        public int GetWaterDepth()
        {
            // Return the lowest water depth from all 3 possible large tiles (if a corner tile)
            var allLevels = TerrainElevationAndWaterLevel();
            var lowestDepth = Mathf.Clamp(Mathf.Min(allLevels.Item1.waterLevel - allLevels.Item1.elevation, allLevels.Item2.waterLevel - allLevels.Item2.elevation), 0, allLevels.Item3.waterLevel - allLevels.Item3.elevation);
            return lowestDepth;

        }

        public bool IsSlantedCorner()
        {
            if (IsCorner)
            {
                var terrainCoordinates = TerrainCoordinates();
                TerrainChunks.TryGetElevation(terrainCoordinates.Item1, out int elevation1);
                TerrainChunks.TryGetElevation(terrainCoordinates.Item2, out int elevation2);
                TerrainChunks.TryGetElevation(terrainCoordinates.Item3, out int elevation3);
                return elevation1 != elevation2 || elevation1 != elevation3;
            }

            return false;
        }



        public static void FloodFillWithinPerimiter(List<SmallHexTile> perimiter, SmallHexTile tileInsidePerimiter, int? maxNodes = null)
        {
            if (perimiter.Contains(tileInsidePerimiter))
            {
                return;
            }

            Queue<SmallHexTile> open = new Queue<SmallHexTile>(128);
            open.Enqueue(tileInsidePerimiter);
            int limit = maxNodes ?? 50000;
            while (open.Count > 0)
            {
                var cur = open.Dequeue();
                perimiter.Add(cur);
                foreach (var n in cur.ImmediateNeighbors)
                {
                    if (!open.Contains(n) && !perimiter.Contains(n))
                    {
                        open.Enqueue(n);
                    }
                }
                if (--limit <= 0)
                {
                    throw new Exception("Flood fill has processed a lot of nodes and is likely stuck in an infinite loop. " +
                        "Make sure the perimiter list creates a closed shape and that provided tile lies inside the perimiter");
                }
            }
        }

        /// <summary>
        /// Fast, but not very precise
        /// </summary>
        public static bool SimpleRaycast(SmallHexTile start, SmallHexTile target, Func<SmallHexTile, bool> isValidTile)
        {
            //https://www.redblobgames.com/grids/hexagons/#line-drawing
            //Skips start and target tiles
            var pStart = start.ToCenterPositionVector2() + new Vector2(0.01f, 0.02f);
            var pEnd = target.ToCenterPositionVector2();
            int n = start.DistanceTo(target);
            for (int i = 1; i < n; i++)
            {
                var pCur = Vector2.Lerp(pStart, pEnd, (float)i / (n + 1));
                var cur = SmallHexTile.FromPosition(pCur, start.Dimension);
                if (!isValidTile(cur))
                {
                    return false;
                }
            }
            return true;
        }

        public override string ToString()
        {
            return $"SmallHexTile ({Coordinates.ToOffsetCoordinates().X}, {Coordinates.ToOffsetCoordinates().Z}, {Dimension})";
        }

    }
}