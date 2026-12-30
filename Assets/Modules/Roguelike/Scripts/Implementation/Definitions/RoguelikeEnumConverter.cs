using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Enum names in JSON. The base converter adds names from one string like "Strength, Dexterity" into a third value,
    /// here it is an error.
    /// </summary>
    public sealed class RoguelikeEnumConverter : StringEnumConverter
    {
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.String && ((string)reader.Value).Contains(","))
                throw new JsonSerializationException($"'{reader.Value}' must be one value, not a list in one string. Path '{reader.Path}'.");

            return base.ReadJson(reader, objectType, existingValue, serializer);
        }
    }
}
