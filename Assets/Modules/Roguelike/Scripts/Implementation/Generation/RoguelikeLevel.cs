using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Generated level. Uses <see cref="RoguelikeRoomSymbols"/>, but only connected passages remain:
    /// they are <see cref="RoguelikeRoomSymbols.REQUIRED_PASSAGE"/>, unused ones are walls.
    /// Places of enemies, items, traps and NPC are still symbols, their content is chosen later.
    /// </summary>
    public sealed class RoguelikeLevel
    {
        public IReadOnlyList<string> Rows { get; }
        public IReadOnlyList<RoguelikeLevelRoom> Rooms { get; }
        public IReadOnlyList<RoguelikeLevelConnection> Connections { get; }

        /// <summary>Corridor and secret rooms are not included.</summary>
        public int MainRoomCount => RoguelikeRoomLinks.CountMainRooms(Rooms);

        public int Width => Rows.Count == 0 ? 0 : Rows[0].Length;
        public int Height => Rows.Count;

        /// <summary>Connections above the minimum that links all rooms.</summary>
        public int LoopCount => Connections.Count - (Rooms.Count - 1);

        public RoguelikeLevel(
            IReadOnlyList<string> rows,
            IReadOnlyList<RoguelikeLevelRoom> rooms,
            IReadOnlyList<RoguelikeLevelConnection> connections)
        {
            Rows = rows;
            Rooms = rooms;
            Connections = connections;
        }

        /// <summary>Cells outside the matrix are void.</summary>
        public char GetSymbol(Vector2Int cell)
        {
            bool isInside = cell.y >= 0 && cell.y < Height && cell.x >= 0 && cell.x < Width;
            return isInside ? Rows[cell.y][cell.x] : RoguelikeRoomSymbols.VOID;
        }

        public bool IsWalkable(Vector2Int cell, bool isSecretWallOpen)
        {
            char symbol = GetSymbol(cell);
            return RoguelikeRoomSymbols.IsFloor(symbol)
                || symbol == RoguelikeRoomSymbols.REQUIRED_PASSAGE
                || (isSecretWallOpen && symbol == RoguelikeRoomSymbols.SECRET_WALL);
        }

        public List<Vector2Int> FindCells(char symbol)
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (Rows[y][x] == symbol)
                        cells.Add(new Vector2Int(x, y));
                }
            }

            return cells;
        }

        /// <summary>True when the cell belongs to a secret room matrix.</summary>
        public bool IsSecretRoomCell(Vector2Int cell)
        {
            foreach (RoguelikeLevelRoom room in Rooms)
            {
                if (room.Type == RoguelikeRoomType.Secret && room.Bounds.Contains(cell))
                    return true;
            }

            return false;
        }
    }
}
