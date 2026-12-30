using System;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Attack roll: d20 and the attack bonus against the armor class. 1 always misses and 20 always hits.
    /// </summary>
    public readonly struct RoguelikeAttack
    {
        private const int DIE = 20;
        private const int PERCENT = 100;
        private const int CRIT_MULTIPLIER = 2;

        public readonly bool IsHit;
        public readonly bool IsCritical;
        public readonly int Damage;

        private RoguelikeAttack(bool isCritical, int damage)
        {
            IsHit = true;
            IsCritical = isCritical;
            Damage = damage;
        }

        /// <param name="critChance">Percent. It is rolled separately, after a hit.</param>
        /// <param name="isSureHit">The attack cannot miss.</param>
        public static RoguelikeAttack Roll(
            RoguelikeRandom random,
            int attackBonus,
            int armorClass,
            RoguelikeDamage damage,
            int critChance,
            bool isSureHit)
        {
            if (!isSureHit && random.Range(1, DIE) < GetNeededRoll(attackBonus, armorClass))
                return default;

            bool isCritical = random.Next(PERCENT) < critChance;
            return new RoguelikeAttack(isCritical, damage.Roll(random) * (isCritical ? CRIT_MULTIPLIER : 1));
        }

        /// <summary>The same chance that <see cref="Roll"/> has.</summary>
        public static int GetHitPercent(int attackBonus, int armorClass)
        {
            return (DIE + 1 - GetNeededRoll(attackBonus, armorClass)) * PERCENT / DIE;
        }

        private static int GetNeededRoll(int attackBonus, int armorClass)
        {
            return Math.Max(2, Math.Min(armorClass - attackBonus, DIE));
        }
    }
}
