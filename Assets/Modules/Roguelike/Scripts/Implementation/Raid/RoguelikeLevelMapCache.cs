using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Converts a saved level once. The rows of a level are replaced as a whole when a secret wall opens.
    /// </summary>
    public sealed class RoguelikeLevelMapCache
    {
        private List<string> _rows;
        private RoguelikeLevelMap _map;

        public RoguelikeLevelMap Get(RoguelikeLevelState state)
        {
            if (_map == null || _rows != state.Rows)
            {
                _rows = state.Rows;
                _map = new RoguelikeLevelMap(RoguelikeLevelStateMapper.ToLevel(state));
            }

            return _map;
        }
    }
}
