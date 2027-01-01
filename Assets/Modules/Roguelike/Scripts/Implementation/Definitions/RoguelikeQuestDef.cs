using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Goal of a raid: what to find or whom to kill, and which reward it gives.
    /// </summary>
    public sealed class RoguelikeQuestDef : AbstractDefinition
    {
        [JsonProperty(Required = Required.Always)]
        public RoguelikeQuestKind Kind;

        /// <summary>Id of the artifact or of the boss.</summary>
        [JsonProperty(Required = Required.Always)]
        public string TargetId;

        /// <summary>Id of a <see cref="RoguelikeQuestRewardDef"/>.</summary>
        [JsonProperty(Required = Required.Always)]
        public string RewardId;
    }
}
