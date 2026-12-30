namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// In what condition the player has gone down or home.
    /// </summary>
    public sealed class RoguelikeRaidChoice
    {
        public bool IsHome;

        /// <summary>All levels are passed, there was nothing to choose.</summary>
        public bool IsLastLevel;

        public int Depth;
        public int Turn;
        public int Health;
        public int MaxHealth;
        public int HealingPotions;
        public int CooldownPotions;
    }
}
