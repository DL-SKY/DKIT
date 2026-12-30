using System.Collections.Generic;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Attack of a weapon.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeWeaponDef
    {
        /// <summary>Dice and numbers like 2+d3. See <see cref="RoguelikeDamage"/>.</summary>
        public string Damage;

        /// <summary>Stats for the hit chance. The highest one is used.</summary>
        public List<RoguelikeStat> AttackStats;

        /// <summary>Attack distance in cells.</summary>
        public int Range;

        public RoguelikeWeaponKind Kind;

        /// <summary>Id of the item spent by every attack. Null when nothing is spent.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Ammo;

        /// <summary>Texture of the flying shot, a path from a Resources folder. Null for a blow.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Shot;
    }
}
