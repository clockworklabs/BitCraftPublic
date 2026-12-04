using UnityEngine;
using BitCraft.Spacetime;
using System;

namespace BitCraft
{
    public struct FloatHexTile : IComparable<FloatHexTile>, IEquatable<FloatHexTile>, IConvertableToWorldPosition
    {
        public const int FLOAT_COORD_PRECISION = 3;
        public const int FLOAT_COORD_PRECISION_MUL = 1000; // 10 ^ FLOAT_COORD_PRECISION
        public const int FLOAT_COORD_PRECISION_MUL_HALF = FLOAT_COORD_PRECISION_MUL / 2;

        public HexCoordinates Coordinates;

        public SmallHexTile ParentSmallTile => (SmallHexTile)this;
        public LargeHexTile ParentLargeTile => LargeHexTile.FromPosition(ToCenterPositionVector2(), Dimension);
        public ChunkCoordinates ChunkCoordinates => ParentLargeTile.ChunkCoordinates;
        public RegionCoordinates Region => ChunkCoordinates.Region;
        public uint Dimension => Coordinates.Dimension;

        //TODO this is a hack, but solving it properly is... problematic
        public bool IsCenterOfSmallTile => (ParentSmallTile.ToCenterPositionVector2() - ToCenterPositionVector2()).sqrMagnitude < 0.001f;



        public FloatHexTile(int x, int z, uint dimension) : this(new OffsetCoordinates(x, z, dimension)) { }

        public FloatHexTile(double x, double z, uint dimension) :
            this(Mathf.RoundToInt((float)x * FLOAT_COORD_PRECISION_MUL), Mathf.RoundToInt((float)z * FLOAT_COORD_PRECISION_MUL), dimension)
        { }

        public FloatHexTile(OffsetCoordinates coord)
        {
            Coordinates = (HexCoordinates)coord;
        }

        public FloatHexTile(HexCoordinates coord)
        {
            Coordinates = coord;
        }

        public FloatHexTile(SmallHexTile tile)
        {
            this = (FloatHexTile)tile;
        }

        public float DistanceTo(FloatHexTile other) => (float)Coordinates.DistanceTo(other.Coordinates) / FLOAT_COORD_PRECISION_MUL;

        public float DistanceTo(SmallHexTile other) => DistanceTo(new FloatHexTile(other));

        public Vector3 ToCenterPosition(float elevation = 0)
        {
            var iX = (float)(Coordinates.X) / FLOAT_COORD_PRECISION_MUL;
            var iZ = (float)(Coordinates.Z) / FLOAT_COORD_PRECISION_MUL;

            var x = 2f * iX * HexMetrics.InnerRadius + iZ * HexMetrics.InnerRadius;
            var y = elevation;
            var z = 1.5f * iZ * HexMetrics.OuterRadius;

            x += FloatingOriginManager.Offset.Data.x;
            z += FloatingOriginManager.Offset.Data.z;

            return new Vector3(x, y, z);
        }

        public Vector2 ToCenterPositionVector2()
        {
            var iX = (float)(Coordinates.X) / FLOAT_COORD_PRECISION_MUL;
            var iZ = (float)(Coordinates.Z) / FLOAT_COORD_PRECISION_MUL;

            var x = 2f * iX * HexMetrics.InnerRadius + iZ * HexMetrics.InnerRadius;
            var z = 1.5f * iZ * HexMetrics.OuterRadius;

            x += FloatingOriginManager.Offset.Data.x;
            z += FloatingOriginManager.Offset.Data.z;

            return new Vector2(x, z);
        }

        public Vector2 ToCenterPositionVector2NoOriginOffset()
        {
            var iX = (float)(Coordinates.X) / FLOAT_COORD_PRECISION_MUL;
            var iZ = (float)(Coordinates.Z) / FLOAT_COORD_PRECISION_MUL;

            var x = 2f * iX * HexMetrics.InnerRadius + iZ * HexMetrics.InnerRadius;
            var z = 1.5f * iZ * HexMetrics.OuterRadius;

            return new Vector2(x, z);
        }

        public (SmallHexTile, LargeHexTile) ParentSmallAndLargeTiles()
        {
            var p = ToCenterPositionVector2();
            var d = Dimension;
            return (SmallHexTile.FromPosition(p, d), LargeHexTile.FromPosition(p, d));
        }

        /// <summary>
        /// For coordinates that are on a corner SmallHexTile, returns which large tile this position lies on (direction relative to SmallHexTile center)
        /// </summary>
        /// <returns>Possible direction values are NE, NW and S</returns>
        public HexDirection PolygonOnCornerPieces()
        {
            var small = ParentSmallTile;
            var diff = ToCenterPositionVector2() - small.ToCenterPositionVector2();
            if (small.Coordinates.IsCornerNorthFacing())
            {
                //Can be SE, SW or N
                if (diff.y < 0)
                {
                    if (diff.x > 0)
                    {
                        return HexDirection.Se;
                    }
                    else
                    {
                        return HexDirection.Sw;
                    }
                }
                else
                {
                    if (diff.x > diff.y)
                    {
                        return HexDirection.Se;
                    }
                    else if (diff.x < -diff.y)
                    {
                        return HexDirection.Sw;
                    }
                    else
                    {
                        return HexDirection.N;
                    }
                }
            }
            else
            {
                //Can be NE, NW or S
                if (diff.y > 0)
                {
                    if (diff.x > 0)
                    {
                        return HexDirection.Ne;
                    }
                    else
                    {
                        return HexDirection.Nw;
                    }
                }
                else
                {
                    if (diff.x > -diff.y)
                    {
                        return HexDirection.Ne;
                    }
                    else if (diff.x < diff.y)
                    {
                        return HexDirection.Nw;
                    }
                    else
                    {
                        return HexDirection.S;
                    }
                }
            }
        }

        public OffsetCoordinates ToOffsetCoordinates()
        {
            return Coordinates.ToOffsetCoordinates();
        }

        public OffsetCoordinatesFloat ToFloatOffsetCoordinates()
        {
            var oc = ToOffsetCoordinates();
            return new OffsetCoordinatesFloat()
            {
                X = oc.X,
                Z = oc.Z,
                Dimension = oc.Dimension
            };
        }



        public static bool operator ==(FloatHexTile a, FloatHexTile b) => a.Coordinates == b.Coordinates;

        public static bool operator !=(FloatHexTile a, FloatHexTile b) => a.Coordinates != b.Coordinates;

        public int CompareTo(FloatHexTile other) => Coordinates.CompareTo(other.Coordinates);

        public bool Equals(FloatHexTile other)
        {
            return Coordinates == other.Coordinates;
        }

        public static explicit operator SmallHexTile(FloatHexTile coord)
        {
            return SmallHexTile.FromPosition(coord.ToCenterPositionVector2(), coord.Dimension); //TODO this is a hack, but solving it properly is... problematic
        }

        public static explicit operator FloatHexTile(SmallHexTile coord)
        {
            return FloatHexTile.FromPosition(coord.ToCenterPositionVector2(), coord.Dimension); //TODO this is a hack, but solving it properly is... problematic
        }

        public static FloatHexTile FromPosition(Vector3 position, uint dimension)
        {
            position.x -= FloatingOriginManager.Offset.Data.x;
            position.z -= FloatingOriginManager.Offset.Data.z;

            var x = position.x / (HexMetrics.InnerRadius * 2f);
            var y = -x;
            var offset = position.z / (HexMetrics.OuterRadius * 3f);
            x -= offset;
            y -= offset;
            var z = -x - y;
            x += 0.5f / FLOAT_COORD_PRECISION_MUL;
            z += 0.5f / FLOAT_COORD_PRECISION_MUL;

            //var mx = (int)(x * FLOAT_COORD_PRECISION_MUL);
            //var mz = (int)(z * FLOAT_COORD_PRECISION_MUL);
            //var oc = new OffsetCoordinates((short)(mx + mz / 2), (short)mz);
            ////oc.X += FLOAT_COORD_PRECISION_MUL_HALF; //Not sure why this needs to be here
            ////oc.Z += FLOAT_COORD_PRECISION_MUL_HALF; //Not sure why this needs to be here
            //return new FloatHexTile(oc);

            return new FloatHexTile(new HexCoordinates((int)(x * FLOAT_COORD_PRECISION_MUL), (int)(z * FLOAT_COORD_PRECISION_MUL), dimension));
        }

        public static FloatHexTile FromCollider(Collider collider, uint dimension)
        {
            var floatCoords = FromPosition(collider.transform.position, dimension);

            // Supercede model coordinates with what is found in the game state
            var entity = collider.GetComponentInParent<IEntity>();
            if (entity != null)
            {
                if (MobileEntityState.TryGet(entity.EntityId, out MobileEntityState floatLoc))
                {
                    floatCoords = floatLoc.Location;
                }
            }
            return floatCoords;
        }

        public static FloatHexTile FromPosition(Vector2 position, uint dimension)
        {
            position.x -= FloatingOriginManager.Offset.Data.x;
            position.y -= FloatingOriginManager.Offset.Data.z;

            var x = position.x / (HexMetrics.InnerRadius * 2f);
            var y = -x;
            var offset = position.y / (HexMetrics.OuterRadius * 3f);
            x -= offset;
            y -= offset;
            var z = -x - y;
            x += 0.5f / FLOAT_COORD_PRECISION_MUL;
            z += 0.5f / FLOAT_COORD_PRECISION_MUL;

            //var mx = (int)(x * FLOAT_COORD_PRECISION_MUL);
            //var mz = (int)(z * FLOAT_COORD_PRECISION_MUL);
            //var oc = new OffsetCoordinates((short)(mx + mz / 2), (short)mz);
            ////oc.X += FLOAT_COORD_PRECISION_MUL_HALF; //Not sure why this needs to be here
            ////oc.Z += FLOAT_COORD_PRECISION_MUL_HALF; //Not sure why this needs to be here
            //return new FloatHexTile(oc);

            return new FloatHexTile(new HexCoordinates((int)(x * FLOAT_COORD_PRECISION_MUL), (int)(z * FLOAT_COORD_PRECISION_MUL), dimension));
        }

        Vector3 IConvertableToWorldPosition.ToWorldPosition() => TerrainChunks.Position(this, true);
        Vector2 IConvertableToWorldPosition.ToWorldPosition2() => ToCenterPositionVector2();

        public override string ToString()
        {
            var oc = Coordinates.ToOffsetCoordinates();
            return $"FloatHexTile ({oc.X / FLOAT_COORD_PRECISION_MUL}.{oc.X % FLOAT_COORD_PRECISION_MUL:D3}, {oc.Z / FLOAT_COORD_PRECISION_MUL}.{oc.Z % FLOAT_COORD_PRECISION_MUL:D3}, {Dimension})";
        }

        public override int GetHashCode()
        {
            return Coordinates.GetHashCode();
        }
    }
}