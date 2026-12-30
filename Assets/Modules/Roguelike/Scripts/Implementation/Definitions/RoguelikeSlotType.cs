namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    public enum RoguelikeSlotType
    {
        // Zero value means the JSON record does not set the type.
        None = 0,
        Hand = 1,
        Body = 2,

        /// <summary>Holds a stack of potions at hand.</summary>
        Belt = 3,
    }
}
