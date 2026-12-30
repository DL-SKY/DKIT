using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Next level of a class.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeClassLevelDef
    {
        /// <summary>All the experience needed for the level, from the first one.</summary>
        public int Experience;

        public RoguelikeRewardKind Reward;

        /// <summary>Id of the perk or of the skill. Null when the player chooses.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string RewardId;
    }
}
