using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Where a map cell is in the world. Map rows go down, so a larger y is a smaller z.
    /// </summary>
    public static class RoguelikeLevelGeometry
    {
        public const float CELL_SIZE = 2f;
        public const float WALL_HEIGHT = 2f;
        public const float SHAFT_DEPTH = 2f;

        private const float EYE_HEIGHT = 1f;

        // The camera stands near the back edge of its cell: neighbour lines are seen better this way.
        private const float EYE_BACK_OFFSET = 0.9f;

        /// <summary>Center of the cell on the floor.</summary>
        public static Vector3 GetFloorCenter(Vector2Int cell)
        {
            return new Vector3(cell.x * CELL_SIZE, 0f, -cell.y * CELL_SIZE);
        }

        public static Vector3 GetDirection(Vector2Int mapDirection)
        {
            return new Vector3(mapDirection.x, 0f, -mapDirection.y);
        }

        public static Pose GetEyePose(Vector2Int cell, Vector2Int facing)
        {
            Vector3 forward = GetDirection(facing);
            Vector3 position = GetFloorCenter(cell) + Vector3.up * EYE_HEIGHT - forward * EYE_BACK_OFFSET;
            return new Pose(position, Quaternion.LookRotation(forward));
        }
    }
}
