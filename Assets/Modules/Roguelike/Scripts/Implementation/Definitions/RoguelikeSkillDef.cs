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

        /// <summary>Null when the skill hits with the weapon: its damage, its hit chance and its ammo.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Damage;

        /// <summary>Stats for the hit chance, the highest one is used. Only for a skill with its own damage.</summary>
        public List<RoguelikeStat> AttackStats;

        public bool IsSureHit;

        /// <summary>The skill uses the first held weapon of these kinds. An empty list takes the first held weapon.</summary>
        public List<RoguelikeWeaponKind> WeaponKinds;

        /// <summary>Id of the status that a hit puts on the enemy. Null when there is none.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Status;

        /// <summary>Texture of the flying shot, a path from a Resources folder. Null for a blow.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Shot;
    }
}
