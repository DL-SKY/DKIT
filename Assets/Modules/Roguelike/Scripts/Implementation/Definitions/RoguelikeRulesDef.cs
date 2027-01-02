using System;
using System.Collections.Generic;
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

        /// <summary>What a found item with properties gets, see <see cref="RoguelikeLootDef.PropertyChance"/>.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<RoguelikePropertySetDef> PropertySets;

        /// <summary>Percent per turn to learn one property of a worn item, before the magic of the hero.</summary>
        [JsonProperty(Required = Required.Always)]
        public int LearnChance;

        /// <summary>The chance is never lower, whatever the magic is.</summary>
        [JsonProperty(Required = Required.Always)]
        public int MinLearnChance;

        /// <summary>Gold for taking a curse off one worn item at home. Unused while gold does not take a curse off.</summary>
        [JsonProperty(Required = Required.Always)]
        public int CurseRemovalPrice;

        /// <summary>Milliseconds while an important button does not work, see ButtonTimer. Zero turns the countdown off.</summary>
        [JsonProperty(Required = Required.Always)]
        public int ButtonTimerMs;

        /// <summary>Milliseconds of holding a button or an enemy until the information is shown.</summary>
        [JsonProperty(Required = Required.Always)]
        public int LongPressMs;

        /// <summary>
        /// Hit penalties of a paired attack, as positive numbers subtracted from the attack bonus.
        /// The first strike has 0. A later strike than the list uses the last number.
        /// </summary>
        [JsonProperty(Required = Required.Always)]
        public List<int> PairedHitPenalties;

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
                && PropertySets != null
                && PropertySets.TrueForAll(set => set?.Kinds != null && set.Weight >= 0)
                && CurseRemovalPrice >= 0
                && ButtonTimerMs >= 0
                && LongPressMs > 0
                && PairedHitPenalties != null
                && PairedHitPenalties.Count > 0
                && PairedHitPenalties[0] == 0
                && PairedHitPenalties.TrueForAll(penalty => penalty >= 0)
                && Unarmed != null
                && !Unarmed.Paired
                && RoguelikeDamage.TryParse(Unarmed.Damage, out _, out _);
        }

        /// <summary>Penalty of the strike with this index. The first strike is 0. After the list the last number is used.</summary>
        public int GetPairedHitPenalty(int strikeIndex)
        {
            if (PairedHitPenalties == null || PairedHitPenalties.Count == 0)
                return 0;

            int index = Math.Min(Math.Max(strikeIndex, 0), PairedHitPenalties.Count - 1);
            return PairedHitPenalties[index];
        }

        public int GetCritChance(int luck)
        {
            return Math.Min(MinCritChance + CritChancePerLuck * Math.Max(luck, 0), MaxCritChance);
        }

        /// <summary>Percent per turn to learn one property of a worn item.</summary>
        public int GetLearnChance(int magic)
        {
            return Math.Min(Math.Max(LearnChance + magic, MinLearnChance), 100);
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
