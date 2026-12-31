using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Kind of an enemy. A new enemy is a new record, code is needed only for a new way of fighting.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeEnemyDef : AbstractDefinition
    {
        /// <summary>Localization key of what the player calls it.</summary>
        public string Name;

        /// <summary>
        /// How dangerous it is: an even opponent for a hero of the same level. It is not the floor where the enemy lives.
        /// Only shown to the player, the rules do not use it.
        /// </summary>
        public int Level;

        public int MaxHealth;
        public int ArmorClass;
        public int AttackBonus;

        /// <summary>Dice and numbers like 2+d3. See <see cref="RoguelikeDamage"/>.</summary>
        public string Damage;

        /// <summary>Attack distance in cells. More than 1 is for shots along its own line.</summary>
        public int AttackRange;

        /// <summary>Texture of the flying shot, a path from a Resources folder. Null for a blow.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Shot;

        /// <summary>Steps back when the hero comes close.</summary>
        public bool KeepsDistance;

        /// <summary>Damage of the strike shown a turn before. Null when the enemy has none.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string StrongDamage;

        /// <summary>Which action in close combat prepares the strong strike.</summary>
        public int StrongEvery;

        /// <summary>Status the hero may get from a common hit. Null for none.</summary>
        [JsonProperty(Required = Required.Default)]
        public string HitStatus;

        /// <summary>Percent to put <see cref="HitStatus"/> on with every common hit.</summary>
        [JsonProperty(Required = Required.Default)]
        public int HitStatusChance;

        /// <summary>Status the hero always gets from the strong strike. Null for none.</summary>
        [JsonProperty(Required = Required.Default)]
        public string StrongStatus;

        /// <summary>Damage of a common attack while the enemy is enraged. Null when it has no rage.</summary>
        [JsonProperty(Required = Required.Default)]
        public string RageDamage;

        /// <summary>The enemy is enraged while its health is below this percent.</summary>
        [JsonProperty(Required = Required.Default)]
        public int RageHealth;

        /// <summary>Health it restores at the end of every turn. Zero for none.</summary>
        [JsonProperty(Required = Required.Default)]
        public int HealPerTurn;

        /// <summary>Statuses that stop <see cref="HealPerTurn"/>. Null when nothing stops it.</summary>
        [JsonProperty(Required = Required.Default)]
        public List<string> HealStoppedBy;

        /// <summary>Percent of the damage that a hit does to the sleeping enemy. Zero when the sleep does not protect.</summary>
        [JsonProperty(Required = Required.Default)]
        public int AsleepDamage;

        /// <summary>Every this turn of a chase gives an extra action. Zero for none.</summary>
        public int ExtraActionEvery;

        /// <summary>What it does when the level appears.</summary>
        public RoguelikeEnemyMood StartMood;

        /// <summary>Percent to wake up every turn next to the hero.</summary>
        public int WakeChance;

        /// <summary>How far it sees, in cells.</summary>
        public int SightRange;

        /// <summary>Turns spent around the last place of the lost hero.</summary>
        public int SearchTurns;

        /// <summary>What the hero gets for its death.</summary>
        public int Experience;

        /// <summary>Percent to leave a thing from the list of the level.</summary>
        public int DropChance;

        /// <summary>Gold it leaves, dice and numbers. Null when it has none.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Gold;

        /// <summary>Path from a Resources folder, without an extension.</summary>
        public string Sprite;

        /// <summary>From the feet to the lowest sign above the enemy, in pixels of the picture. It must be over the head.</summary>
        public int SignHeight;
    }
}
