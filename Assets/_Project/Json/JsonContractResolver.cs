using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Nullability;

namespace BitCraft.Json
{
    public class SomeConverter : JsonConverter
    {
        // Returning `true` because the actual checks are done by `JsonContractResolver`.
        public override bool CanConvert(Type objectType) => true;

        public override object ReadJson(
            JsonReader reader,
            Type objectType,
            object existingValue,
            JsonSerializer serializer
        )
        {
            throw new NotImplementedException();
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            writer.WriteStartObject();
            writer.WritePropertyName("some");
            serializer.Serialize(writer, value);
            writer.WriteEndObject();
        }
    }

    public class JsonContractResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(
            MemberInfo member,
            MemberSerialization memberSerialization
        )
        {
            var property = base.CreateProperty(member, memberSerialization);

            if (member.GetNullability() == NullabilityStateEx.Nullable)
            {
                // TODO: this doesn't come up in current data structures, but we might need to handle things like `byte[]?` or `Enum?` here
                // where `property.Converter` is already set and needs to be wrapped into `SomeConverter` instead of being replaced.
                property.Converter = new SomeConverter();
            }

            return property;
        }
    }
}
