using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Finds passages with a door. Rooms side by side have two passages in a row, but only one door.
    /// </summary>
    public static class RoguelikeDoorFinder
    {
        public static List<RoguelikeDoorPlace> Find(RoguelikeLevel level)
        {
            List<RoguelikeDoorPlace> doors = new List<RoguelikeDoorPlace>();
            for (int i = 0; i < level.Rooms.Count; i++)
            {
                RectInt bounds = level.Rooms[i].Bounds;
                List<string> rows = new List<string>();
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                    rows.Add(level.Rows[y].Substring(bounds.xMin, bounds.width));

                foreach (RoguelikePassage passage in RoguelikePassage.FindAll(rows, bounds.position, i))
                {
                    bool hasTwin = level.GetSymbol(passage.Cell + passage.Outward) == RoguelikeRoomSymbols.REQUIRED_PASSAGE;
                    bool isFirstOfTwins = passage.Outward.x + passage.Outward.y > 0;
                    if (!hasTwin || isFirstOfTwins)
                        doors.Add(new RoguelikeDoorPlace(passage.Cell, passage.Outward));
                }
            }

            return doors;
        }
    }
}
