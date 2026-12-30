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

        /// <summary>The list is replaced as a whole when a secret wall opens and becomes floor.</summary>
        public List<string> Rows;

        /// <summary>Cells of the map known to the player. See <see cref="Raid.RoguelikeExploration"/>.</summary>
        public List<string> Explored;

        public List<RoguelikeLevelRoomState> Rooms;
        public List<RoguelikeLevelConnectionState> Connections;
    }
}
