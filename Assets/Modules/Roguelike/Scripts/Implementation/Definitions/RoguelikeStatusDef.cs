using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Temporary state of a hero or an enemy. The rules are the same for both.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeStatusDef : AbstractDefinition
    {
        /// <summary>Localization key. The text answers the question what is with the creature and begins with a small letter.</summary>
        public string Name;

        /// <summary>What it does, without numbers: the window takes them from the other fields.</summary>
        public string Description;

        /// <summary>Icon, a path from a Resources folder without an extension.</summary>
        public string Sprite;

        /// <summary>For a status that skips actions it is the number of skipped actions.</summary>
        public int Turns;

        /// <summary>Damage every turn, dice like 2+d3. Null when it does not hurt.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Damage;

        /// <summary>Added to the armor class while the status lasts.</summary>
        public int ArmorClass;

        /// <summary>Added to the attack rolls while the status lasts.</summary>
        [JsonProperty(Required = Required.Default)]
        public int AttackBonus;

        public bool SkipsAction;

        /// <summary>The creature stays in its cell, but may turn, attack and use skills that do not move it.</summary>
        [JsonProperty(Required = Required.Default)]
        public bool BlocksMovement;

        /// <summary>Status that comes after this one has run out. Null when there is none.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string NextStatus;

        /// <summary>The status is not put on a creature with any of these.</summary>
        public List<string> BlockedBy;
    }
}
