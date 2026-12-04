using System;
using System.Collections.Generic;
using System.IO;

namespace BitCraft
{
    public class GlobalEmpireMapData : GlobalMapData
    {
        public List<GWM_EmpireHex> EmpireHexes = new();
        public List<GWM_EmpireCluster> EmpireClusters = new();
        public float TextStrokeWidth;
        [NonSerialized] public ulong[] EmpireHexIds;
        [NonSerialized] public byte[] EmpireHexLandTypes;

        public GlobalEmpireMapData(int chunkWidthMegaHex) : base(GlobalMapDataTypeCode.Empire, chunkWidthMegaHex)
        {
        }

        public GlobalEmpireMapData(int chunkWidthMegaHex, float textStrokeWidth) : this(chunkWidthMegaHex)
        {
            TextStrokeWidth = textStrokeWidth;
        }

        public void AddHex(GWM_EmpireHex empireHex)
        {
            EmpireHexes.Add(empireHex);
        }

        public override void Serialize(int version, Stream stream)
        {
            using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            var hasColumnarEmpireHexes = EmpireHexIds != null &&
                                         EmpireHexLandTypes != null &&
                                         EmpireHexIds.Length == EmpireHexLandTypes.Length &&
                                         EmpireHexes.Count == 0;
            var empireHexCount = hasColumnarEmpireHexes ? EmpireHexIds.Length : EmpireHexes.Count;

            writer.Write((byte)GlobalMapDataType);
            writer.Write(MegaHexesPerChunk);

            writer.Write(TextStrokeWidth);

            writer.Write(empireHexCount);
            if (hasColumnarEmpireHexes)
            {
                for (var i = 0; i < empireHexCount; i++)
                {
                    GlobalMapSerializationUtilities.SerializeEmpireHex(version, new GWM_EmpireHex(EmpireHexIds[i], EmpireHexLandTypes[i]), writer);
                }
            }
            else
            {
                foreach (var hex in EmpireHexes)
                {
                    GlobalMapSerializationUtilities.SerializeEmpireHex(version, hex, writer);
                }
            }

            writer.Write(EmpireClusters.Count);
            foreach (var cluster in EmpireClusters)
            {
                GlobalMapSerializationUtilities.SerializeEmpireCluster(version, cluster, writer);
            }
        }

        public override void Deserialize(Stream stream)
        {
            EmpireHexes.Clear();
            EmpireClusters.Clear();

            using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);

            // GlobalMapDataTypeCode & MegaHexesPerChunk read externally
            TextStrokeWidth = reader.ReadSingle();

            var hexCount = reader.ReadInt32();
            if (EmpireHexes.Capacity > 0)
            {
                EmpireHexes.TrimExcess();
            }

            var ids = EmpireHexIds;
            var landTypes = EmpireHexLandTypes;
            if (ids == null || ids.Length != hexCount)
            {
                ids = EmpireHexIds = new ulong[hexCount];
            }

            if (landTypes == null || landTypes.Length != hexCount)
            {
                landTypes = EmpireHexLandTypes = new byte[hexCount];
            }

            for (var i = 0; i < hexCount; i++)
            {
                ids[i] = reader.ReadUInt64();
                landTypes[i] = reader.ReadByte();
            }

            var clusterCount = reader.ReadInt32();
            if (EmpireClusters.Capacity < clusterCount)
            {
                EmpireClusters.Capacity = clusterCount;
            }

            for (var i = 0; i < clusterCount; i++)
            {
                var cluster = GlobalMapSerializationUtilities.DeserializeEmpireCluster(reader);
                EmpireClusters.Add(cluster);
            }
        }

        public void AddCluster(GWM_EmpireCluster gwmEmpireCluster)
        {
            EmpireClusters.Add(gwmEmpireCluster);
        }
    }
}
