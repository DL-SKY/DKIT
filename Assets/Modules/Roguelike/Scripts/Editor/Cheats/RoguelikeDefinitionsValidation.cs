using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in the definitions <see cref="RoguelikeDefinitionsManager"/> loads. Does not change the catalog.
    /// </summary>
    public static class RoguelikeDefinitionsValidation
    {
        public static List<string> Test()
        {
            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            List<string> issues = new List<string>();
            try
            {
                definitions.Init();
            }
            catch (JsonException exception)
            {
                issues.Add("Catalog JSON is broken: " + exception.Message);
                return issues;
            }

            issues.AddRange(definitions.LoadIssues);
            CheckCamera(definitions, issues);
            RoguelikeRoomsValidation.CheckCatalog(definitions.Rooms.Values, issues);
            RoguelikeLevelsValidation.CheckCatalog(definitions, issues);
            foreach (RoguelikeLevelStyleDef style in definitions.Styles.Values)
                RoguelikeLevelStyleLoader.Load(style, issues);

            if (!definitions.Styles.ContainsKey(RoguelikeLevelStyleDef.DEFAULT_ID))
                issues.Add("Default style '" + RoguelikeLevelStyleDef.DEFAULT_ID + "' does not exist.");

            if (!definitions.IsReady && issues.Count == 0)
                issues.Add("Catalog is not ready.");

            return issues;
        }

        private static void CheckCamera(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            RoguelikeCameraSettingsDef camera = definitions.CameraSettings;
            if (camera == null)
            {
                issues.Add("Camera settings did not load.");
                return;
            }

            if (camera.FieldOfView <= 0f || camera.FieldOfView >= 180f)
                issues.Add("Camera settings FieldOfView must be between 0 and 180.");

            if (camera.NearClipPlane <= 0f)
                issues.Add("Camera settings NearClipPlane must be greater than zero.");

            if (camera.NearClipPlane >= camera.FarClipPlane)
                issues.Add("Camera settings NearClipPlane must be less than FarClipPlane.");
        }
    }
}
