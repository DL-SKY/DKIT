using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in room templates. Does not change them.
    /// </summary>
    public static class RoguelikeRoomsValidation
    {
        public const int MIN_SIZE = 3;
        public const int MAX_SIZE = 15;

        /// <summary>A level cannot be generated without a room of each of these types.</summary>
        public static readonly IReadOnlyList<RoguelikeRoomType> REQUIRED_TYPES = new[]
        {
            RoguelikeRoomType.Start,
            RoguelikeRoomType.Final,
            RoguelikeRoomType.Normal,
        };

        private const int NO_AREA = -1;

        private static readonly (int Row, int Column)[] DIRECTIONS = { (-1, 0), (1, 0), (0, -1), (0, 1) };

        public static void CheckCatalog(IEnumerable<RoguelikeRoomDef> rooms, List<string> issues)
        {
            HashSet<RoguelikeRoomType> foundTypes = new HashSet<RoguelikeRoomType>();
            foreach (RoguelikeRoomDef room in rooms)
            {
                foundTypes.Add(room.Type);
                CheckRoom(room, issues);
            }

            foreach (RoguelikeRoomType type in REQUIRED_TYPES)
            {
                if (!foundTypes.Contains(type))
                    issues.Add("Rooms: there is no room of type " + type + ".");
            }
        }

        public static void CheckRoom(RoguelikeRoomDef room, List<string> issues)
        {
            string prefix = "Room '" + room.Id + "': ";
            CheckProperties(room, prefix, issues);

            // The cell checks below need a rectangular matrix.
            if (!CheckMatrix(room.Rows, prefix, issues))
                return;

            CheckBorder(room.Rows, prefix, issues);
            CheckVoid(room.Rows, prefix, issues);
            CheckPoints(room, prefix, issues);
            CheckConnectivity(room.Rows, prefix, issues);
        }

        private static void CheckProperties(RoguelikeRoomDef room, string prefix, List<string> issues)
        {
            if (room.Type == RoguelikeRoomType.None || !Enum.IsDefined(typeof(RoguelikeRoomType), room.Type))
                issues.Add(prefix + "Type is missing or unknown.");

            if (room.Weight <= 0)
                issues.Add(prefix + "Weight must be greater than zero.");
        }

        private static bool CheckMatrix(List<string> rows, string prefix, List<string> issues)
        {
            if (rows == null || rows.Count == 0)
            {
                issues.Add(prefix + "Rows is empty.");
                return false;
            }

            int width = rows[0]?.Length ?? 0;
            for (int row = 0; row < rows.Count; row++)
            {
                if (rows[row] == null || rows[row].Length != width)
                {
                    issues.Add(prefix + "all rows must have the same length, see row " + (row + 1) + ".");
                    return false;
                }
            }

            if (width < MIN_SIZE || width > MAX_SIZE || rows.Count < MIN_SIZE || rows.Count > MAX_SIZE)
            {
                issues.Add(prefix + "size " + width + "x" + rows.Count + " must be from " + MIN_SIZE + "x" + MIN_SIZE
                    + " to " + MAX_SIZE + "x" + MAX_SIZE + ".");
                return false;
            }

            bool isKnown = true;
            for (int row = 0; row < rows.Count; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    char symbol = rows[row][column];
                    if (RoguelikeRoomSymbols.IsKnown(symbol))
                        continue;

                    issues.Add(prefix + "unknown symbol '" + symbol + "'" + At(row, column));
                    isKnown = false;
                }
            }

            return isKnown;
        }

        private static void CheckBorder(List<string> rows, string prefix, List<string> issues)
        {
            int passageCount = 0;
            for (int row = 0; row < rows.Count; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    char symbol = rows[row][column];
                    bool isRowEdge = row == 0 || row == rows.Count - 1;
                    bool isColumnEdge = column == 0 || column == rows[row].Length - 1;

                    if (RoguelikeRoomSymbols.IsPassage(symbol))
                    {
                        passageCount++;
                        // Exactly one of the two: inner cells have none, corners have both.
                        if (isRowEdge == isColumnEdge)
                            issues.Add(prefix + "a passage must be on the border and not in a corner" + At(row, column));
                    }
                    else if (symbol == RoguelikeRoomSymbols.SECRET_WALL)
                    {
                        if (isRowEdge == isColumnEdge)
                            issues.Add(prefix + "a secret wall must be on the border and not in a corner" + At(row, column));
                    }
                    else if ((isRowEdge || isColumnEdge)
                        && symbol != RoguelikeRoomSymbols.WALL
                        && symbol != RoguelikeRoomSymbols.VOID)
                    {
                        issues.Add(prefix + "the border may hold only walls, void, passages and secret walls" + At(row, column));
                    }
                }
            }

            if (passageCount == 0)
                issues.Add(prefix + "there are no passages.");
        }

        private static void CheckVoid(List<string> rows, string prefix, List<string> issues)
        {
            for (int row = 0; row < rows.Count; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    char symbol = rows[row][column];
                    if (symbol == RoguelikeRoomSymbols.VOID || symbol == RoguelikeRoomSymbols.WALL)
                        continue;

                    foreach ((int Row, int Column) direction in DIRECTIONS)
                    {
                        if (TryGet(rows, row + direction.Row, column + direction.Column, out char neighbour)
                            && neighbour == RoguelikeRoomSymbols.VOID)
                        {
                            issues.Add(prefix + "the cell touches void, a wall is needed" + At(row, column));
                            break;
                        }
                    }
                }
            }
        }

        private static void CheckPoints(RoguelikeRoomDef room, string prefix, List<string> issues)
        {
            CheckPointCount(room, RoguelikeRoomSymbols.ENTRANCE, RoguelikeRoomType.Start, prefix, issues);
            CheckPointCount(room, RoguelikeRoomSymbols.DESCENT, RoguelikeRoomType.Final, prefix, issues);

            if (room.Type == RoguelikeRoomType.Start && Count(room.Rows, RoguelikeRoomSymbols.ENEMY) > 0)
                issues.Add(prefix + "a Start room must not have enemy places.");

            int questCount = Count(room.Rows, RoguelikeRoomSymbols.QUEST);
            if (room.Type == RoguelikeRoomType.Quest && questCount < 1)
                issues.Add(prefix + "a Quest room must have at least one '" + RoguelikeRoomSymbols.QUEST + "'.");

            if (room.Type != RoguelikeRoomType.Quest && questCount > 0)
                issues.Add(prefix + "only a Quest room may have '" + RoguelikeRoomSymbols.QUEST + "'.");

            int endCount = Count(room.Rows, RoguelikeRoomSymbols.REQUIRED_PASSAGE);
            if (room.Type == RoguelikeRoomType.Corridor && endCount != RoguelikeRoomDef.CORRIDOR_END_COUNT)
                issues.Add(prefix + "a Corridor room must have " + RoguelikeRoomDef.CORRIDOR_END_COUNT + " of '"
                    + RoguelikeRoomSymbols.REQUIRED_PASSAGE + "', found " + endCount + ".");

            if (room.Type == RoguelikeRoomType.Secret)
                CheckSecretRoom(room, prefix, issues);
        }

        private static void CheckSecretRoom(RoguelikeRoomDef room, string prefix, List<string> issues)
        {
            int passages = Count(room.Rows, RoguelikeRoomSymbols.REQUIRED_PASSAGE)
                + Count(room.Rows, RoguelikeRoomSymbols.POSSIBLE_PASSAGE);
            if (passages != 1 || Count(room.Rows, RoguelikeRoomSymbols.REQUIRED_PASSAGE) != 1)
                issues.Add(prefix + "a Secret room must have exactly one '" + RoguelikeRoomSymbols.REQUIRED_PASSAGE + "'.");

            int chests = Count(room.Rows, RoguelikeRoomSymbols.CHEST);
            if (chests < 1 || chests > 2)
                issues.Add(prefix + "a Secret room must have 1 or 2 of '" + RoguelikeRoomSymbols.CHEST + "', found " + chests + ".");

            if (Count(room.Rows, RoguelikeRoomSymbols.SECRET_WALL) > 0)
                issues.Add(prefix + "a Secret room must not have a secret wall.");

            if (Count(room.Rows, RoguelikeRoomSymbols.ITEM) > 0)
                issues.Add(prefix + "a Secret room must not have item places.");
        }

        private static void CheckPointCount(RoguelikeRoomDef room, char symbol, RoguelikeRoomType ownerType, string prefix, List<string> issues)
        {
            int expected = room.Type == ownerType ? 1 : 0;
            int actual = Count(room.Rows, symbol);
            if (actual != expected)
                issues.Add(prefix + "a " + room.Type + " room must have " + expected + " of '" + symbol + "', found " + actual + ".");
        }

        private static void CheckConnectivity(List<string> rows, string prefix, List<string> issues)
        {
            int[,] allAreas = BuildAreas(rows, true, out int allAreaCount);
            if (allAreaCount == 0)
            {
                issues.Add(prefix + "there is no floor.");
                return;
            }

            if (allAreaCount > 1)
                issues.Add(prefix + "the floor is split into " + allAreaCount + " separate areas.");

            bool hasBlockedPassage = false;
            for (int row = 0; row < rows.Count; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    if (!RoguelikeRoomSymbols.IsPassage(rows[row][column]) || GetArea(rows, allAreas, row, column) != NO_AREA)
                        continue;

                    issues.Add(prefix + "the passage does not lead to the floor" + At(row, column));
                    hasBlockedPassage = true;
                }
            }

            // With separate areas or blocked passages the check below would repeat the same problem.
            if (allAreaCount == 1 && !hasBlockedPassage)
                CheckSecretAreas(rows, prefix, issues);
        }

        /// <summary>
        /// Required passages, the entrance and the descent must share one area that has a passage and needs no secret walls.
        /// </summary>
        private static void CheckSecretAreas(List<string> rows, string prefix, List<string> issues)
        {
            int[,] openAreas = BuildAreas(rows, false, out _);
            HashSet<int> passageAreas = new HashSet<int>();
            HashSet<int> requiredAreas = new HashSet<int>();
            for (int row = 0; row < rows.Count; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    char symbol = rows[row][column];
                    int area = GetArea(rows, openAreas, row, column);
                    if (RoguelikeRoomSymbols.IsPassage(symbol))
                        passageAreas.Add(area);

                    if (symbol == RoguelikeRoomSymbols.REQUIRED_PASSAGE
                        || symbol == RoguelikeRoomSymbols.ENTRANCE
                        || symbol == RoguelikeRoomSymbols.DESCENT)
                        requiredAreas.Add(area);
                }
            }

            passageAreas.Remove(NO_AREA);
            bool isValid = requiredAreas.Count == 0
                ? passageAreas.Count > 0
                : requiredAreas.Count == 1 && passageAreas.IsSupersetOf(requiredAreas);

            // A room without passages is already reported by the border check.
            if (!isValid && HasPassage(rows))
                issues.Add(prefix + "a required passage, '<' or '>' is reachable only through a secret wall.");
        }

        /// <summary>
        /// Numbers connected floor areas. Passages are not part of them: an unused one becomes a wall.
        /// </summary>
        private static int[,] BuildAreas(List<string> rows, bool isSecretWallOpen, out int areaCount)
        {
            int[,] areas = new int[rows.Count, rows[0].Length];
            for (int row = 0; row < rows.Count; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                    areas[row, column] = NO_AREA;
            }

            areaCount = 0;
            Queue<(int Row, int Column)> queue = new Queue<(int Row, int Column)>();
            for (int row = 0; row < rows.Count; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    if (areas[row, column] != NO_AREA || !IsOpen(rows[row][column], isSecretWallOpen))
                        continue;

                    int area = areaCount++;
                    areas[row, column] = area;
                    queue.Enqueue((row, column));
                    while (queue.Count > 0)
                    {
                        (int Row, int Column) cell = queue.Dequeue();
                        foreach ((int Row, int Column) direction in DIRECTIONS)
                        {
                            int nextRow = cell.Row + direction.Row;
                            int nextColumn = cell.Column + direction.Column;
                            if (!TryGet(rows, nextRow, nextColumn, out char symbol)
                                || areas[nextRow, nextColumn] != NO_AREA
                                || !IsOpen(symbol, isSecretWallOpen))
                                continue;

                            areas[nextRow, nextColumn] = area;
                            queue.Enqueue((nextRow, nextColumn));
                        }
                    }
                }
            }

            return areas;
        }

        /// <summary>
        /// A passage belongs to the area next to it.
        /// </summary>
        private static int GetArea(List<string> rows, int[,] areas, int row, int column)
        {
            if (!RoguelikeRoomSymbols.IsPassage(rows[row][column]))
                return areas[row, column];

            foreach ((int Row, int Column) direction in DIRECTIONS)
            {
                int nextRow = row + direction.Row;
                int nextColumn = column + direction.Column;
                if (TryGet(rows, nextRow, nextColumn, out _) && areas[nextRow, nextColumn] != NO_AREA)
                    return areas[nextRow, nextColumn];
            }

            return NO_AREA;
        }

        private static bool IsOpen(char symbol, bool isSecretWallOpen)
        {
            return RoguelikeRoomSymbols.IsFloor(symbol) || (isSecretWallOpen && symbol == RoguelikeRoomSymbols.SECRET_WALL);
        }

        private static bool HasPassage(List<string> rows)
        {
            return Count(rows, RoguelikeRoomSymbols.REQUIRED_PASSAGE) + Count(rows, RoguelikeRoomSymbols.POSSIBLE_PASSAGE) > 0;
        }

        private static int Count(List<string> rows, char symbol)
        {
            int count = 0;
            foreach (string row in rows)
            {
                foreach (char cell in row)
                {
                    if (cell == symbol)
                        count++;
                }
            }

            return count;
        }

        private static bool TryGet(List<string> rows, int row, int column, out char symbol)
        {
            bool isInside = row >= 0 && row < rows.Count && column >= 0 && column < rows[row].Length;
            symbol = isInside ? rows[row][column] : RoguelikeRoomSymbols.VOID;
            return isInside;
        }

        private static string At(int row, int column)
        {
            return " (row " + (row + 1) + ", column " + (column + 1) + ").";
        }
    }
}
