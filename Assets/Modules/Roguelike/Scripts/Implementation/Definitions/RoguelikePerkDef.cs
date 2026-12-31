using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Constant bonus of a character. Unused numbers are zero.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikePerkDef : AbstractDefinition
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

        public RoguelikeStatsDef Stats;
        public int MaxHealth;
        public int ArmorClass;
        public int BackpackSlots;

        /// <summary>Turns taken from the cooldown of every skill. See <see cref="RoguelikeRulesDef.GetCooldown"/>.</summary>
        public int CooldownCut;

        /// <summary>Percents added to <see cref="RoguelikeItemDef.AmmoLeftChance"/> of ammo that may stay at all.</summary>
        public int AmmoLeftChance;

        /// <summary>Percents added to the chance of a critical hit.</summary>
        [JsonProperty(Required = Required.Default)]
        public int CritChance;

        /// <summary>Heals once in this number of turns. Zero for no healing.</summary>
        public int HealEvery;

        public int HealAmount;

        /// <summary>The perk heals only up to this percent of the whole health.</summary>
        public int HealLimit;
    }
}
