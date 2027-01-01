using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    public sealed class RoguelikeChestState
    {
        public RoguelikeCellState Cell;
        public bool IsOpen;

        /// <summary>The chest of a finished raid quest. Its content comes from the raid, not from a new roll.</summary>
        public bool IsReward;

        /// <summary>Things that had no place even on the floor. Before the opening it is empty: the content is chosen at that moment.</summary>
        public List<RoguelikeItemState> Items = new List<RoguelikeItemState>();
    }
}
