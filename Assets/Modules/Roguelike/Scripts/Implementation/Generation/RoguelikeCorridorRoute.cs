using System.Collections.Generic;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Way out of a passage: cells to dig, where the other passage must be and which way it must look.
    /// </summary>
    public sealed class RoguelikeCorridorRoute
    {
        public const int MAX_LENGTH = 6;

        public List<Vector2Int> Cells { get; } = new List<Vector2Int>();
        public Vector2Int EndPassage { get; private set; }
        public Vector2Int EndOutward { get; private set; }

        private RoguelikeCorridorRoute()
        {
        }

        /// <summary>Zero length puts the passages side by side.</summary>
        public static RoguelikeCorridorRoute CreateStraight(RoguelikePassage from, int length)
        {
            RoguelikeCorridorRoute route = new RoguelikeCorridorRoute();
            Vector2Int last = route.Dig(from.Cell, from.Outward, length);
            route.EndPassage = last + from.Outward;
            route.EndOutward = -from.Outward;
            return route;
        }

        /// <summary>
        /// Goes <paramref name="before"/> cells out of the passage, turns, then goes <paramref name="after"/> cells.
        /// </summary>
        public static RoguelikeCorridorRoute CreateTurn(RoguelikePassage from, Vector2Int side, int before, int after)
        {
            RoguelikeCorridorRoute route = new RoguelikeCorridorRoute();
            Vector2Int corner = route.Dig(from.Cell, from.Outward, before);
            Vector2Int last = route.Dig(corner, side, after);
            route.EndPassage = last + side;
            route.EndOutward = -side;
            return route;
        }

        /// <summary>
        /// Returns null when the passages cannot be linked by a short corridor with at most one turn.
        /// </summary>
        public static RoguelikeCorridorRoute FindBetween(RoguelikePassage from, RoguelikePassage to)
        {
            Vector2Int delta = to.Cell - from.Cell;
            int forward = Dot(delta, from.Outward);
            if (to.Outward == -from.Outward)
            {
                int length = forward - 1;
                bool isAligned = delta == from.Outward * forward;
                return isAligned && length >= 0 && length <= MAX_LENGTH ? CreateStraight(from, length) : null;
            }

            if (to.Outward == from.Outward)
                return null;

            Vector2Int side = -to.Outward;
            int after = Dot(delta, side) - 1;
            return forward >= 1 && after >= 0 && forward + after <= MAX_LENGTH ? CreateTurn(from, side, forward, after) : null;
        }

        private Vector2Int Dig(Vector2Int from, Vector2Int direction, int length)
        {
            Vector2Int cell = from;
            for (int i = 0; i < length; i++)
            {
                cell += direction;
                Cells.Add(cell);
            }

            return cell;
        }

        private static int Dot(Vector2Int left, Vector2Int right)
        {
            return left.x * right.x + left.y * right.y;
        }
    }
}
