using System.Collections.Generic;
using System.Linq;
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

        /// <summary>Ids of skills that come with the level besides the reward. Null when there are none.</summary>
        [JsonProperty(Required = Required.Default)]
        public List<string> ExtraSkills;

        /// <summary>All the skills of the level, the reward first.</summary>
        public IEnumerable<string> GetSkills()
        {
            IEnumerable<string> extra = ExtraSkills ?? Enumerable.Empty<string>();
            return Reward == RoguelikeRewardKind.Skill ? extra.Prepend(RewardId) : extra;
        }
    }
}
