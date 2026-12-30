using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    public static class RoguelikeDirections
    {
        private const int COUNT = 4;

        /// <summary>Offset to the next cell of the map.</summary>
        public static Vector2Int ToOffset(this RoguelikeDirection direction)
        {
            return RoguelikeGridPaths.DIRECTIONS[(int)direction];
        }

        /// <param name="quarters">Turns by 90 degrees clockwise, from 0 to 3.</param>
        public static RoguelikeDirection Turn(this RoguelikeDirection direction, int quarters)
        {
            return (RoguelikeDirection)(((int)direction + quarters) % COUNT);
        }
    }
}
