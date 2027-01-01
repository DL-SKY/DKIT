using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Where a hero goes: the levels of a raid from the top to the bottom.
    /// </summary>
    public sealed class RoguelikeRaidDef : AbstractDefinition
    {
        /// <summary>The only raid until the player can choose one.</summary>
        public const string DEFAULT_ID = "Raid_01";

        /// <summary>Ids of <see cref="RoguelikeLevelDef"/>, one for every depth. The descent of the last one ends the raid.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Levels;

        /// <summary>Id of a <see cref="RoguelikeQuestDef"/>. Null for a raid without a goal, such as the test raid.</summary>
        public string QuestId;
    }
}
