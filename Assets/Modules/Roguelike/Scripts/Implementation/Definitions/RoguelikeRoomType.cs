namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    public enum RoguelikeRoomType
    {
        // Zero value means the JSON record does not set the type.
        None = 0,
        Normal = 1,
        Start = 2,
        Final = 3,
        Treasure = 4,
        Trader = 5,

        // Way between two rooms. It is not counted as a room of the level.
        Corridor = 6,

        /// <summary>Holds the goal of a raid quest. Required when a level lists it.</summary>
        Quest = 7,

        // Hidden room behind a secret wall. It is not counted as a room of the level.
        Secret = 8,
    }
}
