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

        /// <summary>Id of the item spent by every shot. Null when nothing is spent. The damage depends only on the weapon.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Ammo;

        /// <summary>How many pieces of <see cref="Ammo"/> one shot spends. Zero without ammo.</summary>
        public int AmmoPerShot;

        /// <summary>Texture of the flying shot, a path from a Resources folder. Null for a blow.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Shot;

        /// <summary>An attack with this weapon also strikes with every other worn paired weapon. Missing or false is ordinary.</summary>
        [JsonProperty(Required = Required.Default)]
        public bool Paired;
    }
}
