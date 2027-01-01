using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Attack with one held weapon. Bare hands have no item.
    /// </summary>
    public sealed class RoguelikeWeaponStats
    {
        public string ItemUid;
        public string ItemId;
        public RoguelikeWeaponKind Kind;
        public string Ammo;
        public int AmmoPerShot;
        public string Shot;
        public int AttackBonus;
        public int Range;
        public RoguelikeDamage Damage;

        /// <summary>Taken from the weapon definition. Bare hands are never paired.</summary>
        public bool Paired;
    }
}
