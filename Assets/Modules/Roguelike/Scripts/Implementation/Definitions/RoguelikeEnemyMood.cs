namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    public enum RoguelikeEnemyMood
    {
        None = 0,

        /// <summary>Does nothing until it wakes up.</summary>
        Asleep = 1,

        /// <summary>Stays in place until it sees the hero.</summary>
        OnGuard = 2,

        /// <summary>Goes after the hero or looks for the lost one. It is never a start mood.</summary>
        Chasing = 3,
    }
}
