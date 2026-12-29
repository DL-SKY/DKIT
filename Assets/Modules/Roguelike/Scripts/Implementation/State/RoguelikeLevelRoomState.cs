using Modules.Roguelike.Scripts.Implementation.Definitions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    public sealed class RoguelikeLevelRoomState
    {
        public string RoomId;

        // Stored by name: reordering the enum must not change saved rooms.
        [JsonConverter(typeof(StringEnumConverter))]
        public RoguelikeRoomType Type;

        public int VariantIndex;
        public int X;
        public int Y;
        public int Width;
        public int Height;
    }
}
