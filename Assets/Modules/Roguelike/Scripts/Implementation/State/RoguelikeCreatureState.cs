using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Someone who stands on the map: the hero or an enemy.
    /// </summary>
    public class RoguelikeCreatureState
    {
        public RoguelikeCellState Cell;
        public int Health;

        [JsonConverter(typeof(StringEnumConverter))]
        public RoguelikeDirection Facing;

        public List<RoguelikeStatusState> Statuses = new List<RoguelikeStatusState>();
    }
}
