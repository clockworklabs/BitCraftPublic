using System.Collections.Generic;
using System.IO;

namespace BitCraft
{
    public static class GlobalMapSerializationUtilities
    {
        public static void SerializeLargeHexTile(LargeHexTile tile, BinaryWriter writer)
        {
            var offset = tile.Coordinates.ToOffsetCoordinates();
            writer.Write(offset.X);
            writer.Write(offset.Z);
            writer.Write(offset.Dimension);
        }

        public static LargeHexTile DeserializeLargeHexTile(BinaryReader reader)
        {
            var x = reader.ReadInt32();
            var z = reader.ReadInt32();
            var dimension = reader.ReadUInt32();

            return new LargeHexTile(HexCoordinates.FromOffsetCoordinates(x, z, dimension));
        }

        public static void SerializeHex(int version, GWM_Hex hex, BinaryWriter writer)
        {
            writer.Write(hex.Color);

            if (version >= 1)
            {
                writer.Write(hex.LandType);
                writer.Write(hex.ElevationNormalized);
            }
        }

        public static GWM_Hex DeserializeHex(BinaryReader reader)
        {
            var color = reader.ReadUInt64();
            var landType = reader.ReadByte();
            var elevation = reader.ReadSingle();

            return new GWM_Hex(color, landType, elevation);
        }

        public static void SerializeEmpireHex(int version, GWM_EmpireHex hex, BinaryWriter writer)
        {
            writer.Write(hex.EmpireId);
            writer.Write(hex.LandType);
        }

        public static GWM_EmpireHex DeserializeEmpireHex(BinaryReader reader)
        {
            var empireId = reader.ReadUInt64();
            var landType = reader.ReadByte();
            return new GWM_EmpireHex(empireId, landType);
        }

        public static void SerializeResource(GWM_Resource resource, BinaryWriter writer)
        {
            writer.Write(resource.Biome);
        }

        public static GWM_Resource DeserializeResource(BinaryReader reader)
        {
            var biome = reader.ReadInt16();
            return new GWM_Resource(biome);
        }

        public static void SerializeEmpireCluster(int version, GWM_EmpireCluster cluster, BinaryWriter writer)
        {
            writer.Write(cluster.EmpireId);

            writer.Write(cluster.X_Start);
            writer.Write(cluster.Z_Start);

            writer.Write(cluster.X_End);
            writer.Write(cluster.Z_End);

            writer.Write(cluster.FontSize);
            writer.Write(cluster.FontSpacing);

            //v1 adds text paths
            if (version >= 1)
            {
                writer.Write(cluster.PathPoints.Count);
                foreach (var ch in cluster.PathPoints)
                {
                    writer.Write(ch.x);
                    writer.Write(ch.y);
                }
            }
        }

        public static GWM_EmpireCluster DeserializeEmpireCluster(BinaryReader reader)
        {
            var empireId = reader.ReadUInt64();

            var startX = reader.ReadInt32();
            var startZ = reader.ReadInt32();

            var endX = reader.ReadInt32();
            var endZ = reader.ReadInt32();

            var fontSize = reader.ReadSingle();
            var fontSpacing = reader.ReadSingle();

            // read chars
            var pointCount = reader.ReadInt32();
            var points = new List<GWM_Vector2>(pointCount);
            for (var i = 0; i < pointCount; i++)
            {
                var px = reader.ReadSingle();
                var py = reader.ReadSingle();
                points.Add(new GWM_Vector2(px, py));
            }

            // reconstruct
            var cluster = new GWM_EmpireCluster(
                empireId,
                startX, startZ,
                endX, endZ,
                fontSize,
                fontSpacing,
                points
            );

            return cluster;
        }
    }
}