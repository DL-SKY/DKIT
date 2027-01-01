namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// One row of the window where the player chooses what to apply an item to.
    /// </summary>
    public readonly struct RoguelikeItemTargetInfo
    {
        public readonly RoguelikeItemInfo Cell;
        public readonly string Name;

        /// <summary>Whose the thing is and whether it is worn.</summary>
        public readonly string Place;

        public RoguelikeItemTargetInfo(RoguelikeItemInfo cell, string name, string place)
        {
            Cell = cell;
            Name = name;
            Place = place;
        }
    }
}
