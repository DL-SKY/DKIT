using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in level definitions. Does not change them.
    /// </summary>
    public static class RoguelikeLevelsValidation
    {
        public static void CheckCatalog(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            foreach (RoguelikeLevelDef level in definitions.Levels.Values)
                CheckLevel(level, definitions.Rooms, issues);
        }

        public static void CheckLevel(RoguelikeLevelDef level, IReadOnlyDictionary<string, RoguelikeRoomDef> rooms, List<string> issues)
        {
            string prefix = "Level '" + level.Id + "': ";
            HashSet<string> checkedIds = new HashSet<string>();
            HashSet<string> repeatedIds = new HashSet<string>();
            HashSet<RoguelikeRoomType> foundTypes = new HashSet<RoguelikeRoomType>();
            foreach (string roomId in level.Rooms)
            {
                if (!checkedIds.Add(roomId))
                {
                    if (repeatedIds.Add(roomId))
                        issues.Add(prefix + "room '" + roomId + "' is listed more than once.");

                    continue;
                }

                if (roomId != null && rooms.TryGetValue(roomId, out RoguelikeRoomDef room))
                    foundTypes.Add(room.Type);
                else
                    issues.Add(prefix + "room '" + roomId + "' does not exist.");
            }

            foreach (RoguelikeRoomType type in RoguelikeRoomsValidation.REQUIRED_TYPES)
            {
                if (!foundTypes.Contains(type))
                    issues.Add(prefix + "there is no room of type " + type + ".");
            }
        }
    }
}
