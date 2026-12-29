using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace Modules.Roguelike.Scripts.Editor.Rooms
{
    /// <summary>
    /// Reads and writes room JSON files. The file name is the room id.
    /// </summary>
    public static class RoguelikeRoomFiles
    {
        private const string FOLDER = "Assets/Modules/Roguelike/Resources/" + RoguelikeDefinitionLoader.ROOMS_PATH;
        private const string EXTENSION = ".json";

        private static readonly Regex ID_PATTERN = new Regex("^[A-Za-z0-9_-]+$");

        public static List<string> GetIds()
        {
            List<string> ids = new List<string>();
            if (!Directory.Exists(FOLDER))
                return ids;

            foreach (string path in Directory.GetFiles(FOLDER, "*" + EXTENSION))
                ids.Add(Path.GetFileNameWithoutExtension(path));

            ids.Sort(StringComparer.OrdinalIgnoreCase);
            return ids;
        }

        public static bool Exists(string id)
        {
            return File.Exists(GetPath(id));
        }

        public static string ReadText(string id)
        {
            return File.ReadAllText(GetPath(id));
        }

        /// <summary>
        /// Returns null and the reason when the text is not a room.
        /// </summary>
        public static RoguelikeRoomDef Parse(string id, string text, out string error)
        {
            error = null;
            try
            {
                RoguelikeRoomDef definition = RoguelikeDefinitionLoader.Deserialize<RoguelikeRoomDef>(text);
                if (definition == null)
                {
                    error = "The file is empty.";
                    return null;
                }

                definition.Id = id;
                return definition;
            }
            catch (JsonException exception)
            {
                error = exception.Message;
                return null;
            }
        }

        /// <summary>
        /// Optional fields with default values are not written.
        /// </summary>
        public static string ToJson(RoguelikeRoomDef definition)
        {
            JObject json = new JObject
            {
                [nameof(RoguelikeRoomDef.Type)] = definition.Type.ToString(),
            };

            RoguelikeRoomDef defaults = new RoguelikeRoomDef();
            if (definition.Weight != defaults.Weight)
                json[nameof(RoguelikeRoomDef.Weight)] = definition.Weight;

            if (definition.MinDepth != defaults.MinDepth)
                json[nameof(RoguelikeRoomDef.MinDepth)] = definition.MinDepth;

            if (definition.MaxDepth.HasValue)
                json[nameof(RoguelikeRoomDef.MaxDepth)] = definition.MaxDepth.Value;

            if (definition.IsTransformLocked)
                json[nameof(RoguelikeRoomDef.IsTransformLocked)] = true;

            // Rows go last: the matrix is the longest part of the file.
            json[nameof(RoguelikeRoomDef.Rows)] = new JArray((definition.Rows ?? new List<string>()).ToArray());
            return json.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n";
        }

        public static void Write(string id, string text)
        {
            Directory.CreateDirectory(FOLDER);
            File.WriteAllText(GetPath(id), text);
            AssetDatabase.ImportAsset(GetPath(id));
        }

        /// <summary>
        /// Returns an error message, or null on success.
        /// </summary>
        public static string Rename(string id, string newId)
        {
            string error = AssetDatabase.RenameAsset(GetPath(id), newId);
            return string.IsNullOrEmpty(error) ? null : error;
        }

        public static bool MoveToTrash(string id)
        {
            return AssetDatabase.MoveAssetToTrash(GetPath(id));
        }

        /// <summary>
        /// Returns an error message, or null when a new room may use the id.
        /// </summary>
        public static string CheckNewId(string id)
        {
            if (string.IsNullOrEmpty(id) || !ID_PATTERN.IsMatch(id))
                return "Name may contain only latin letters, digits, '_' and '-'.";

            foreach (string existing in GetIds())
            {
                if (string.Equals(existing, id, StringComparison.OrdinalIgnoreCase))
                    return "Room '" + existing + "' already exists.";
            }

            return null;
        }

        private static string GetPath(string id)
        {
            return FOLDER + "/" + id + EXTENSION;
        }
    }
}
