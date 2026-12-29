using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Passage of a room matrix or of a placed room, depending on whose coordinates <see cref="Cell"/> uses.
    /// </summary>
    public readonly struct RoguelikePassage
    {
        public readonly Vector2Int Cell;

        /// <summary>Direction out of the room.</summary>
        public readonly Vector2Int Outward;

        public readonly int RoomIndex;

        public RoguelikePassage(Vector2Int cell, Vector2Int outward, int roomIndex)
        {
            Cell = cell;
            Outward = outward;
            RoomIndex = roomIndex;
        }

        public static List<RoguelikePassage> FindAll(IReadOnlyList<string> rows, Vector2Int origin, int roomIndex)
        {
            List<RoguelikePassage> passages = new List<RoguelikePassage>();
            for (int y = 0; y < rows.Count; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    if (RoguelikeRoomSymbols.IsPassage(rows[y][x]))
                        passages.Add(new RoguelikePassage(origin + new Vector2Int(x, y), GetOutward(rows, x, y), roomIndex));
                }
            }

            return passages;
        }

        // Valid rooms keep passages on the border and out of corners, so one side always matches.
        private static Vector2Int GetOutward(IReadOnlyList<string> rows, int x, int y)
        {
            if (y == 0)
                return new Vector2Int(0, -1);

            if (y == rows.Count - 1)
                return new Vector2Int(0, 1);

            return x == 0 ? new Vector2Int(-1, 0) : new Vector2Int(1, 0);
        }
    }
}
