using System;
using CsvHelper.Configuration.Attributes;
using Newtonsoft.Json;
using BitCraft.Spacetime;

namespace HexGridUtil
{
    public class ResourceClumpsCsvData
    {
        [Index(0), Name("Resource Clump Name")]
        public string ResourceClumpName { get; set; }

        [Index(1), Name("Resource Clump Id")]
        public string ResourceClumpId { get; set; }

        [Index(2), Name("Resource")]
        public string Resource { get; set; }

        [Index(3), Name("*ResourceId")]
        public string ResourceId { get; set; }

        [Index(4), Name("Spawn Offset"), TypeConverter(typeof(HexCoordinateDataConverter))]
        public HexCoordinateData SpawnOffset { get; set; }

        [Index(5), Name("Direction"), TypeConverter(typeof(HexDirectionConverter))]
        public HexDirection Direction { get; set; }

        public ResourceClumpsCsvData CopyData()
        {
            ResourceClumpsCsvData data = JsonConvert.DeserializeObject<ResourceClumpsCsvData>(JsonConvert.SerializeObject(this));

            return data;
        }
    }
}