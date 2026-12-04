using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public struct XZ
    {
        [HorizontalGroup, LabelWidth(30)]
        public int x;

        [HorizontalGroup, LabelWidth(30)]
        public int z;

        public XZ(int x, int z)
        {
            this.x = x;
            this.z = z;
        }

        public XZ(string csvData)
        {
            csvData = csvData.Replace("\"\"", "\"");
            csvData = csvData.Replace("\"{", "{");
            csvData = csvData.Replace("}\"", "}");
            this = JsonUtility.FromJson<XZ>(csvData);
        }

        public XZ(HexCoordinates coordinates)
        {
            this.x = coordinates.X;
            this.z = coordinates.Z;
        }

        public XZ(XZ xz)
        {
            this.x = xz.x;
            this.z = xz.z;
        }

        public HexCoordinates ToHexCoordinates()
        {
            return new HexCoordinates(this.x, this.z, Dimensions.CurrentDimensionId);
        }

        public static implicit operator Vector2Int(XZ xz)
        {
            return new Vector2Int(xz.x, xz.z);
        }

        public static implicit operator XZ(HexCoordinates coordinates)
        {
            return new XZ(coordinates);
        }

        public OffsetCoordinates ToOffsetCoords()
        {
            return new HexCoordinates(x, z, 0).ToOffsetCoordinates();
        }

        public Vector3 ToWorldPosition()
        {
            HexCoordinates hex = HexCoordinates.FromHexCoordinateData(this);
            Vector3 worldPosition = hex.ToCenterPosition();

            return worldPosition;
        }

        public XZ AddPosition(XZ another)
        {
            return this + another;
        }

        public XZ RotateAround(XZ center, int steps = 0)
        {
            HexCoordinates targetHex = HexCoordinates.FromHexCoordinateData(this);
            HexCoordinates centerHex = HexCoordinates.FromHexCoordinateData(center);

            HexCoordinates rotatedHex = targetHex.RotateAround(centerHex, steps);

            XZ rotated = new XZ(rotatedHex);

            return rotated;
        }

        public XZ RotateAround(XZ center, HexDirection hexDirection)
        {
            if (hexDirection == HexDirection.N)
            {
                return new XZ(this);
            }
            else
            {
                return RotateAround(center, (int)hexDirection / 2);
            }
        }

        public static XZ operator +(XZ a, XZ b)
        {
            return new XZ(a.x + b.x, a.z + b.z);
        }

        public static XZ operator -(XZ a, XZ b)
        {
            return new XZ(a.x - b.x, a.z - b.z);
        }

        public static XZ operator -(XZ xz)
        {
            return new XZ(-xz.x, -xz.z);
        }

        public static bool operator ==(XZ a, XZ b)
        {
            return a.x == b.x && a.z == b.z;
        }

        public static bool operator !=(XZ a, XZ b)
        {
            return !(a == b);
        }

        public bool Equals(XZ other)
        {
            return this == other;
        }

        public bool EqualPositions(XZ offsetCoordinates)
        {
            return this == offsetCoordinates;
        }

        public override bool Equals(object other)
        {
            return base.Equals(other);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public override string ToString()
        {
            return $"({x}, {z})";
        }
    }
}