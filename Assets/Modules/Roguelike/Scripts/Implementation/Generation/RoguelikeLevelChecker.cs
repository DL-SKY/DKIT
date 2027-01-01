using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Checks a finished level by its matrix, independently of how it was built.
    /// </summary>
    public sealed class RoguelikeLevelChecker
    {
        public List<string> Check(RoguelikeLevel level, RoguelikeLevelRequest request)
        {
            List<string> issues = new List<string>();
            CheckRooms(level, request, issues);
            CheckCells(level, issues);
            CheckPaths(level, request.FinalRoomCount, issues);
            return issues;
        }

        private static void CheckRooms(RoguelikeLevel level, RoguelikeLevelRequest request, List<string> issues)
        {
            if (level.MainRoomCount != request.RoomCount)
                issues.Add("The level has " + level.MainRoomCount + " rooms instead of " + request.RoomCount + ".");

            CheckRoomCount(level, RoguelikeRoomType.Start, 1, issues);
            CheckRoomCount(level, RoguelikeRoomType.Final, request.FinalRoomCount, issues);
            CheckRoomCount(level, RoguelikeRoomType.Quest, request.IsQuestRequired ? 1 : 0, issues);
            int questCells = level.FindCells(RoguelikeRoomSymbols.QUEST).Count;
            int expectedQuestCells = request.IsQuestRequired ? 1 : 0;
            if (questCells != expectedQuestCells)
                issues.Add("The level must have " + expectedQuestCells + " of '" + RoguelikeRoomSymbols.QUEST + "', found " + questCells + ".");

            for (int start = 0; start < level.Rooms.Count; start++)
            {
                if (level.Rooms[start].Type != RoguelikeRoomType.Start)
                    continue;

                for (int final = 0; final < level.Rooms.Count; final++)
                {
                    if (level.Rooms[final].Type == RoguelikeRoomType.Final
                        && RoguelikeRoomLinks.AreNeighbours(level.Rooms, level.Connections, start, final))
                        issues.Add("There are no rooms between the start and the final.");
                }
            }
        }

        private static void CheckRoomCount(RoguelikeLevel level, RoguelikeRoomType type, int expected, List<string> issues)
        {
            int count = 0;
            foreach (RoguelikeLevelRoom room in level.Rooms)
            {
                if (room.Type == type)
                    count++;
            }

            if (count != expected)
                issues.Add("The level must have " + expected + " of " + type + " rooms, found " + count + ".");
        }

        private static void CheckCells(RoguelikeLevel level, List<string> issues)
        {
            for (int y = 0; y < level.Height; y++)
            {
                for (int x = 0; x < level.Width; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    char symbol = level.GetSymbol(cell);
                    if (symbol == RoguelikeRoomSymbols.POSSIBLE_PASSAGE)
                        issues.Add("A possible passage was left at " + cell + ".");

                    if (symbol == RoguelikeRoomSymbols.REQUIRED_PASSAGE && !IsPassageOpenOnBothSides(level, cell))
                        issues.Add("The passage at " + cell + " leads nowhere.");

                    if (level.IsWalkable(cell, true) && TouchesVoid(level, cell))
                        issues.Add("The floor touches void at " + cell + ".");
                }
            }
        }

        private static bool IsPassageOpenOnBothSides(RoguelikeLevel level, Vector2Int cell)
        {
            return (level.IsWalkable(cell + Vector2Int.left, true) && level.IsWalkable(cell + Vector2Int.right, true))
                || (level.IsWalkable(cell + Vector2Int.up, true) && level.IsWalkable(cell + Vector2Int.down, true));
        }

        private static bool TouchesVoid(RoguelikeLevel level, Vector2Int cell)
        {
            foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
            {
                if (level.GetSymbol(cell + direction) == RoguelikeRoomSymbols.VOID)
                    return true;
            }

            return false;
        }

        private static void CheckPaths(RoguelikeLevel level, int expectedDescentCount, List<string> issues)
        {
            List<Vector2Int> entrances = level.FindCells(RoguelikeRoomSymbols.ENTRANCE);
            List<Vector2Int> descents = level.FindCells(RoguelikeRoomSymbols.DESCENT);
            if (entrances.Count != 1 || descents.Count != expectedDescentCount)
            {
                issues.Add("The level must have 1 entrance and " + expectedDescentCount + " descents, found " + entrances.Count + " and " + descents.Count + ".");
                return;
            }

            Dictionary<Vector2Int, int> distances = RoguelikeGridPaths.GetDistances(entrances[0], cell => level.IsWalkable(cell, false));
            foreach (Vector2Int descent in descents)
            {
                if (!distances.ContainsKey(descent))
                    issues.Add("The descent at " + descent + " is not reachable without secret walls.");
            }

            int walkableCount = 0;
            for (int y = 0; y < level.Height; y++)
            {
                for (int x = 0; x < level.Width; x++)
                {
                    if (level.IsWalkable(new Vector2Int(x, y), true))
                        walkableCount++;
                }
            }

            int reachableCount = RoguelikeGridPaths.GetDistances(entrances[0], cell => level.IsWalkable(cell, true)).Count;
            if (reachableCount != walkableCount)
                issues.Add((walkableCount - reachableCount) + " floor cells are not reachable.");
        }
    }
}
