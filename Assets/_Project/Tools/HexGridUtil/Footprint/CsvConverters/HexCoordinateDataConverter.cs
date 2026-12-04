using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.TypeConversion;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace HexGridUtil
{
    public class HexCoordinateDataConverter : DefaultTypeConverter
    {
        private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = { new StringEnumConverter { NamingStrategy = new CamelCaseNamingStrategy() } },
            Formatting = Formatting.Indented,
        };

        public override string ConvertToString(object value, IWriterRow row, MemberMapData memberMapData)
        {
            string result = JsonConvert.SerializeObject(value, SerializerSettings);

            result = Regex.Replace(result, $"{System.Environment.NewLine}\\s+\"", " \""); // '  "' -> ' "'
            result = Regex.Replace(result, $"{System.Environment.NewLine}\\s+{{\\s+", " { "); // '  {"' -> ' {}'
            result = Regex.Replace(result, @$"{System.Environment.NewLine}}}", " }"); // '  }' -> '}'
            result = Regex.Replace(result, @$"{System.Environment.NewLine}\s+}}", " }"); // '  }' -> '}'
            result = Regex.Replace(result, @$"{System.Environment.NewLine}]", "]"); // '  }' -> '}'
            result = Regex.Replace(result, @$"\[ {{", "[{"); // '  }' -> '}'
            result = Regex.Replace(result, @$"}} ]", "}]"); // '  }' -> '}'

            return result;
        }

        public override object ConvertFromString(string text, IReaderRow row, MemberMapData memberMapData)
        {
            return JsonConvert.DeserializeObject<HexCoordinateData>(text);
        }
    }
}