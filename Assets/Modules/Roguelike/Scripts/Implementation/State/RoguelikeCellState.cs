using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Cell position in a save. Vector2Int is not used: its computed properties would get into the file.
    /// </summary>
    public struct RoguelikeCellState
    {
        public int X;
        public int Y;

        public static RoguelikeCellState From(Vector2Int cell)
        {
            return new RoguelikeCellState { X = cell.x, Y = cell.y };
        }

        public Vector2Int ToVector()
        {
            return new Vector2Int(X, Y);
        }
    }
}
