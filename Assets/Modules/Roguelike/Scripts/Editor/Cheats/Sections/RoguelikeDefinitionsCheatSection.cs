using System.Collections.Generic;
using Modules.Cheats.Scripts.Editor.Core;
using Modules.Roguelike.Scripts.Editor.Levels;
using Modules.Roguelike.Scripts.Editor.Rooms;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace Modules.Roguelike.Scripts.Editor.Cheats.Sections
{
    public sealed class RoguelikeDefinitionsCheatSection : CheatSectionBase
    {
        private List<string> _definitionIssues;

        public override string Id => "Definitions";

        public override int Order => -998;

        public override void DrawContent()
        {
            if (GUILayout.Button("Open room editor", GUILayout.Height(24f)))
                RoguelikeRoomsEditorWindow.Open();

            if (GUILayout.Button("Open level editor", GUILayout.Height(24f)))
                RoguelikeLevelWindow.Open();

            DrawDefinitionTest();
            EditorGUILayout.Space(6f);

            RoguelikeDefinitionsManager definitions = TryGetDefinitions();
            if (definitions == null || !definitions.IsReady)
            {
                DrawHelpInfo("Нет RoguelikeDefinitionsManager.");
                return;
            }

            DrawSectionHeader("Roguelike.DefinitionsManager:");
            EditorGUILayout.Space(2f);
            DrawCameraSettings(definitions.CameraSettings);
            DrawRooms(definitions.Rooms);
            DrawLevels(definitions.Levels);
            EditorGUILayout.LabelField("Styles: " + string.Join(", ", definitions.Styles.Keys));
        }

        private void DrawDefinitionTest()
        {
            if (GUILayout.Button("Test definitions", GUILayout.Height(24f)))
                _definitionIssues = RoguelikeDefinitionsValidation.Test();

            if (_definitionIssues == null)
                return;

            if (_definitionIssues.Count == 0)
            {
                DrawHelpInfo("Definitions are valid.");
                return;
            }

            EditorGUILayout.HelpBox(_definitionIssues.Count + " problem(s).", MessageType.Warning);
            for (int i = 0; i < _definitionIssues.Count; i++)
                EditorGUILayout.LabelField(_definitionIssues[i], EditorStyles.wordWrappedMiniLabel);
        }

        private static RoguelikeDefinitionsManager TryGetDefinitions()
        {
            if (!Application.isPlaying || !ProjectContext.HasInstance)
                return null;

            return ProjectContext.Instance.Container.TryResolve<RoguelikeDefinitionsManager>();
        }

        private static void DrawCameraSettings(RoguelikeCameraSettingsDef settings)
        {
            EditorGUILayout.LabelField("Camera:");
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("field of view " + settings.FieldOfView);
            EditorGUILayout.LabelField("look to the sides " + settings.LookYawLimit + ", up and down " + settings.LookPitchLimit);
            EditorGUILayout.LabelField("look per screen width " + settings.LookDegreesPerScreenWidth + ", return seconds " + settings.LookReturnSeconds);
            EditorGUI.indentLevel--;
        }

        private static void DrawRooms(IReadOnlyDictionary<string, RoguelikeRoomDef> rooms)
        {
            EditorGUILayout.LabelField("Rooms: " + rooms.Count);
            EditorGUI.indentLevel++;
            foreach (RoguelikeRoomDef room in rooms.Values)
                EditorGUILayout.LabelField(room.Id + " (" + room.Type + ")");
            EditorGUI.indentLevel--;
        }

        private static void DrawLevels(IReadOnlyDictionary<string, RoguelikeLevelDef> levels)
        {
            EditorGUILayout.LabelField("Levels: " + levels.Count);
            EditorGUI.indentLevel++;
            foreach (RoguelikeLevelDef level in levels.Values)
                EditorGUILayout.LabelField(level.Id + " (" + level.RoomCount + " rooms, " + level.Style + ")");
            EditorGUI.indentLevel--;
        }
    }
}
