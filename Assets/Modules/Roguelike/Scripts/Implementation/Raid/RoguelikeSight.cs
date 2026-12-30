using System;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Who sees whom on the map. The answer is the same in both directions.
    /// </summary>
    public static class RoguelikeSight
    {
        /// <param name="range">In cells.</param>
        /// <param name="isOpaque">Walls and closed doors. The ends of the line are not asked.</param>
        public static bool CanSee(Vector2Int from, Vector2Int to, int range, Func<Vector2Int, bool> isOpaque)
        {
            return (to - from).sqrMagnitude <= range * range
                && (IsLineClear(from, to, isOpaque) || IsLineClear(to, from, isOpaque));
        }

        // Bresenham line. It rounds differently from different ends, so both lines are tried.
        private static bool IsLineClear(Vector2Int from, Vector2Int to, Func<Vector2Int, bool> isOpaque)
        {
            int width = Mathf.Abs(to.x - from.x);
            int height = Mathf.Abs(to.y - from.y);
            int stepX = Math.Sign(to.x - from.x);
            int stepY = Math.Sign(to.y - from.y);
            int error = width - height;
            Vector2Int cell = from;
            while (cell != to)
            {
                int doubled = error * 2;
                bool isStepX = doubled > -height;
                bool isStepY = doubled < width;

                // Nobody looks through the corner between two walls.
                if (isStepX && isStepY && isOpaque(cell + new Vector2Int(stepX, 0)) && isOpaque(cell + new Vector2Int(0, stepY)))
                    return false;

                if (isStepX)
                {
                    error -= height;
                    cell.x += stepX;
                }

                if (isStepY)
                {
                    error += width;
                    cell.y += stepY;
                }

                if (cell != to && isOpaque(cell))
                    return false;
            }

            return true;
        }
    }
}
