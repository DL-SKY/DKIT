namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    public enum RoguelikeSlotType
    {
        // Zero value means the JSON record does not set the type.
        None = 0,
        Hand = 1,
        Body = 2,
        Head = 3,
        Feet = 4,

        /// <summary>A race has as many of them as hands.</summary>
        Ring = 5,
    }
}
