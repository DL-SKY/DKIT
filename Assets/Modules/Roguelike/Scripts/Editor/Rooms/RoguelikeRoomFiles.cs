using System.Collections.Generic;
using Modules.Roguelike.Scripts.Editor.Definitions;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Newtonsoft.Json.Linq;

namespace Modules.Roguelike.Scripts.Editor.Rooms
{
    public sealed class RoguelikeRoomFiles : RoguelikeDefinitionFiles<RoguelikeRoomDef>
    {
        public RoguelikeRoomFiles() : base(RoguelikeDefinitionLoader.ROOMS_PATH)
        {
        }

        /// <summary>
        /// Optional fields with default values are not written.
        /// </summary>
        public static string ToJson(RoguelikeRoomDef definition)
        {
            JObject json = new JObject
            {
                [nameof(RoguelikeRoomDef.Type)] = definition.Type.ToString(),
            };

            RoguelikeRoomDef defaults = new RoguelikeRoomDef();
            if (definition.Weight != defaults.Weight)
                json[nameof(RoguelikeRoomDef.Weight)] = definition.Weight;

            if (definition.IsTransformLocked)
                json[nameof(RoguelikeRoomDef.IsTransformLocked)] = true;

            // Rows go last: the matrix is the longest part of the file.
            json[nameof(RoguelikeRoomDef.Rows)] = new JArray((definition.Rows ?? new List<string>()).ToArray());
            return Format(json);
        }
    }
}
