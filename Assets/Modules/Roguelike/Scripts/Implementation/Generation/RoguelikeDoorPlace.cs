using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    public readonly struct RoguelikeDoorPlace
    {
        public readonly Vector2Int Cell;

        /// <summary>Direction of the way through the door.</summary>
        public readonly Vector2Int Way;

        public RoguelikeDoorPlace(Vector2Int cell, Vector2Int way)
        {
            Cell = cell;
            Way = way;
        }
    }
}
