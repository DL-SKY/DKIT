using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    public static class RoguelikeDefinitionLoader
    {
        public const string CAMERA_SETTINGS_PATH = "Definitions/Roguelike/CameraSettings/CameraSettings";
        public const string LOCALIZATION_SETTINGS_PATH = "Definitions/Roguelike/LocalizationSettings/LocalizationSettings";
        public const string ROOMS_PATH = "Definitions/Roguelike/Rooms";
        public const string LEVELS_PATH = "Definitions/Roguelike/Levels";
        public const string STYLES_PATH = "Definitions/Roguelike/Styles";
        public const string CLASSES_PATH = "Definitions/Roguelike/Classes";
        public const string RACES_PATH = "Definitions/Roguelike/Races";
        public const string ITEMS_PATH = "Definitions/Roguelike/Items";
        public const string ENEMIES_PATH = "Definitions/Roguelike/Enemies";
        public const string RAIDS_PATH = "Definitions/Roguelike/Raids";
        public const string QUESTS_PATH = "Definitions/Roguelike/Quests";
        public const string QUEST_REWARDS_PATH = "Definitions/Roguelike/QuestRewards";
        public const string SKILLS_PATH = "Definitions/Roguelike/Skills";
        public const string STATUSES_PATH = "Definitions/Roguelike/Statuses";
        public const string PERKS_PATH = "Definitions/Roguelike/Perks";
        public const string PROPERTIES_PATH = "Definitions/Roguelike/Properties";
        public const string RULES_PATH = "Definitions/Roguelike/Rules/Rules";

        private static readonly JsonSerializerSettings SETTINGS = new JsonSerializerSettings
        {
            Converters = { new RoguelikeEnumConverter() }
        };

        public static T Deserialize<T>(string json) where T : AbstractDefinition
        {
            return JsonConvert.DeserializeObject<T>(json, SETTINGS);
        }

        /// <summary>
        /// Loads every record of a folder. A broken record is skipped and reported, the rest still load.
        /// </summary>
        public static Dictionary<string, T> Load<T>(string resourcesPath, List<string> issues) where T : AbstractDefinition
        {
            var result = new Dictionary<string, T>();
            var assets = Resources.LoadAll<TextAsset>(resourcesPath);
            for (var i = 0; i < assets.Length; i++)
            {
                var asset = assets[i];
                T definition = null;
                var reason = "the file is empty";
                try
                {
                    definition = Deserialize<T>(asset.text);
                }
                catch (JsonException exception)
                {
                    reason = exception.Message;
                }

                if (definition == null)
                {
                    AddIssue(issues, $"Definition '{asset.name}' in '{resourcesPath}' was skipped: {reason}");
                    continue;
                }

                definition.Id = asset.name;
                if (!result.TryAdd(definition.Id, definition))
                    AddIssue(issues, $"Duplicate definition id '{definition.Id}' in '{resourcesPath}'.");
            }

            return result;
        }

        /// <summary>
        /// Loads a record that exists once. A lost or broken one is reported, the result is null.
        /// </summary>
        public static T LoadSingle<T>(string resourcesPath, List<string> issues) where T : AbstractDefinition
        {
            var asset = Resources.Load<TextAsset>(resourcesPath);
            if (asset == null)
            {
                AddIssue(issues, $"Single definition '{resourcesPath}' was not found.");
                return null;
            }

            T definition = null;
            var reason = "the file is empty";
            try
            {
                definition = Deserialize<T>(asset.text);
            }
            catch (JsonException exception)
            {
                reason = exception.Message;
            }

            if (definition == null)
            {
                AddIssue(issues, $"Single definition '{resourcesPath}' did not load: {reason}");
                return null;
            }

            definition.Id = asset.name;
            return definition;
        }

        private static void AddIssue(List<string> issues, string message)
        {
            issues.Add(message);
            UnityEngine.Debug.LogWarning("[Roguelike] " + message);
        }
    }
}
