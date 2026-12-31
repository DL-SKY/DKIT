namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    public enum RoguelikePropertyKind
    {
        // Zero value means the JSON record does not set the kind.
        None = 0,
        Good = 1,

        /// <summary>A good one that is worth a curse.</summary>
        Strong = 2,
        Bad = 3,

        /// <summary>The worn item cannot be taken off.</summary>
        Curse = 4,
    }
}
