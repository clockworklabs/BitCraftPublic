using System.Runtime.CompilerServices;
using System;
using System.Collections.Generic;
using UnityEngine;
using HexGridUtil;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using System.Linq;

namespace BitCraft
{
    public struct ChunkCoordinates : IEquatable<ChunkCoordinates>
    {
        public short X, Z;
        public uint Dimension;

        public ulong ChunkIndex => TerrainChunkState.CalculateChunkIndex(this);

        public RegionCoordinates Region
        {
            get
            {
                var regionWidthChunks = SpacetimeService.conn.Db.WorldRegionState.Iter().FirstOrDefault()?.RegionWidthChunks ?? 1;
                var x = X / regionWidthChunks;
                var z = Z / regionWidthChunks;
                return new RegionCoordinates { X = (byte)x, Z = (byte)z };
            }
        }
        public byte RegionIndex => Region.ToRegionIndex();

        public ChunkCoordinates(short x, short z, uint dimension)
        {
            X = x;
            Z = z;
            Dimension = dimension;
        }

        public static ChunkCoordinates operator +(ChunkCoordinates a, ChunkCoordinates b)
        {
            return new ChunkCoordinates((short)(a.X + b.X), (short)(a.Z + b.Z), a.Dimension);
        }

        public static ChunkCoordinates operator -(ChunkCoordinates a, ChunkCoordinates b)
        {
            return new ChunkCoordinates((short)(a.X - b.X), (short)(a.Z - b.Z), a.Dimension);
        }

        public static bool operator ==(ChunkCoordinates a, ChunkCoordinates b)
        {
            return a.X == b.X && a.Z == b.Z && a.Dimension == b.Dimension;
        }

        public static bool operator !=(ChunkCoordinates a, ChunkCoordinates b)
        {
            return a.X != b.X || a.Z != b.Z || a.Dimension != b.Dimension;
        }

        public static implicit operator ChunkCoordinates(ChunkCoordinatesMessage coord)
        {
            return new ChunkCoordinates((short)coord.X, (short)coord.Z, coord.Dimension);
        }

        public static implicit operator ChunkCoordinatesMessage(ChunkCoordinates coord)
        {
            return new ChunkCoordinatesMessage()
            {
                X = coord.X,
                Z = coord.Z,
                Dimension = coord.Dimension
            };
        }

        public override string ToString()
        {
            return $"({X}, {Z}, {Dimension})";
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(ChunkCoordinates other)
        {
            return X == other.X && Z == other.Z && Dimension == other.Dimension;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CompareTo(ChunkCoordinates other)
        {
            var dimDiff = (int)Dimension - (int)other.Dimension;
            if (dimDiff != 0)
            {
                return dimDiff;
            }
            var xdiff = X - other.X;
            if (xdiff != 0)
            {
                return xdiff;
            }

            return Z - other.Z;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            // NOTE: Assumes max size of 2^16
            return (X & 0xFFFF) | ((Z & 0xFFFF) << 16);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long GetLongHashCode()
        {
            // NOTE: Assumes max size of 2^16
            return ((long)X & 0xFFFF) | (((long)Z & 0xFFFF) << 16) | (((long)Dimension & 0xFFFFFFFF) << 32);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ChunkCoordinates FromOffsetCoordinates(OffsetCoordinates offset)
        {
            return new ChunkCoordinates((short)(offset.X / TerrainChunkState.Width),
                                        (short)(offset.Z / TerrainChunkState.Height),
                                        offset.Dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LargeHexTile CenterLargeTile()
        {
            return LargeHexTile.FromOffsetCoordinates(X * TerrainChunkState.Width + TerrainChunkState.Width / 2, Z * TerrainChunkState.Height + TerrainChunkState.Height / 2, Dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ChunkCoordinates FromLargeHexTile(LargeHexTile coordinates)
        {
            return FromOffsetCoordinates(coordinates.Coordinates.ToOffsetCoordinates());
        }

        public static ChunkCoordinates FromChunkIndex(ulong index)
        {
            return TerrainChunkState.ChunkCoordinatesFromChunkIndex(index);
        }

        public override bool Equals(object obj)
        {
            return base.Equals(obj);
        }
    }

    [Serializable]
    public struct OffsetCoordinates : IEquatable<OffsetCoordinates>, IComparable<OffsetCoordinates>
    {
        public int X, Z;
        public uint Dimension;

        public OffsetCoordinates(int x, int z, uint dimension)
        {
            X = x;
            Z = z;
            Dimension = dimension;
        }

        public static OffsetCoordinates operator +(OffsetCoordinates a, OffsetCoordinates b)
        {
            return new OffsetCoordinates(a.X + b.X, a.Z + b.Z, a.Dimension);
        }

        public static OffsetCoordinates operator -(OffsetCoordinates a, OffsetCoordinates b)
        {
            return new OffsetCoordinates(a.X - b.X, a.Z - b.Z, a.Dimension);
        }

        public static OffsetCoordinates operator *(OffsetCoordinates a, int b)
        {
            return new OffsetCoordinates(a.X * b, a.Z * b, a.Dimension);
        }

        public static OffsetCoordinates operator /(OffsetCoordinates a, int b)
        {
            return new OffsetCoordinates(a.X / b, a.Z / b, a.Dimension);
        }

        public override string ToString()
        {
            return $"({X}, {Z}, {Dimension})";
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(OffsetCoordinates other)
        {
            return X == other.X && Z == other.Z;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CompareTo(OffsetCoordinates other)
        {
            var xdiff = X - other.X;
            if (xdiff != 0)
            {
                return xdiff;
            }

            return Z - other.Z;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static OffsetCoordinates FromHashCode(long hashCode)
        {
            return new OffsetCoordinates((int)(hashCode & 0xFFFFFFFF), (int)((hashCode >> 32) & 0xFFFFFFFF), Dimensions.CurrentDimensionId);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static OffsetCoordinates FromHashCode(long hashCode, uint dimension)
        {
            return new OffsetCoordinates((int)(hashCode & 0xFFFFFFFF), (int)((hashCode >> 32) & 0xFFFFFFFF), dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static OffsetCoordinates FromHashCode(int hashCode, uint dimension)
        {
            return new OffsetCoordinates(hashCode & 0xFFFF, (hashCode >> 16) & 0xFFFF, dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            // NOTE: Assumes max size of 2^16
            return (X & 0xFFFF) | ((Z & 0xFFFF) << 16);
        }

        public long GetLongHashCode()
        {
            return (X & 0xFFFFFFFF) | ((Z & 0xFFFFFFFF) << 32);
        }
    }

    [Serializable]
    public struct HexCoordinates : IEquatable<HexCoordinates>, IComparable<HexCoordinates>
    {
        // Store HexCoordinates into offset coordinates which fit neatly into shorts for
        // rectangular shaped worlds.
        [SerializeField]
        private OffsetCoordinates _offset;

        public int X
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                return _offset.X - _offset.Z / 2;
            }
        }

        public int Y
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return -X - Z; }
        }

        public int Z
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return _offset.Z; }
        }

        public uint Dimension
        {
            get => _offset.Dimension;
            set => _offset.Dimension = value;
        }

        public IEnumerable<HexCoordinates> ImmediateNeighbors
        {
            get
            {
                foreach (var direction in HexDirectionExtensions.Flat)
                    yield return Neighbor(direction);
            }
        }

        public HexCoordinates(int x, int z, uint dimension)
        {
            _offset = new OffsetCoordinates(x + z / 2, z, dimension);
        }

        public HexCoordinates(OffsetCoordinates offset)
        {
            _offset = offset;
        }

        public bool Equals(HexCoordinates other)
        {
            return X == other.X && Z == other.Z;
        }

        public int CompareTo(HexCoordinates other)
        {
            var xdiff = X - other.X;
            if (xdiff != 0)
            {
                return xdiff;
            }

            return Z - other.Z;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            return _offset.GetHashCode();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long GetLongHashCode()
        {
            return _offset.GetLongHashCode();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates FromHashCode(long hashcode)
        {
            var offset = OffsetCoordinates.FromHashCode(hashcode);
            return FromOffsetCoordinates(offset.X, offset.Z, Dimensions.CurrentDimensionId);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates FromHashCode(long hashcode, uint dimension)
        {
            var offset = OffsetCoordinates.FromHashCode(hashcode, dimension);
            return FromOffsetCoordinates(offset);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates FromHashCode(int hashcode, uint dimension)
        {
            var offset = OffsetCoordinates.FromHashCode(hashcode, dimension);
            return FromOffsetCoordinates(offset);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public HexCoordinates Scale(float scale)
        {
            return new HexCoordinates((short)Mathf.RoundToInt(X * scale), (short)Mathf.RoundToInt(Z * scale), Dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public HexCoordinates ToCenter()
        {
            return Scale(1 / 3f).Scale(3f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsCenter()
        {
            return X % 3 == 0 && Z % 3 == 0;
        }

        public bool IsCorner()
        {
            int x = X % 3;
            x = (x + 3) % 3; //This handles negative numbers without branching
            int z = Z % 3;
            z = (z + 3) % 3; //This handles negative numbers without branching
            return x == z & x != 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates FromOffsetCoordinates(int x, int z, uint dimension)
        {
            return FromOffsetCoordinates(new OffsetCoordinates(x, z, dimension));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates FromFootprintCoordinates(Vector2Int data)
        {
            return new HexCoordinates(data.x, data.y, 0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates FromHexCoordinateData(Vector2Int data)
        {
            return new HexCoordinates(data.x, data.y, 0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates FromHexCoordinateData(XZ data)
        {
            return new HexCoordinates(data.x, data.z, 0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates FromOffsetCoordinates(OffsetCoordinates coord)
        {
            return new HexCoordinates(coord);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public OffsetCoordinates ToOffsetCoordinates()
        {
            return _offset;
        }

        public override string ToString()
        {
            return $"({X}, {Z}, {Dimension})";
        }

        public string ToStringOnSeparateLines()
        {
            return X + "\n" + Y + "\n" + Z;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 ToCenterPosition(bool terrain = false, float elevation = 0, bool addFloatingOriginOffset = true)
        {
            var iX = X;
            var iZ = Z;

            var innerRadius = terrain ? HexMetrics.TerrainInnerRadius : HexMetrics.InnerRadius;
            var outerRadius = terrain ? HexMetrics.TerrainOuterRadius : HexMetrics.OuterRadius;

            var x = 2f * iX * innerRadius + iZ * innerRadius;
            var y = elevation;
            var z = 1.5f * iZ * outerRadius;

            if (addFloatingOriginOffset)
            {
                x += FloatingOriginManager.Offset.Data.x;
                z += FloatingOriginManager.Offset.Data.z;
            }

            return new Vector3(x, y, z);
        }

        public HexDirection DirectionOfPoint(Vector3 point, bool mini = false)
        {
            return HexDirectionExtensions.DirectionOfPoint(ToCenterPosition(mini), point);
        }

        public static HexCoordinates FromPosition(Vector3 position, uint dimension, bool terrain = false)
        {
            return FromPosition(position.x, position.z, dimension, terrain);
        }

        public static HexCoordinates FromPosition(float positionX, float positionZ, uint dimension, bool terrain = false)
        {
            positionX -= FloatingOriginManager.Offset.Data.x;
            positionZ -= FloatingOriginManager.Offset.Data.z;

            var innerRadius = terrain ? HexMetrics.TerrainInnerRadius : HexMetrics.InnerRadius;
            var outerRadius = terrain ? HexMetrics.TerrainOuterRadius : HexMetrics.OuterRadius;

            var x = positionX / (innerRadius * 2f);
            var y = -x;
            var offset = positionZ / (outerRadius * 3f);
            x -= offset;
            y -= offset;
            var iX = Mathf.RoundToInt(x);
            var iY = Mathf.RoundToInt(y);
            var iZ = Mathf.RoundToInt(-x - y);

            if (iX + iY + iZ != 0)
            {
                var dX = Mathf.Abs(x - iX);
                var dY = Mathf.Abs(y - iY);
                var dZ = Mathf.Abs(-x - y - iZ);

                if (dX > dY && dX > dZ)
                {
                    iX = -iY - iZ;
                }
                else if (dZ > dY)
                {
                    iZ = -iX - iY;
                }
            }

            return new HexCoordinates(iX, iZ, dimension);
        }

        public static HexCoordinates FromCollider(Collider collider)
        {
            var hexCoords = HexCoordinates.FromPosition(collider.transform.position, Dimensions.CurrentDimensionId);

            // Supercede model coordinates with what is found in the game state
            var entity = collider.GetComponentInParent<IEntity>();
            if (entity != null)
            {
                if (LocationState.TryGet(entity.EntityId, out LocationState loc))
                {
                    hexCoords = loc.Coordinates;
                }
                else if (MobileEntityState.TryGet(entity.EntityId, out MobileEntityState floatLoc))
                {
                    hexCoords = floatLoc.Location.ParentSmallTile.Coordinates;
                }
            }
            return hexCoords;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int DistanceTo(HexCoordinates other)
        {
            return (Math.Abs(other.X - X) + Math.Abs(other.Y - Y) + Math.Abs(other.Z - Z)) / 2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates operator +(HexCoordinates a, HexCoordinates b)
        {
            return new HexCoordinates(a.X + b.X, a.Z + b.Z, a.Dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates operator -(HexCoordinates a, HexCoordinates b)
        {
            return new HexCoordinates(a.X - b.X, a.Z - b.Z, a.Dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(HexCoordinates a, HexCoordinates b)
        {
            return a.X == b.X && a.Z == b.Z && a.Dimension == b.Dimension;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(HexCoordinates a, HexCoordinates b)
        {
            return a.X != b.X || a.Z != b.Z || a.Dimension != b.Dimension;
        }

        public HexDirection? DirectionOfNeighbor(HexCoordinates neighbor)
        {
            var xoffset = neighbor.X - X;
            var zoffset = neighbor.Z - Z;
            if (xoffset == 0 && zoffset == 1)
            {
                return HexDirection.Ne;
            }

            if (xoffset == 1 && zoffset == 1)
            {
                return HexDirection.Ene;
            }

            if (xoffset == 1 && zoffset == 0)
            {
                return HexDirection.E;
            }

            if (xoffset == 2 && zoffset == -1)
            {
                return HexDirection.Ese;
            }

            if (xoffset == 1 && zoffset == -1)
            {
                return HexDirection.Se;
            }

            if (xoffset == 1 && zoffset == -2)
            {
                return HexDirection.S;
            }

            if (xoffset == 0 && zoffset == -1)
            {
                return HexDirection.Sw;
            }

            if (xoffset == -1 && zoffset == -1)
            {
                return HexDirection.Wsw;
            }

            if (xoffset == -1 && zoffset == 0)
            {
                return HexDirection.W;
            }

            if (xoffset == -2 && zoffset == 1)
            {
                return HexDirection.Wnw;
            }

            if (xoffset == -1 && zoffset == 1)
            {
                return HexDirection.Nw;
            }

            if (xoffset == -1 && zoffset == 2)
            {
                return HexDirection.N;
            }

            return null;
        }

        public HexDirection? DirectionOfImmediateNeighbor(HexCoordinates neighbor)
        {
            var xoffset = neighbor.X - X;
            var zoffset = neighbor.Z - Z;

            if (xoffset == 0 && zoffset == 1)
            {
                return HexDirection.Ne;
            }

            if (xoffset == 1 && zoffset == 0)
            {
                return HexDirection.E;
            }

            if (xoffset == 1 && zoffset == -1)
            {
                return HexDirection.Se;
            }

            if (xoffset == 0 && zoffset == -1)
            {
                return HexDirection.Sw;
            }

            if (xoffset == -1 && zoffset == 0)
            {
                return HexDirection.W;
            }

            if (xoffset == -1 && zoffset == 1)
            {
                return HexDirection.Nw;
            }

            return null;
        }

        public bool TryGetDirectionOfImmediateNeighbor(HexCoordinates neighbor, out HexDirection direction)
        {
            var directionOfImmediateNeighbor = DirectionOfImmediateNeighbor(neighbor);
            if (directionOfImmediateNeighbor.HasValue)
            {
                direction = directionOfImmediateNeighbor.Value;
                return true;
            }

            direction = HexDirection.Ne;
            return false;
        }

        private (int, int) Offset(HexDirection direction)
        {
            int xoffset;
            int zoffset;
            switch (direction)
            {
                case HexDirection.Ne:
                    xoffset = 0;
                    zoffset = 1;
                    break;
                case HexDirection.Ene:
                    xoffset = 1;
                    zoffset = 1;
                    break;
                case HexDirection.E:
                    xoffset = 1;
                    zoffset = 0;
                    break;
                case HexDirection.Ese:
                    xoffset = 2;
                    zoffset = -1;
                    break;
                case HexDirection.Se:
                    xoffset = 1;
                    zoffset = -1;
                    break;
                case HexDirection.S:
                    xoffset = 1;
                    zoffset = -2;
                    break;
                case HexDirection.Sw:
                    xoffset = 0;
                    zoffset = -1;
                    break;
                case HexDirection.Wsw:
                    xoffset = -1;
                    zoffset = -1;
                    break;
                case HexDirection.W:
                    xoffset = -1;
                    zoffset = 0;
                    break;
                case HexDirection.Wnw:
                    xoffset = -2;
                    zoffset = 1;
                    break;
                case HexDirection.Nw:
                    xoffset = -1;
                    zoffset = 1;
                    break;
                case HexDirection.N:
                    xoffset = -1;
                    zoffset = 2;
                    break;

                default:
                    xoffset = 0;
                    zoffset = 0;
                    break;

            }

            return (xoffset, zoffset);
        }

        public List<HexCoordinates> Range(HexDirection direction, int steps)
        {
            var range = new List<HexCoordinates>();
            for (var i = 1; i <= steps; ++i)
            {
                range.Add(Neighbor(direction, i));
            }

            return range;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public HexCoordinates Neighbor(HexDirection direction, int steps)
        {
            var offset = Offset(direction);
            return new HexCoordinates(X + offset.Item1 * steps, Z + offset.Item2 * steps, Dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public HexCoordinates Neighbor(HexDirection direction)
        {
            var offset = Offset(direction);
            return new HexCoordinates(X + offset.Item1, Z + offset.Item2, Dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public HexCoordinates RotateAround(HexCoordinates center, int steps = 0)
        {
            var pFromC = this - center;
            for (var i = 0; i < steps % 6; i++)
            {
                pFromC = new HexCoordinates(-pFromC.Y, -pFromC.X, center.Dimension);
            }

            for (var i = 0; i > steps % 6; i--)
            {
                pFromC = new HexCoordinates(-pFromC.Z, -pFromC.Y, center.Dimension);
            }

            return pFromC + center;
        }

        public List<HexCoordinates> Neighbors(bool immediate = true)
        {
            var directions = immediate ? HexDirectionExtensions.Flat : HexDirectionExtensions.All;
            var list = new List<HexCoordinates>(directions.Length);
            foreach (var direction in directions)
            {
                var neighbor = Neighbor(direction);
                list.Add(neighbor);
            }

            return list;
        }

        public bool IsUpCorner()
        {
            var center = Scale(1 / 3f).Scale(3f);
            var xdiff = X - center.X;
            var zdiff = Z - center.Z;

            return xdiff == -1 && (zdiff == -1 || zdiff == 2) || xdiff == 2 && zdiff == -1;
        }

        public bool IsDownCorner()
        {
            var center = Scale(1 / 3f).Scale(3f);
            var xdiff = X - center.X;
            var zdiff = Z - center.Z;

            return xdiff == 1 && (zdiff == -2 || zdiff == 1) || xdiff == -2 && zdiff == 1;
        }

        public bool IsUpOrDownCorner()
        {
            var center = Scale(1 / 3f).Scale(3f);
            var xdiff = X - center.X;
            var zdiff = Z - center.Z;

            var upCorner = xdiff == -1 && (zdiff == -1 || zdiff == 2) || xdiff == 2 && zdiff == -1;
            var downCorner = xdiff == 1 && (zdiff == -2 || zdiff == 1) || xdiff == -2 && zdiff == 1;

            return upCorner || downCorner;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public (HexCoordinates, HexCoordinates, HexCoordinates) TerrainCoordinates()
        {
            // There technically are two types of corner cells based
            // on whether the terrain cell borders intersect them one way or the other.
            var center = Scale(1 / 3f).Scale(3f);
            var xdiff = X - center.X;
            var zdiff = Z - center.Z;

            var isUpCorner = xdiff == -1 && (zdiff == -1 || zdiff == 2) || xdiff == 2 && zdiff == -1;
            var isDownCorner = xdiff == 1 && (zdiff == -2 || zdiff == 1) || xdiff == -2 && zdiff == 1;
            if (isUpCorner)
            {
                var xcoords = this + new HexCoordinates(-2, 1, Dimension);
                var ycoords = this + new HexCoordinates(1, -2, Dimension);
                var zcoords = this + new HexCoordinates(1, 1, Dimension);
                var xtcoords = xcoords.Scale(1 / 3f);
                var ytcoords = ycoords.Scale(1 / 3f);
                var ztcoords = zcoords.Scale(1 / 3f);
                return (xtcoords, ytcoords, ztcoords);
            }

            if (isDownCorner)
            {
                var xcoords = this + new HexCoordinates(2, -1, Dimension);
                var ycoords = this + new HexCoordinates(-1, 2, Dimension);
                var zcoords = this + new HexCoordinates(-1, -1, Dimension);
                var xtcoords = xcoords.Scale(1 / 3f);
                var ytcoords = ycoords.Scale(1 / 3f);
                var ztcoords = zcoords.Scale(1 / 3f);
                return (xtcoords, ytcoords, ztcoords);
            }

            var c = Scale(1 / 3f);
            return (c, c, c);
        }

        //There are two types of corners:
        //  - The ones that have sub-tiles in NE, NW and S directions (south-facing)
        //  - The ones that have subtiles in SE, SW, N directions (nort-facing)
        //This method figures out which corner we're dealing with
        public bool IsCornerNorthFacing()
        {
            int x = X % 3;
            x = x < 0 ? x + 3 : x;
            int z = Z % 3;
            z = z < 0 ? z + 3 : z;
            if (x == 1 & z == 1)
            {
                return true;
            }
            else if (x == 2 & z == 2)
            {
                return false;
            }

            throw new Exception("Not a corner");
        }

        public static IEnumerable<HexCoordinates> CoordinatesInRadius(HexCoordinates center, int radius)
        {
            if (radius >= 0)
            {
                yield return center;
            }
            for (int i = 1; i <= radius; i++)
            {
                foreach (var cell in Ring(center, i))
                {
                    yield return cell;
                }
            }
        }

        public static IEnumerable<HexCoordinates> Ring(HexCoordinates center, int radius)
        {
            if (radius <= 0)
            {
                yield return center;
                yield break;
            }

            var direction = HexDirection.Ne;
            var coordinates = center.Neighbor(direction.NextFlat().NextFlat(), radius);
            for (int j = 0; j < 6; j++)
            {
                for (int k = 0; k < radius; k++)
                {
                    coordinates = coordinates.Neighbor(direction);
                    yield return coordinates;
                }
                direction = direction.PreviousFlat();
            }
        }

        public static IEnumerable<HexCoordinates> CoordinatesInRadiusMinMax(HexCoordinates center, int radiusMin, int radiusMax)
        {
            if (radiusMin <= 0 && radiusMax > 0)
            {
                yield return center;
            }
            if (radiusMin == 0)
            {
                radiusMin = 1;
            }
            for (int i = radiusMin; i <= radiusMax; i++)
            {
                foreach (var cell in Ring(center, i))
                {
                    yield return cell;
                }
            }
        }

        /// <summary>
        /// Returns area that is subtractFrom - subtractWhat. 
        /// Ex. if your subtracts have the same center and subtractWhatRadius==1 then you will have similar area that Ring would return but without center
        /// </summary>
        public static IEnumerable<HexCoordinates> CoordinatesInRadiusSubtract(HexCoordinates subtractFromCenter, int subtractFromRadius, HexCoordinates subtractWhatCenter, int subtractWhatRadius)
        {
            if (subtractWhatRadius == 0)
            {
                //Edge case. Otherwise DistanceTo check skips center tile
                foreach (var tile in CoordinatesInRadius(subtractFromCenter, subtractFromRadius))
                {
                    yield return tile;
                }
                yield break;
            }

            //If two similar areas are nearby we don't generally need to recalculate all of their tiles
            int diffRadius = subtractWhatRadius - subtractFromCenter.DistanceTo(subtractWhatCenter);
            if (diffRadius > subtractFromRadius)
            {
                yield break;
            }

            foreach (var tile in CoordinatesInRadiusMinMax(subtractFromCenter, Math.Max(0, diffRadius), subtractFromRadius))
            {
                if (tile.DistanceTo(subtractWhatCenter) > subtractWhatRadius)
                {
                    yield return tile;
                }
            }
        }



        public static explicit operator HexCoordinates(OffsetCoordinates coord)
        {
            return FromOffsetCoordinates(coord);
        }

        public static explicit operator OffsetCoordinates(HexCoordinates coord)
        {
            return coord._offset;
        }
    }
}