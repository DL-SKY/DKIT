using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    public sealed class RoguelikeLevelConnectionState
    {
        public int FirstRoom;
        public int SecondRoom;
        public List<RoguelikeCellState> Corridor;
    }
}
