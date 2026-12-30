namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    public enum RoguelikeHeroMoveKind
    {
        /// <summary>The way is closed. Nothing has changed and no turn is spent.</summary>
        Blocked,

        /// <summary>Spends a turn.</summary>
        Step,

        /// <summary>Does not spend a turn.</summary>
        Turn,
    }
}
