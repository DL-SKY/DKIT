using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    public static class RoguelikeDefinitionLoader
    {
        public const string CAMERA_SETTINGS_PATH = "Definitions/Roguelike/CameraSettings/CameraSettings";

        private static readonly JsonSerializerSettings SETTINGS = new JsonSerializerSettings
        {
            Converters = { new StringEnumConverter() }
        };

        public static T LoadSingle<T>(string resourcesPath) where T : AbstractDefinition
        {
            var asset = Resources.Load<TextAsset>(resourcesPath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                UnityEngine.Debug.LogWarning($"[Roguelike] Single definition '{resourcesPath}' was not found.");
                return null;
            }

            var definition = JsonConvert.DeserializeObject<T>(asset.text, SETTINGS);
            if (definition == null)
            {
                UnityEngine.Debug.LogWarning($"[Roguelike] Single definition '{resourcesPath}' did not deserialize.");
                return null;
            }

            definition.Id = asset.name;
            return definition;
        }
    }
}
