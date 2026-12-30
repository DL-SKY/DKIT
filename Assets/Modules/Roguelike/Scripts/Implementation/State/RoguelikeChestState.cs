using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    public sealed class RoguelikeChestState
    {
        public RoguelikeCellState Cell;
        public bool IsOpen;

        /// <summary>Things that had no place even on the floor. Before the opening it is empty: the content is chosen at that moment.</summary>
        public List<RoguelikeItemState> Items = new List<RoguelikeItemState>();
    }
}
