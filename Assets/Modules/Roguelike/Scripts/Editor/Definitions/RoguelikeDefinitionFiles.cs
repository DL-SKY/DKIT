using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Modules.Definitions.Scripts.Defs;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace Modules.Roguelike.Scripts.Editor.Definitions
{
    /// <summary>
    /// Reads and writes JSON files of one definition type. The file name is the definition id.
    /// </summary>
    public abstract class RoguelikeDefinitionFiles<T> where T : AbstractDefinition
    {
        private const string RESOURCES_FOLDER = "Assets/Modules/Roguelike/Resources/";
        private const string EXTENSION = ".json";

        private static readonly Regex ID_PATTERN = new Regex("^[A-Za-z0-9_-]+$");

        private readonly string _folder;

        protected RoguelikeDefinitionFiles(string resourcesPath)
        {
            _folder = RESOURCES_FOLDER + resourcesPath;
        }

        public List<string> GetIds()
        {
            List<string> ids = new List<string>();
            if (!Directory.Exists(_folder))
                return ids;

            foreach (string path in Directory.GetFiles(_folder, "*" + EXTENSION))
                ids.Add(Path.GetFileNameWithoutExtension(path));

            ids.Sort(StringComparer.OrdinalIgnoreCase);
            return ids;
        }

        public bool Exists(string id)
        {
            return File.Exists(GetPath(id));
        }

        public string ReadText(string id)
        {
            return File.ReadAllText(GetPath(id));
        }

        /// <summary>
        /// Returns null and the reason when the text is not a valid definition.
        /// </summary>
        public T Parse(string id, string text, out string error)
        {
            error = null;
            try
            {
                T definition = RoguelikeDefinitionLoader.Deserialize<T>(text);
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

        public void Write(string id, string text)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(GetPath(id), text);
            AssetDatabase.ImportAsset(GetPath(id));
        }

        /// <summary>
        /// Returns an error message, or null on success.
        /// </summary>
        public string Rename(string id, string newId)
        {
            string error = AssetDatabase.RenameAsset(GetPath(id), newId);
            return string.IsNullOrEmpty(error) ? null : error;
        }

        public bool MoveToTrash(string id)
        {
            return AssetDatabase.MoveAssetToTrash(GetPath(id));
        }

        /// <summary>
        /// Returns an error message, or null when a new definition may use the id.
        /// </summary>
        public string CheckNewId(string id)
        {
            if (string.IsNullOrEmpty(id) || !ID_PATTERN.IsMatch(id))
                return "Name may contain only latin letters, digits, '_' and '-'.";

            foreach (string existing in GetIds())
            {
                if (string.Equals(existing, id, StringComparison.OrdinalIgnoreCase))
                    return "'" + existing + "' already exists.";
            }

            return null;
        }

        protected static string Format(JObject json)
        {
            return json.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n";
        }

        private string GetPath(string id)
        {
            return _folder + "/" + id + EXTENSION;
        }
    }
}
