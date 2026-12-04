using System;
using System.IO;

namespace BitCraft
{
    [Serializable]
    public class GlobalMapData
    {
        public GlobalMapDataTypeCode GlobalMapDataType;
        public int MegaHexesPerChunk;
        [NonSerialized] public DateTimeOffset? LastUpdated;

        public GlobalMapData(GlobalMapDataTypeCode globalMapDataTypeCode, int megaHexesPerChunk)
        {
            GlobalMapDataType = globalMapDataTypeCode;
            MegaHexesPerChunk = megaHexesPerChunk;
        }

        public virtual void Serialize(int version, Stream stream)
        {

        }

        public virtual void Deserialize(Stream stream)
        {

        }

        public void UpdateLastUpdated(DateTimeOffset lastUpdate)
        {
            LastUpdated = lastUpdate;
        }
    }
}