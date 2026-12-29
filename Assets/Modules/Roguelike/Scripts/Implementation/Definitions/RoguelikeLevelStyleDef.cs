using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// What a level looks like. Levels refer to it by <see cref="RoguelikeLevelDef.Style"/>.
    /// </summary>
    public sealed class RoguelikeLevelStyleDef : AbstractDefinition
    {
        /// <summary>Used when a saved raid refers to a lost style.</summary>
        public const string DEFAULT_ID = "Dungeon";

        /// <summary>
        /// Look of map symbols, the keys are from <see cref="RoguelikeRoomSymbols"/>. The wall and the floor are required,
        /// other cells look like plain floor when they are not listed.
        /// </summary>
        [JsonProperty(Required = Required.Always)]
        public Dictionary<string, RoguelikeStyleCellDef> Cells;

        [JsonProperty(Required = Required.Always)]
        public RoguelikeStyleLightDef Light;
    }
}
