using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Levels
{
    /// <summary>
    /// Generates many levels in a row and counts how they turned out.
    /// </summary>
    public sealed class RoguelikeLevelBatchReport
    {
        private readonly RoguelikeLevelGenerator _generator;

        public RoguelikeLevelBatchReport(RoguelikeLevelGenerator generator)
        {
            _generator = generator;
        }

        /// <param name="onProgress">Gets the finished part, from zero to one.</param>
        public string Build(RoguelikeLevelDef definition, int firstSeed, int levelCount, Action<float> onProgress = null)
        {
            int failedCount = 0;
            int fallbackCount = 0;
            int repeatCount = 0;
            List<int> corridorRooms = new List<int>();
            List<int> secretRooms = new List<int>();
            int attemptCount = 0;
            int failedAttemptCount = 0;
            double maxMilliseconds = 0;
            List<int> loops = new List<int>();
            List<int> paths = new List<int>();
            List<int> widths = new List<int>();
            List<int> heights = new List<int>();
            Dictionary<string, int> levelsByRoom = definition.Rooms.Where(id => id != null).Distinct().ToDictionary(id => id, id => 0);

            Stopwatch stopwatch = new Stopwatch();
            double totalMilliseconds = 0;
            for (int i = 0; i < levelCount; i++)
            {
                onProgress?.Invoke((float)i / levelCount);
                stopwatch.Restart();
                RoguelikeLevelGenerationResult result = _generator.Generate(new RoguelikeLevelRequest(unchecked(firstSeed + i), definition));
                double milliseconds = stopwatch.Elapsed.TotalMilliseconds;
                totalMilliseconds += milliseconds;
                maxMilliseconds = Math.Max(maxMilliseconds, milliseconds);
                attemptCount += result.AttemptCount;
                failedAttemptCount += result.FailedAttemptCount;

                if (result.Level == null)
                {
                    failedCount++;
                    continue;
                }

                if (result.IsFallback)
                    fallbackCount++;

                corridorRooms.Add(result.Level.Rooms.Count(room => room.Type == RoguelikeRoomType.Corridor));
                secretRooms.Add(result.Level.Rooms.Count(room => room.Type == RoguelikeRoomType.Secret));
                loops.Add(result.Level.LoopCount);
                paths.Add(GetPathLength(result.Level));
                widths.Add(result.Level.Width);
                heights.Add(result.Level.Height);
                List<string> uniqueIds = result.Level.Rooms.Select(room => room.RoomId).Distinct().ToList();
                if (uniqueIds.Count < result.Level.Rooms.Count)
                    repeatCount++;

                foreach (string roomId in uniqueIds)
                    levelsByRoom[roomId]++;
            }

            StringBuilder report = new StringBuilder();
            report.AppendLine("Levels: " + levelCount + ", failed: " + failedCount + ", fallback: " + fallbackCount
                + ", attempts: " + attemptCount + ", failed attempts: " + failedAttemptCount);
            report.AppendLine("Time per level: average " + (totalMilliseconds / levelCount).ToString("0.0") + " ms, max " + maxMilliseconds.ToString("0.0") + " ms");
            if (loops.Count == 0)
                return report.ToString();

            report.AppendLine("Loops: " + string.Join(", ", loops.GroupBy(count => count).OrderBy(group => group.Key)
                .Select(group => group.Key + " in " + group.Count())));
            report.AppendLine("Corridor rooms: " + Describe(corridorRooms, "0.0"));
            report.AppendLine("Secret rooms: " + Describe(secretRooms, "0.0"));
            report.AppendLine("Levels with repeated rooms: " + repeatCount);
            report.AppendLine("Steps to the nearest descent: " + Describe(paths));
            report.AppendLine("Width: " + Describe(widths));
            report.AppendLine("Height: " + Describe(heights));
            report.Append("Levels with room: " + string.Join(", ", levelsByRoom.OrderByDescending(pair => pair.Value)
                .Select(pair => pair.Key + " " + pair.Value)));
            return report.ToString();
        }

        /// <summary>Steps from the entrance to the nearest descent.</summary>
        public static int GetPathLength(RoguelikeLevel level)
        {
            Vector2Int entrance = level.FindCells(RoguelikeRoomSymbols.ENTRANCE)[0];
            Dictionary<Vector2Int, int> distances = RoguelikeGridPaths.GetDistances(entrance, cell => level.IsWalkable(cell, false));
            return level.FindCells(RoguelikeRoomSymbols.DESCENT).Min(descent => distances[descent]);
        }

        private static string Describe(List<int> values, string averageFormat = "0")
        {
            return "min " + values.Min() + ", average " + values.Average().ToString(averageFormat) + ", max " + values.Max();
        }
    }
}
