using Modules.Roguelike.Scripts.Implementation.Raid;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Someone who stands on the map. The hero now, enemies later.
    /// </summary>
    public sealed class RoguelikeCreatureState
    {
        public RoguelikeCellState Cell;

        [JsonConverter(typeof(StringEnumConverter))]
        public RoguelikeDirection Facing;
    }
}
