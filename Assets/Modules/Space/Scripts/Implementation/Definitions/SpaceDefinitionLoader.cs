using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    public static class SpaceDefinitionLoader
    {
        public const string HULLS_PATH = "Definitions/Space/Hulls";
        public const string PERKS_PATH = "Definitions/Space/Perks";
        public const string SKILLS_PATH = "Definitions/Space/Skills";
        public const string SKILLS_SETTINGS_PATH = "Definitions/Space/SkillsSettings/SkillsSettings";
        public const string MODULES_PATH = "Definitions/Space/Modules";
        public const string AMMO_PATH = "Definitions/Space/Ammo";
        public const string COMMANDS_PATH = "Definitions/Space/Commands";
        public const string TIMED_TARGETS_PATH = "Definitions/Space/TimedTargets";
        public const string SECTORS_PATH = "Definitions/Space/Sectors";
        public const string OBJECTS_PATH = "Definitions/Space/Objects";
        public const string CAMERA_SETTINGS_PATH = "Definitions/Space/CameraSettings/CameraSettings";
        public const string MARKER_SETTINGS_PATH = "Definitions/Space/MarkerSettings/MarkerSettings";
        public const string LOOT_SETTINGS_PATH = "Definitions/Space/LootSettings/LootSettings";
        public const string NON_PLAYER_CHARACTERS_PATH = "Definitions/Space/NonPlayerCharacters";

        private static readonly JsonSerializerSettings SETTINGS = new JsonSerializerSettings
        {
            Converters = { new StringEnumConverter() }
        };

        public static Dictionary<string, T> Load<T>(string resourcesPath) where T : AbstractDefinition
        {
            var result = new Dictionary<string, T>();
            var assets = Resources.LoadAll<TextAsset>(resourcesPath);
            for (var i = 0; i < assets.Length; i++)
            {
                var asset = assets[i];
                if (asset == null || string.IsNullOrWhiteSpace(asset.text))
                    continue;

                var definition = JsonConvert.DeserializeObject<T>(asset.text, SETTINGS);
                if (definition == null)
                {
                    UnityEngine.Debug.LogWarning($"[Space] Definition '{asset.name}' in '{resourcesPath}' did not deserialize.");
                    continue;
                }

                definition.Id = asset.name;
                if (!result.TryAdd(definition.Id, definition))
                    UnityEngine.Debug.LogWarning($"[Space] Duplicate definition id '{definition.Id}' in '{resourcesPath}'.");
            }

            return result;
        }

        public static T LoadSingle<T>(string resourcesPath) where T : AbstractDefinition
        {
            var asset = Resources.Load<TextAsset>(resourcesPath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                UnityEngine.Debug.LogWarning($"[Space] Single definition '{resourcesPath}' was not found.");
                return null;
            }

            var definition = JsonConvert.DeserializeObject<T>(asset.text, SETTINGS);
            if (definition == null)
            {
                UnityEngine.Debug.LogWarning($"[Space] Single definition '{resourcesPath}' did not deserialize.");
                return null;
            }

            definition.Id = asset.name;
            return definition;
        }
    }
}
