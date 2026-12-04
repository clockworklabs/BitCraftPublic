using System;
using System.Collections.Generic;
using System.IO;

namespace BitCraft
{
    [Serializable]
    public class GlobalTerrainMapData : GlobalMapData
    {
        public List<GWM_Hex> Hexes = new();
        [NonSerialized] public ulong[] HexColorArgbValues;
        [NonSerialized] public byte[] HexLandTypes;
        [NonSerialized] public byte[] HexElevationNormalizedBytes;

        public GlobalTerrainMapData(int chunkWidthMegaHex) : base(GlobalMapDataTypeCode.Terrain, chunkWidthMegaHex)
        {
        }

        public void AddHex(GWM_Hex hex)
        {
            Hexes.Add(hex);
        }

        public override void Serialize(int version, Stream stream)
        {
            using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);

            var hasColumnarHexes = HexColorArgbValues != null &&
                                   HexLandTypes != null &&
                                   HexElevationNormalizedBytes != null &&
                                   HexColorArgbValues.Length == HexLandTypes.Length &&
                                   HexLandTypes.Length == HexElevationNormalizedBytes.Length &&
                                   Hexes.Count == 0;
            var hexCount = hasColumnarHexes ? HexLandTypes.Length : Hexes.Count;

            writer.Write((byte)GlobalMapDataType);
            writer.Write(MegaHexesPerChunk);
            writer.Write(hexCount);

            if (hasColumnarHexes)
            {
                for (var i = 0; i < hexCount; i++)
                {
                    var elevation = HexElevationNormalizedBytes[i] / 255f;
                    var hex = new GWM_Hex(HexColorArgbValues[i], HexLandTypes[i], elevation);
                    GlobalMapSerializationUtilities.SerializeHex(version, hex, writer);
                }
                return;
            }

            foreach (var hex in Hexes)
            {
                GlobalMapSerializationUtilities.SerializeHex(version, hex, writer);
            }
        }

        public override void Deserialize(Stream stream)
        {
            Hexes.Clear();

            using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            // GlobalMapDataTypeCode & MegaHexesPerChunk read externally

            var count = reader.ReadInt32();
            if (Hexes.Capacity > 0)
            {
                Hexes.TrimExcess();
            }

            var colors = HexColorArgbValues;
            var landTypes = HexLandTypes;
            var elevationBytes = HexElevationNormalizedBytes;

            if (colors == null || colors.Length != count)
            {
                colors = HexColorArgbValues = new ulong[count];
            }

            if (landTypes == null || landTypes.Length != count)
            {
                landTypes = HexLandTypes = new byte[count];
            }

            if (elevationBytes == null || elevationBytes.Length != count)
            {
                elevationBytes = HexElevationNormalizedBytes = new byte[count];
            }

            for (var i = 0; i < count; i++)
            {
                colors[i] = reader.ReadUInt64();
                landTypes[i] = reader.ReadByte();

                var elevationNormalized = reader.ReadSingle();
                var e01 = elevationNormalized < 0f
                    ? 0f
                    : elevationNormalized > 1f
                        ? 1f
                        : elevationNormalized;
                elevationBytes[i] = (byte)(e01 * 255f + 0.5f);
            }
        }
    }
}
