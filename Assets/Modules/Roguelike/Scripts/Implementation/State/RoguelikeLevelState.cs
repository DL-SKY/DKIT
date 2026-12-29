using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Saved level. The map itself is stored, so a changed room definition does not change a started raid.
    /// </summary>
    public sealed class RoguelikeLevelState
    {
        /// <summary>Id of the level definition. The scene takes the style from it.</summary>
        public string LevelId;

        /// <summary>For debugging only: the level is restored from <see cref="Rows"/>.</summary>
        public int Seed;

        public List<string> Rows;
        public List<RoguelikeLevelRoomState> Rooms;
        public List<RoguelikeLevelConnectionState> Connections;
    }
}
