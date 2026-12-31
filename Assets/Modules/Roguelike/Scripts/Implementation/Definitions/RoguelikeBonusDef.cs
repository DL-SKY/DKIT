using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Constant numbers added to a character: by a perk or by a property of a worn item. Unused numbers are zero.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public abstract class RoguelikeBonusDef : AbstractDefinition
    {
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

        /// <summary>It heals only up to this percent of the whole health.</summary>
        public int HealLimit;

        public bool IsEmpty()
        {
            return Stats.Strength == 0 && Stats.Dexterity == 0 && Stats.Magic == 0 && Stats.Luck == 0
                && MaxHealth == 0 && ArmorClass == 0 && BackpackSlots == 0 && CooldownCut == 0
                && AmmoLeftChance == 0 && CritChance == 0 && HealEvery == 0;
        }
    }
}
