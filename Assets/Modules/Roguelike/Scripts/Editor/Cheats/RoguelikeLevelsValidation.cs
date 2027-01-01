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
                CheckLevel(level, definitions, issues);
        }

        public static void CheckLevel(RoguelikeLevelDef level, RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            string prefix = "Level '" + level.Id + "': ";
            if (level.Style == null || !definitions.Styles.ContainsKey(level.Style))
                issues.Add(prefix + "style '" + level.Style + "' does not exist.");

            if (level.SecretRoomChance < 0 || level.SecretRoomChance > 100)
                issues.Add(prefix + "SecretRoomChance must be from 0 to 100.");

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

                if (roomId != null && definitions.Rooms.TryGetValue(roomId, out RoguelikeRoomDef room))
                    foundTypes.Add(room.Type);
                else
                    issues.Add(prefix + "room '" + roomId + "' does not exist.");
            }

            foreach (RoguelikeRoomType type in RoguelikeRoomsValidation.REQUIRED_TYPES)
            {
                if (!foundTypes.Contains(type))
                    issues.Add(prefix + "there is no room of type " + type + ".");
            }

            bool hasSecretWall = false;
            foreach (string roomId in level.Rooms)
            {
                if (roomId != null
                    && definitions.Rooms.TryGetValue(roomId, out RoguelikeRoomDef room)
                    && room.Rows != null
                    && room.Rows.Exists(row => row != null && row.IndexOf(RoguelikeRoomSymbols.SECRET_WALL) >= 0))
                    hasSecretWall = true;
            }

            if (level.SecretRoomChance > 0 && hasSecretWall && !foundTypes.Contains(RoguelikeRoomType.Secret))
                issues.Add(prefix + "there is a secret wall, but no room of type Secret.");
        }
    }
}
