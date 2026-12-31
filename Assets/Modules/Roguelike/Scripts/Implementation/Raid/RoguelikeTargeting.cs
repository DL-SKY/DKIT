using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Whom an attack or a skill can hit from the place where the attacker stands.
    /// </summary>
    public static class RoguelikeTargeting
    {
        // The cell right on the diagonal is closed: it is almost out of the frame.
        private const int FIRST_SIDE_CELL = 2;
        private const int NEIGHBOUR_SIGHT = 2;

        /// <summary>
        /// Enemies on the own line of the hero and on two lines beside it, the nearest first.
        /// A shot goes when the own line or the line of the target is free. Weapons with the range of 1 reach only the cell in front.
        /// </summary>
        public static List<RoguelikeEnemyState> FindTargets(RoguelikeRaidState raid, RoguelikeLevelMap map, int range)
        {
            Vector2Int cell = raid.Hero.Cell.ToVector();
            Vector2Int forward = raid.Hero.Facing.ToOffset();
            Vector2Int right = raid.Hero.Facing.Turn(1).ToOffset();
            return raid.Enemies
                .Select(enemy => new { Enemy = enemy, Offset = enemy.Cell.ToVector() - cell })
                .Select(item => new { item.Enemy, Ahead = Dot(item.Offset, forward), Side = Dot(item.Offset, right) })
                .Where(item => item.Ahead >= 1 && item.Ahead <= range && Mathf.Abs(item.Side) <= 1)
                .Where(item => item.Side == 0 || item.Ahead >= FIRST_SIDE_CELL)
                .Where(item => IsLineFree(raid, map, cell, forward, item.Ahead)
                    || (item.Side != 0 && IsLineFree(raid, map, cell + right * item.Side, forward, item.Ahead)))
                .Where(item => item.Side == 0 || map.CanSee(raid, cell, item.Enemy.Cell.ToVector(), range + 1))
                .OrderBy(item => item.Ahead)
                .ThenBy(item => Mathf.Abs(item.Side))
                .Select(item => item.Enemy)
                .ToList();
        }

        /// <summary>Whom the skill hits. The chosen enemy matters only for a skill with one target.</summary>
        /// <param name="targetId">Zero or an enemy that cannot be reached means the nearest one.</param>
        public static List<RoguelikeEnemyState> FindSkillTargets(RoguelikeRaidState raid, RoguelikeLevelMap map, RoguelikeSkillDef skill, int targetId)
        {
            switch (skill.Shape)
            {
                case RoguelikeSkillShape.Line:
                    return FindInLine(raid, map, skill.Range);
                case RoguelikeSkillShape.FrontRow:
                    return FindInFrontRow(raid, map);
                case RoguelikeSkillShape.Around:
                    return FindAround(raid, map);
                case RoguelikeSkillShape.Leap:
                case RoguelikeSkillShape.Self:
                    return new List<RoguelikeEnemyState>();
                case RoguelikeSkillShape.Burst:
                    return FindInBurst(raid, map, skill.Range, targetId);
                default:
                    List<RoguelikeEnemyState> targets = FindTargets(raid, map, skill.Range);
                    RoguelikeEnemyState target = Choose(targets, targetId);
                    return target == null ? targets : new List<RoguelikeEnemyState> { target };
            }
        }

        /// <summary>The player chooses whom the skill hits.</summary>
        public static bool HasChosenTarget(RoguelikeSkillDef skill)
        {
            return skill.Shape == RoguelikeSkillShape.Target || skill.Shape == RoguelikeSkillShape.Burst;
        }

        /// <summary>The farthest free cell straight ahead. Walls and closed doors stop the leap, enemies do not. Null when there is none.</summary>
        public static Vector2Int? FindLeapCell(RoguelikeRaidState raid, RoguelikeLevelMap map, int range)
        {
            Vector2Int? result = null;
            Vector2Int cell = raid.Hero.Cell.ToVector();
            for (int i = 0; i < range; i++)
            {
                cell += raid.Hero.Facing.ToOffset();
                if (map.IsOpaque(raid, cell))
                    break;

                if (!raid.IsTaken(cell))
                    result = cell;
            }

            return result;
        }

        /// <summary>Where the hero lands after a jump back. The own cell when there is no place.</summary>
        public static Vector2Int FindRetreatCell(RoguelikeRaidState raid, RoguelikeLevelMap map, int range)
        {
            Vector2Int cell = raid.Hero.Cell.ToVector();
            for (int i = 0; i < range; i++)
            {
                Vector2Int next = cell - raid.Hero.Facing.ToOffset();
                if (map.IsOpaque(raid, next) || raid.IsTaken(next))
                    break;

                cell = next;
            }

            return cell;
        }

        /// <summary>
        /// Whom a tap chooses. Another tap at the same place goes on to the next enemy there.
        /// </summary>
        /// <param name="touched">Enemies under the finger, the best one first.</param>
        /// <param name="currentId">The current target.</param>
        /// <returns>Zero when there is nobody under the finger.</returns>
        public static int ChooseTouched(IReadOnlyList<int> touched, int currentId)
        {
            for (int i = 0; i < touched.Count; i++)
            {
                if (touched[i] == currentId)
                    return touched[(i + 1) % touched.Count];
            }

            return touched.Count > 0 ? touched[0] : 0;
        }

        /// <summary>Null when there are no targets.</summary>
        public static RoguelikeEnemyState Choose(List<RoguelikeEnemyState> targets, int targetId)
        {
            return targets.Find(enemy => enemy.Id == targetId) ?? targets.FirstOrDefault();
        }

        /// <summary>An enemy shoots only along its own line, so a step aside saves the hero.</summary>
        public static bool CanShootHero(RoguelikeRaidState raid, RoguelikeLevelMap map, Vector2Int from, int range)
        {
            Vector2Int offset = raid.Hero.Cell.ToVector() - from;
            int distance = Mathf.Abs(offset.x) + Mathf.Abs(offset.y);
            if ((offset.x != 0 && offset.y != 0) || distance == 0 || distance > range)
                return false;

            return IsLineFree(raid, map, from, new Vector2Int(System.Math.Sign(offset.x), System.Math.Sign(offset.y)), distance);
        }

        /// <summary>Nearest cell to walk to and shoot from. Null when there is none.</summary>
        /// <param name="distances">Steps of the enemy to every cell it can reach.</param>
        public static Vector2Int? FindShootingCell(RoguelikeRaidState raid, RoguelikeLevelMap map, int range, Dictionary<Vector2Int, int> distances)
        {
            Vector2Int? best = null;
            int bestSteps = int.MaxValue;
            // From the far end: of two equal ways the one that keeps the distance is better. The cells beside the hero are for a blow.
            for (int distance = range; distance > 1; distance--)
            {
                foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
                {
                    Vector2Int cell = raid.Hero.Cell.ToVector() + direction * distance;
                    if (!distances.TryGetValue(cell, out int steps) || steps >= bestSteps || !CanShootHero(raid, map, cell, range))
                        continue;

                    best = cell;
                    bestSteps = steps;
                }
            }

            return best;
        }

        private static List<RoguelikeEnemyState> FindInLine(RoguelikeRaidState raid, RoguelikeLevelMap map, int range)
        {
            List<RoguelikeEnemyState> result = new List<RoguelikeEnemyState>();
            Vector2Int forward = raid.Hero.Facing.ToOffset();
            Vector2Int cell = raid.Hero.Cell.ToVector();
            for (int i = 0; i < range; i++)
            {
                cell += forward;
                if (map.IsOpaque(raid, cell))
                    break;

                RoguelikeEnemyState enemy = raid.FindEnemyAt(cell);
                if (enemy != null)
                    result.Add(enemy);
            }

            return result;
        }

        // The chosen enemy goes first. A step from cell to cell has no corner, so nothing can cover a neighbour.
        private static List<RoguelikeEnemyState> FindInBurst(RoguelikeRaidState raid, RoguelikeLevelMap map, int range, int targetId)
        {
            RoguelikeEnemyState target = Choose(FindTargets(raid, map, range), targetId);
            return target == null
                ? new List<RoguelikeEnemyState>()
                : RoguelikeGridPaths.DIRECTIONS
                    .Select(direction => raid.FindEnemyAt(target.Cell.ToVector() + direction))
                    .Where(enemy => enemy != null)
                    .Prepend(target)
                    .ToList();
        }

        private static List<RoguelikeEnemyState> FindInFrontRow(RoguelikeRaidState raid, RoguelikeLevelMap map)
        {
            Vector2Int center = raid.Hero.Cell.ToVector() + raid.Hero.Facing.ToOffset();
            Vector2Int right = raid.Hero.Facing.Turn(1).ToOffset();
            return FindInNeighbours(raid, map, new[] { center - right, center, center + right });
        }

        // Eight cells: the four beside the hero first, then the diagonals.
        private static List<RoguelikeEnemyState> FindAround(RoguelikeRaidState raid, RoguelikeLevelMap map)
        {
            Vector2Int cell = raid.Hero.Cell.ToVector();
            IEnumerable<Vector2Int> diagonals = RoguelikeGridPaths.DIRECTIONS.Select(direction => direction + new Vector2Int(-direction.y, direction.x));
            return FindInNeighbours(raid, map, RoguelikeGridPaths.DIRECTIONS.Concat(diagonals).Select(offset => cell + offset));
        }

        // Cells next to the hero, the diagonal ones too, but not through the corner between two walls.
        private static List<RoguelikeEnemyState> FindInNeighbours(RoguelikeRaidState raid, RoguelikeLevelMap map, IEnumerable<Vector2Int> cells)
        {
            Vector2Int hero = raid.Hero.Cell.ToVector();
            return cells
                .Select(raid.FindEnemyAt)
                .Where(enemy => enemy != null && map.CanSee(raid, hero, enemy.Cell.ToVector(), NEIGHBOUR_SIGHT))
                .ToList();
        }

        // Cells between the attacker and the target.
        private static bool IsLineFree(RoguelikeRaidState raid, RoguelikeLevelMap map, Vector2Int from, Vector2Int direction, int distance)
        {
            for (int i = 1; i < distance; i++)
            {
                Vector2Int cell = from + direction * i;
                if (map.IsOpaque(raid, cell) || raid.IsTaken(cell))
                    return false;
            }

            return true;
        }

        private static int Dot(Vector2Int first, Vector2Int second)
        {
            return first.x * second.x + first.y * second.y;
        }
    }
}
