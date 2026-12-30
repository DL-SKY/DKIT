namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// What the player sees about the enemy before an attack.
    /// </summary>
    public readonly struct RoguelikeTarget
    {
        /// <summary>See <see cref="State.RoguelikeEnemyState.Id"/>.</summary>
        public readonly int Id;

        public readonly string Name;
        public readonly int Health;
        public readonly int MaxHealth;
        public readonly int HitPercent;

        /// <summary>The weapon reaches it. Otherwise only a skill does.</summary>
        public readonly bool CanAttack;

        public RoguelikeTarget(int id, string name, int health, int maxHealth, int hitPercent, bool canAttack)
        {
            Id = id;
            Name = name;
            Health = health;
            MaxHealth = maxHealth;
            HitPercent = hitPercent;
            CanAttack = canAttack;
        }
    }
}
