using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Active skill with the numbers of its owner. The owner knows it or wears an item with it.
    /// </summary>
    public sealed class RoguelikeSkillStats
    {
        public RoguelikeSkillDef Definition;
        public int AttackBonus;

        /// <summary>Uid of the worn item that gives the skill. Null when the owner knows it.</summary>
        public string ItemUid;

        /// <summary>Turns to wait after the use. The bonuses of the owner do not change the cooldown of an item.</summary>
        public int Cooldown;

        /// <summary>Damage of the skill itself or of the weapon it is used with.</summary>
        public RoguelikeDamage Damage;

        /// <summary>Id of the item spent by every shot. Null when nothing is spent.</summary>
        public string Ammo;

        /// <summary>How many pieces of <see cref="Ammo"/> one shot spends.</summary>
        public int AmmoPerShot;

        /// <summary>False when the fitting weapon is held, but its ammo is not enough for one shot.</summary>
        public bool HasAmmo;

        /// <summary>Uid of the weapon it is used with. Null for bare hands.</summary>
        public string WeaponUid;

        /// <summary>One of the held weapons fits the skill.</summary>
        public bool IsWeaponRight;
    }
}
