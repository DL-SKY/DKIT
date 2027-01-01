namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    public enum RoguelikeQuestKind
    {
        // Zero value means the JSON record does not set the kind.
        None = 0,

        /// <summary>The hero must pick up the artifact.</summary>
        FindItem = 1,

        /// <summary>The hero must kill the boss.</summary>
        KillEnemy = 2,
    }
}
