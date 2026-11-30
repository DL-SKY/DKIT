using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Reads a slot type list from a JSON array or from one older string value.
    /// </summary>
    public sealed class SpaceSlotTypeListConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(List<SpaceSlotType>);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return new List<SpaceSlotType>();

            if (reader.TokenType == JsonToken.String)
            {
                var one = new List<SpaceSlotType>();
                if (TryParse(reader.Value as string, out var slotType))
                    one.Add(slotType);

                return one;
            }

            if (reader.TokenType != JsonToken.StartArray)
                throw new JsonSerializationException("Slot types must be an array or one type name.");

            var types = new List<SpaceSlotType>();
            while (reader.Read() && reader.TokenType != JsonToken.EndArray)
            {
                if (reader.TokenType == JsonToken.Null)
                    continue;

                if (reader.TokenType != JsonToken.String)
                    throw new JsonSerializationException("A slot type must be a type name.");

                if (TryParse(reader.Value as string, out var slotType))
                    types.Add(slotType);
            }

            return types;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            var types = value as List<SpaceSlotType>;
            writer.WriteStartArray();
            if (types != null)
            {
                for (var i = 0; i < types.Count; i++)
                    writer.WriteValue(types[i].ToString());
            }

            writer.WriteEndArray();
        }

        private static bool TryParse(string name, out SpaceSlotType slotType)
        {
            slotType = default;
            if (string.IsNullOrWhiteSpace(name))
                throw new JsonSerializationException("Slot type name is empty.");

            if (name == "Hull" || name == "Thruster")
            {
                UnityEngine.Debug.LogWarning("[Space] Retired slot type '" + name + "' was ignored.");
                return false;
            }

            if (!Enum.TryParse(name, out slotType))
                throw new JsonSerializationException("Unknown slot type '" + name + "'.");

            return true;
        }
    }
}
