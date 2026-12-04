using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft
{
    public struct LargeHexTile : IComparable<LargeHexTile>, IEquatable<LargeHexTile>, IConvertableToWorldPosition
    {
        public HexCoordinates Coordinates;

        public SmallHexTile CenterTile
        {
            get
            {
                //return new SmallHexTile(Coordinates.Scale(3f));

                var c = Coordinates;
                int x = c.X * 3;
                int z = c.Z * 3;
                return new SmallHexTile(x, z, c.Dimension);
            }
        }

        public ChunkCoordinates ChunkCoordinates => ChunkCoordinates.FromLargeHexTile(this);
        public RegionCoordinates Region => ChunkCoordinates.Region;

        public uint Dimension => Coordinates.Dimension;

        public IEnumerable<LargeHexTile> ImmediateNeighbors
        {
            get
            {
                foreach (var direction in HexDirectionExtensions.Flat)
                    yield return Neighbor(direction);
            }
        }



        public LargeHexTile(HexCoordinates coord)
        {
            Coordinates = coord;
        }

        public LargeHexTile(OffsetCoordinates coord)
        {
            Coordinates = new HexCoordinates(coord);
        }

        public LargeHexTile(int x, int z, uint dimension)
        {
            Coordinates = new HexCoordinates(x, z, dimension);
        }

        public static LargeHexTile operator +(LargeHexTile a, LargeHexTile b) => new LargeHexTile(a.Coordinates + b.Coordinates);

        public static LargeHexTile operator -(LargeHexTile a, LargeHexTile b) => new LargeHexTile(a.Coordinates - b.Coordinates);

        public static bool operator ==(LargeHexTile a, LargeHexTile b) => a.Coordinates == b.Coordinates;

        public static bool operator !=(LargeHexTile a, LargeHexTile b) => a.Coordinates != b.Coordinates;

        public static explicit operator LargeHexTile(HexCoordinates coord)
        {
            return new LargeHexTile(coord);
        }

        public override bool Equals(object obj)
        {
            return obj is LargeHexTile c && c.Coordinates == Coordinates;
        }

        public override int GetHashCode() => Coordinates.GetHashCode();

        public long GetLongHashCode() => Coordinates.GetLongHashCode();

        public long GetLongHashCodeWithDimension() => (long)GetHashCode() | ((long)Dimension << 32);

        public static LargeHexTile FromHashCode(int hash, uint dimension) => (LargeHexTile)HexCoordinates.FromHashCode(hash, dimension);

        public int CompareTo(LargeHexTile other) => Coordinates.CompareTo(other.Coordinates);

        public bool Equals(LargeHexTile other)
        {
            return Coordinates == other.Coordinates;
        }

        public static LargeHexTile FromOffsetCoordinates(OffsetCoordinates oc) => (LargeHexTile)HexCoordinates.FromOffsetCoordinates(oc);

        public static LargeHexTile FromOffsetCoordinates(int x, int z, uint dimension) => (LargeHexTile)HexCoordinates.FromOffsetCoordinates(x, z, dimension);

        public static LargeHexTile FromPosition(Vector3 position, uint dimension) => (LargeHexTile)HexCoordinates.FromPosition(position, dimension, true);

        public static LargeHexTile FromPosition(Vector2 position, uint dimension) => (LargeHexTile)HexCoordinates.FromPosition(position.x, position.y, dimension, true);

        public OffsetCoordinates ToOffsetCoordinates() => Coordinates.ToOffsetCoordinates();

        public LargeHexTile ClampToRegion()
        {
            var offset = ToOffsetCoordinates();

            var min = TerrainChunks.GetMinLargeTileCoordsInRegion();
            var max = TerrainChunks.GetMaxLargeTileCoordsInRegion();
            offset.X = Mathf.Clamp(offset.X, min.X, max.X);
            offset.Z = Mathf.Clamp(offset.Z, min.Z, max.Z);

            return FromOffsetCoordinates(offset);
        }

        public Vector3 ToCenterPosition(float elevation = 0, bool addFloatingOriginOffset = true) => Coordinates.ToCenterPosition(true, elevation, addFloatingOriginOffset);

        public Vector2 ToCenterPosition2()
        {
            var iX = Coordinates.X;
            var iZ = Coordinates.Z;

            var x = 2f * iX * HexMetrics.TerrainInnerRadius + iZ * HexMetrics.TerrainInnerRadius;
            var z = 1.5f * iZ * HexMetrics.TerrainOuterRadius;

            x += FloatingOriginManager.Offset.Data.x;
            z += FloatingOriginManager.Offset.Data.z;

            return new Vector2(x, z);
        }

        public Vector2 ToCenterPosition2NoOriginOffset()
        {
            var iX = Coordinates.X;
            var iZ = Coordinates.Z;

            var x = 2f * iX * HexMetrics.TerrainInnerRadius + iZ * HexMetrics.TerrainInnerRadius;
            var z = 1.5f * iZ * HexMetrics.TerrainOuterRadius;

            return new Vector2(x, z);
        }

        Vector3 IConvertableToWorldPosition.ToWorldPosition() => TerrainChunks.Position(this);
        Vector2 IConvertableToWorldPosition.ToWorldPosition2() => ToCenterPosition2();

        public int DistanceTo(LargeHexTile other) => Coordinates.DistanceTo(other.Coordinates);

        public LargeHexTile Neighbor(HexDirection direction) => new LargeHexTile(Coordinates.Neighbor(direction));

        public HexDirection? DirectionOfNeighbor(LargeHexTile neighbor) => Coordinates.DirectionOfNeighbor(neighbor.Coordinates);

        public HexDirection? DirectionOfImmediateNeighbor(LargeHexTile neighbor) => Coordinates.DirectionOfImmediateNeighbor(neighbor.Coordinates);

        public bool TryGetDirectionOfImmediateNeighbor(LargeHexTile neighbor, out HexDirection direction) => Coordinates.TryGetDirectionOfImmediateNeighbor(neighbor.Coordinates, out direction);

        public LargeHexTile RotateAround(LargeHexTile center, int steps) => (LargeHexTile)Coordinates.RotateAround(center.Coordinates, steps);

        public IEnumerable<LargeHexTile> CoordinatesInRadius(int radius)
        {
            foreach (var coord in HexCoordinates.CoordinatesInRadius(Coordinates, radius))
            {
                yield return new LargeHexTile(coord);
            }
        }

        public IEnumerable<LargeHexTile> Ring(int radius)
        {
            foreach (var coord in HexCoordinates.Ring(Coordinates, radius))
            {
                yield return new LargeHexTile(coord);
            }
        }

        public static IEnumerable<LargeHexTile> CoordinatesInRadiusSubtract(LargeHexTile subtractFromCenter, int subtractFromRadius, LargeHexTile subtractwhatCenter, int subtractWhatRadius)
        {
            foreach (var coord in HexCoordinates.CoordinatesInRadiusSubtract(subtractFromCenter.Coordinates, subtractFromRadius, subtractwhatCenter.Coordinates, subtractWhatRadius))
            {
                yield return new LargeHexTile(coord);
            }
        }

        public static void FloodFillWithinPerimiter(List<LargeHexTile> perimiter, LargeHexTile tileInsidePerimiter)
        {
            if (perimiter.Contains(tileInsidePerimiter))
            {
                return;
            }

            Queue<LargeHexTile> open = new Queue<LargeHexTile>(128);
            open.Enqueue(tileInsidePerimiter);
            int limit = 5000;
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

        public override string ToString()
        {
            return $"LargeHexTile ({Coordinates.X}, {Coordinates.Z}, {Dimension})";
        }

    }
}