using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Level of a raid for the rules: where to walk and what closes the view.
    /// A door stands open only while someone is in it.
    /// </summary>
    public sealed class RoguelikeLevelMap
    {
        private readonly HashSet<Vector2Int> _doors;

        public RoguelikeLevel Level { get; }

        public RoguelikeLevelMap(RoguelikeLevel level)
        {
            Level = level;
            _doors = new HashSet<Vector2Int>(RoguelikeDoorFinder.Find(level).Select(door => door.Cell));
        }

        /// <summary>A closed secret wall is a wall.</summary>
        public bool IsWalkable(Vector2Int cell)
        {
            return Level.IsWalkable(cell, false);
        }

        public bool IsDoor(Vector2Int cell)
        {
            return _doors.Contains(cell);
        }

        /// <summary>Walls and closed doors. Creatures do not close the view.</summary>
        public bool IsOpaque(RoguelikeRaidState raid, Vector2Int cell)
        {
            return !IsWalkable(cell) || (IsDoor(cell) && !raid.IsTaken(cell));
        }

        /// <param name="range">In cells.</param>
        public bool CanSee(RoguelikeRaidState raid, Vector2Int from, Vector2Int to, int range)
        {
            return RoguelikeSight.CanSee(from, to, range, cell => IsOpaque(raid, cell));
        }

        /// <summary>Enemies the hero can see by turning around.</summary>
        public List<RoguelikeEnemyState> FindVisibleEnemies(RoguelikeRaidState raid, int range)
        {
            Vector2Int cell = raid.Hero.Cell.ToVector();
            return raid.Enemies.Where(enemy => CanSee(raid, cell, enemy.Cell.ToVector(), range)).ToList();
        }
    }
}
