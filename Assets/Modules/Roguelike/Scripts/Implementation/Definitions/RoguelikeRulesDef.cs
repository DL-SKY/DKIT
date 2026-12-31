using System;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Single record with common numbers of the game. The game does not start without it.
    /// </summary>
    public sealed class RoguelikeRulesDef : AbstractDefinition
    {
        /// <summary>Backpack size before the strength.</summary>
        [JsonProperty(Required = Required.Always)]
        public int BackpackSlots;

        /// <summary>Percent of critical hits without luck.</summary>
        [JsonProperty(Required = Required.Always)]
        public int MinCritChance;

        /// <summary>Percent for every point of luck.</summary>
        [JsonProperty(Required = Required.Always)]
        public int CritChancePerLuck;

        [JsonProperty(Required = Required.Always)]
        public int MaxCritChance;

        /// <summary>After this number of misses in a row the next attack of the hero always hits.</summary>
        [JsonProperty(Required = Required.Always)]
        public int MissesBeforeSureHit;

        /// <summary>How far the hero notices enemies and corridors for the map, in cells.</summary>
        [JsonProperty(Required = Required.Always)]
        public int SightRange;

        /// <summary>Percent for a spent piece of ammo to stay in the cell of the target. Perks add to it.</summary>
        [JsonProperty(Required = Required.Always)]
        public int AmmoLeftChance;

        /// <summary>Every point of luck makes rare things more frequent by this percent of their weight.</summary>
        [JsonProperty(Required = Required.Always)]
        public int RareChancePerLuck;

        /// <summary>Bonuses never make a cooldown shorter than this. Half of the cooldown is the other limit.</summary>
        [JsonProperty(Required = Required.Always)]
        public int MinCooldown;

        /// <summary>How many perks are offered at once.</summary>
        [JsonProperty(Required = Required.Always)]
        public int PerkChoiceCount;

        /// <summary>How many characters the player may have.</summary>
        [JsonProperty(Required = Required.Always)]
        public int CharacterSlots;

        /// <summary>How many free candidates wait in the main menu after a raid.</summary>
        [JsonProperty(Required = Required.Always)]
        public int CandidateCount;

        /// <summary>Cells of the common inventory.</summary>
        [JsonProperty(Required = Required.Always)]
        public int StashSize;

        /// <summary>Milliseconds while an important button does not work, see ButtonTimer. Zero turns the countdown off.</summary>
        [JsonProperty(Required = Required.Always)]
        public int ButtonTimerMs;

        /// <summary>Milliseconds of holding a button or an enemy until the information is shown.</summary>
        [JsonProperty(Required = Required.Always)]
        public int LongPressMs;

        /// <summary>Attack of a hero without a weapon.</summary>
        [JsonProperty(Required = Required.Always)]
        public RoguelikeWeaponDef Unarmed;

        public bool IsUsable()
        {
            return BackpackSlots > 0
                && MinCritChance >= 0
                && CritChancePerLuck >= 0
                && MaxCritChance >= MinCritChance
                && MaxCritChance <= 100
                && MissesBeforeSureHit > 0
                && SightRange > 0
                && RareChancePerLuck >= 0
                && PerkChoiceCount > 0
                && CharacterSlots > 0
                && CandidateCount > 0
                && StashSize > 0
                && ButtonTimerMs >= 0
                && LongPressMs > 0
                && RoguelikeDamage.TryParse(Unarmed.Damage, out _, out _);
        }

        public int GetCritChance(int luck)
        {
            return Math.Min(MinCritChance + CritChancePerLuck * Math.Max(luck, 0), MaxCritChance);
        }

        /// <param name="cut">Turns taken away by bonuses.</param>
        public int GetCooldown(int cooldown, int cut)
        {
            int limit = Math.Max((cooldown + 1) / 2, MinCooldown);
            return Math.Min(Math.Max(cooldown - cut, limit), cooldown);
        }

        public int GetBackpackSize(int strength)
        {
            return BackpackSlots + strength;
        }
    }
}
