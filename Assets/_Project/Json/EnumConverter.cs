using System;
using Newtonsoft.Json;

namespace BitCraft.Json
{
    public class EnumConverter : JsonConverter<Enum>
    {
        public override Enum ReadJson(
            JsonReader reader,
            Type objectType,
            Enum existingValue,
            bool hasExistingValue,
            JsonSerializer serializer
        )
        {
            throw new NotImplementedException();
        }

        public override void WriteJson(JsonWriter writer, Enum value, JsonSerializer serializer)
        {
            writer.WriteStartObject();
            writer.WritePropertyName(value.ToString());
            writer.WriteRawValue("{}");
            writer.WriteEndObject();
        }
    }
}
