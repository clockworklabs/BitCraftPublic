using System;
using System.Collections.Generic;
using System.IO;

namespace BitCraft
{
    [Serializable]
    public class GlobalResourceMapData : GlobalMapData
    {
        public List<GWM_Resource> Resources = new();
        [NonSerialized] public short[] ResourceBiomeCodes;

        public GlobalResourceMapData(int megaHexesPerChunk) : base(GlobalMapDataTypeCode.Resource, megaHexesPerChunk)
        {
        }

        public void AddResource(GWM_Resource resource)
        {
            Resources.Add(resource);
        }

        public override void Serialize(int version, Stream stream)
        {
            using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            var hasColumnarResources = ResourceBiomeCodes != null && Resources.Count == 0;
            var resourceCount = hasColumnarResources ? ResourceBiomeCodes.Length : Resources.Count;

            writer.Write((byte)GlobalMapDataType);
            writer.Write(MegaHexesPerChunk);
            writer.Write(resourceCount);

            if (hasColumnarResources)
            {
                for (var i = 0; i < resourceCount; i++)
                {
                    GlobalMapSerializationUtilities.SerializeResource(new GWM_Resource(ResourceBiomeCodes[i]), writer);
                }
                return;
            }

            foreach (var resource in Resources)
            {
                GlobalMapSerializationUtilities.SerializeResource(resource, writer);
            }
        }

        public override void Deserialize(Stream stream)
        {
            Resources.Clear();

            using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            // GlobalMapDataTypeCode & MegaHexesPerChunk read externally

            var count = reader.ReadInt32();
            if (Resources.Capacity > 0)
            {
                Resources.TrimExcess();
            }

            var biomeCodes = ResourceBiomeCodes;
            if (biomeCodes == null || biomeCodes.Length != count)
            {
                biomeCodes = ResourceBiomeCodes = new short[count];
            }

            for (var i = 0; i < count; i++)
            {
                biomeCodes[i] = reader.ReadInt16();
            }
        }
    }
}
