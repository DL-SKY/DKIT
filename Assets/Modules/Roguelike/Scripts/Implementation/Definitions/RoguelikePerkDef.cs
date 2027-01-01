using System.Collections.Generic;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Constant bonus of a character.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikePerkDef : RoguelikeBonusDef
    {
        /// <summary>Localization key, the same as the description.</summary>
        public string Name;
        public string Description;

        /// <summary>Icon, a path from a Resources folder without an extension.</summary>
        public string Sprite;

        /// <summary>How often it is offered compared to the others. Zero for a perk that only a race or a class gives.</summary>
        public int Weight;

        /// <summary>Not offered before this level of the character.</summary>
        public int MinLevel;

        /// <summary>Classes that may take it. Empty for all of them.</summary>
        public List<string> Classes;

        /// <summary>
        /// Health added for each character level, including the first. Optional: without it the perk gives none.
        /// Negative values are a penalty. Multiplied by <c>character.Level</c>, not by levels after the first.
        /// </summary>
        [JsonProperty(Required = Required.Default)]
        public int AdditionalHealthPerLevel;
    }
}
