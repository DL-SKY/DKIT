namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// What the player sees about the enemy before an attack.
    /// </summary>
    public readonly struct RoguelikeTarget
    {
        /// <summary>See <see cref="State.RoguelikeEnemyState.Id"/>.</summary>
        public readonly int Id;

        public readonly int Health;
        public readonly int MaxHealth;
        public readonly int HitPercent;

        /// <summary>The real chance may be another: a worn item has unknown properties.</summary>
        public readonly bool IsHitUnsure;

        /// <summary>The weapon reaches it. Otherwise only a skill does.</summary>
        public readonly bool CanAttack;

        public RoguelikeTarget(int id, int health, int maxHealth, int hitPercent, bool isHitUnsure, bool canAttack)
        {
            Id = id;
            Health = health;
            MaxHealth = maxHealth;
            HitPercent = hitPercent;
            IsHitUnsure = isHitUnsure;
            CanAttack = canAttack;
        }
    }
}
