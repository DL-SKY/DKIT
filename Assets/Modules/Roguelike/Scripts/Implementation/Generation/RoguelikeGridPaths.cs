using System;
using System.Collections.Generic;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Walking distances on a grid without diagonal steps.
    /// </summary>
    public static class RoguelikeGridPaths
    {
        /// <summary>Y grows down, as rows of a matrix do.</summary>
        public static readonly IReadOnlyList<Vector2Int> DIRECTIONS = new[]
        {
            new Vector2Int(0, -1),
            new Vector2Int(1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(-1, 0),
        };

        /// <summary>
        /// Steps from the start to every reachable cell.
        /// </summary>
        public static Dictionary<Vector2Int, int> GetDistances(Vector2Int start, Func<Vector2Int, bool> isOpen)
        {
            return GetDistances(start, isOpen, DIRECTIONS);
        }

        /// <summary>
        /// Steps from the start to every reachable cell. The order of <paramref name="directions"/> decides ties at the same distance.
        /// </summary>
        public static Dictionary<Vector2Int, int> GetDistances(
            Vector2Int start, Func<Vector2Int, bool> isOpen, IReadOnlyList<Vector2Int> directions)
        {
            Dictionary<Vector2Int, int> distances = new Dictionary<Vector2Int, int> { [start] = 0 };
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = cell + direction;
                    if (distances.ContainsKey(next) || !isOpen(next))
                        continue;

                    distances[next] = distances[cell] + 1;
                    queue.Enqueue(next);
                }
            }

            return distances;
        }
    }
}
