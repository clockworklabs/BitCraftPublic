using System;
using CsvHelper.Configuration;

namespace BitCraft.Internationalization
{
    public class Record
    {
        public int index { get; set; }
        public string source { get; set; }
        public string translation { get; set; }
        public string validated { get; set; }
        
        public bool TryGetValidatedDateTime(out DateTime dateTime) => DateTime.TryParse(validated, out dateTime);

        public override string ToString() => $"[{index}]: {source} -> {translation}";
    }
    
    public sealed class RecordMap : ClassMap<Record>
    {
        public RecordMap()
        {
            Map(m => m.index).Index(0);
            Map(m => m.source).Index(1);
            Map(m => m.translation).Index(2);
            Map(m => m.validated).Index(3);
        }
    }
}