using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// What the hero has seen of the level. A room opens as a whole, except for the part behind a secret wall.
    /// Other cells open one by one when they are in sight.
    /// </summary>
    public static class RoguelikeExploration
    {
        private const char UNKNOWN = '0';
        private const char KNOWN = '1';

        /// <summary>Changes the raid, so in a profile it is called only by state actions.</summary>
        public static void Explore(RoguelikeRaidState raid, RoguelikeLevelMap map, int range)
        {
            RoguelikeLevel level = map.Level;
            char[][] cells = Read(raid.Level.Explored, level);
            Vector2Int hero = raid.Hero.Cell.ToVector();
            foreach (RoguelikeLevelRoom room in level.Rooms)
            {
                if (!room.Bounds.Contains(hero))
                    continue;

                foreach (Vector2Int cell in RoguelikeGridPaths.GetDistances(hero, next => room.Bounds.Contains(next) && map.IsWalkable(next)).Keys)
                    cells[cell.y][cell.x] = KNOWN;
            }

            for (int y = Math.Max(hero.y - range, 0); y <= Math.Min(hero.y + range, level.Height - 1); y++)
            {
                for (int x = Math.Max(hero.x - range, 0); x <= Math.Min(hero.x + range, level.Width - 1); x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    if (cells[y][x] == UNKNOWN && map.IsWalkable(cell) && map.CanSee(raid, hero, cell, range))
                        cells[y][x] = KNOWN;
                }
            }

            raid.Level.Explored = new List<string>(Array.ConvertAll(cells, row => new string(row)));
        }

        /// <summary>Only cells to walk on are remembered, walls are drawn around them.</summary>
        public static bool IsKnown(RoguelikeLevelState level, Vector2Int cell)
        {
            List<string> rows = level.Explored;
            return rows != null
                && cell.y >= 0
                && cell.y < rows.Count
                && cell.x >= 0
                && cell.x < rows[cell.y].Length
                && rows[cell.y][cell.x] == KNOWN;
        }

        // A raid older than the map starts from an empty one.
        private static char[][] Read(List<string> rows, RoguelikeLevel level)
        {
            char[][] cells = new char[level.Height][];
            for (int y = 0; y < cells.Length; y++)
            {
                bool isUsable = rows != null && rows.Count == level.Height && rows[y]?.Length == level.Width;
                cells[y] = (isUsable ? rows[y] : new string(UNKNOWN, level.Width)).ToCharArray();
            }

            return cells;
        }
    }
}
