using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Active skill of a hero. It spends a turn like an attack.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeSkillDef : AbstractDefinition
    {
        /// <summary>Localization key, the same as the description.</summary>
        public string Name;

        /// <summary>What it does, without numbers: the window adds them.</summary>
        public string Description;

        /// <summary>Picture of the button, a path from a Resources folder without an extension.</summary>
        public string Sprite;

        /// <summary>Turns to wait after the use.</summary>
        public int Cooldown;

        public RoguelikeSkillShape Shape;

        /// <summary>Distance in cells. <see cref="RoguelikeSkillShape.FrontRow"/> is always next to the hero.</summary>
        public int Range;

        /// <summary>Attacks in one use. When a target dies, the next one goes to another. More than one only for a skill with a target.</summary>
        public int Shots;

        /// <summary>Null when the skill hits with the weapon: its damage, its hit chance and its ammo. Also null for a skill that hits nobody.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Damage;

        /// <summary>
        /// How many pieces of ammo of the weapon one use spends. Only for a skill with its own damage and a weapon kind:
        /// a skill that hits with the weapon spends what the weapon does. Zero when nothing is spent.
        /// </summary>
        [JsonProperty(Required = Required.Default)]
        public int AmmoPerShot;

        /// <summary>Stats for the hit chance, the highest one is used. Only for a skill with its own damage.</summary>
        public List<RoguelikeStat> AttackStats;

        public bool IsSureHit;

        /// <summary>The skill uses the first held weapon of these kinds. An empty list takes the first held weapon.</summary>
        public List<RoguelikeWeaponKind> WeaponKinds;

        /// <summary>Id of the status that a hit puts on the enemy. Null when there is none.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Status;

        /// <summary>Dice like 2+d4 that the hero restores. A skill that attacks heals only after a hit. Null when it does not heal.</summary>
        [JsonProperty(Required = Required.Default)]
        public string Heal;

        /// <summary>The skill heals only up to this percent of the whole health. Only together with <see cref="Heal"/>.</summary>
        [JsonProperty(Required = Required.Default)]
        public int HealLimit;

        /// <summary>Id of the status that the hero gets, whether the attack hits or not. Null when there is none.</summary>
        [JsonProperty(Required = Required.Default)]
        public string SelfStatus;

        /// <summary>The skill does not raise the health above it.</summary>
        public int GetHealLimit(int maxHealth)
        {
            return maxHealth * HealLimit / 100;
        }

        /// <summary>
        /// How many cells the hero jumps back after the attack, whether it hits or not. A wall, a closed door or an enemy makes the jump shorter.
        /// Zero when the hero stays.
        /// </summary>
        [JsonProperty(Required = Required.Default)]
        public int Retreat;

        /// <summary>Texture of the flying shot, a path from a Resources folder. Null for a blow.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Shot;
    }
}
