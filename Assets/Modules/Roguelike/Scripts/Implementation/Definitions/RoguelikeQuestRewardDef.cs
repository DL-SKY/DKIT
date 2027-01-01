using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// What the reward chest of a raid quest holds. The list is rolled when the raid starts.
    /// </summary>
    public sealed class RoguelikeQuestRewardDef : AbstractDefinition
    {
        [JsonProperty(Required = Required.Always)]
        public int Gold;

        /// <summary>Always in the chest, one record per stack.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<RoguelikeStartingItemDef> SureItems;

        [JsonProperty(Required = Required.Always)]
        public int MinBonusItems;

        [JsonProperty(Required = Required.Always)]
        public int MaxBonusItems;

        [JsonProperty(Required = Required.Always)]
        public int MinProperties;

        [JsonProperty(Required = Required.Always)]
        public int MaxProperties;

        /// <summary>Wearable items that may get good properties.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> BonusItems;
    }
}
