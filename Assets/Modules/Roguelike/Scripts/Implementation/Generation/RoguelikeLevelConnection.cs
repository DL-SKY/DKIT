using System.Collections.Generic;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Link between two rooms, by their indexes in <see cref="RoguelikeLevel.Rooms"/>.
    /// </summary>
    public sealed class RoguelikeLevelConnection
    {
        public int FirstRoom { get; }
        public int SecondRoom { get; }

        /// <summary>Empty when the rooms stand side by side.</summary>
        public IReadOnlyList<Vector2Int> Corridor { get; }

        public RoguelikeLevelConnection(int firstRoom, int secondRoom, IReadOnlyList<Vector2Int> corridor)
        {
            FirstRoom = firstRoom;
            SecondRoom = secondRoom;
            Corridor = corridor;
        }
    }
}
