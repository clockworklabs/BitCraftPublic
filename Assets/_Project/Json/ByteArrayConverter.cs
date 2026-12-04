using System;
using Newtonsoft.Json;

namespace BitCraft.Json
{
	public class ByteArrayConverter : JsonConverter<byte[]>
    {
        public override byte[] ReadJson(
            JsonReader reader,
            Type objectType,
            byte[] existingValue,
            bool hasExistingValue,
            JsonSerializer serializer
        )
        {
            throw new NotImplementedException();
        }

        public override void WriteJson(JsonWriter writer, byte[] value, JsonSerializer serializer)
        {
            writer.WriteValue(BitConverter.ToString(value).Replace("-", ""));
        }
    }
}
