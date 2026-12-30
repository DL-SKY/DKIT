using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Active skill with the numbers of its owner.
    /// </summary>
    public sealed class RoguelikeSkillStats
    {
        public RoguelikeSkillDef Definition;
        public int AttackBonus;

        /// <summary>Turns to wait after the use, with the bonuses of the owner.</summary>
        public int Cooldown;

        /// <summary>Damage of the skill itself or of the first held weapon.</summary>
        public RoguelikeDamage Damage;

        /// <summary>Id of the item spent by one use. Null when nothing is spent.</summary>
        public string Ammo;

        /// <summary>The held weapon fits the skill.</summary>
        public bool IsWeaponRight;
    }
}
