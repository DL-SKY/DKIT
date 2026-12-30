using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Class of a character. Every field is required: a record without one of them does not load.
    /// </summary>
    public sealed class RoguelikeClassDef : AbstractDefinition
    {
        /// <summary>Stats at the first level.</summary>
        [JsonProperty(Required = Required.Always)]
        public RoguelikeStatsDef Stats;

        /// <summary>Health at the first level.</summary>
        [JsonProperty(Required = Required.Always)]
        public int MaxHealth;

        [JsonProperty(Required = Required.Always)]
        public int HealthPerLevel;

        /// <summary>Armor class before stats and items.</summary>
        [JsonProperty(Required = Required.Always)]
        public int BaseArmorClass;

        /// <summary>The order matters: each one takes the first free slots that fit it.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<RoguelikeStartingItemDef> StartingItems;

        /// <summary>Ids of skills known from the first level.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Skills;

        /// <summary>Levels after the first one, in order.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<RoguelikeClassLevelDef> Levels;

        /// <summary>Localization key of what the player calls it.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Name;
    }
}
