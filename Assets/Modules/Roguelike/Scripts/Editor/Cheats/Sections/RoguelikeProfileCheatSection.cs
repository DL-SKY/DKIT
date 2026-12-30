using System;
using System.IO;
using Modules.Cheats.Scripts.Editor.Core;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace Modules.Roguelike.Scripts.Editor.Cheats.Sections
{
    public sealed class RoguelikeProfileCheatSection : CheatSectionBase
    {
        private GUIStyle _pathStyle;

        public override string Id => "Profile";

        public override int Order => -999;

        public override void DrawContent()
        {
            string directory = Path.Combine(Application.persistentDataPath, RoguelikeStateManager.SAVE_FOLDER);
            string filePath = Path.Combine(directory, RoguelikeStateManager.PROFILE_ID + RoguelikeSaveManager.FILE_EXTENSION);

            DrawSectionHeader("Profile file:");
            EditorGUILayout.LabelField(filePath, GetPathStyle());
            EditorGUILayout.Space(6f);

            if (GUILayout.Button("Open profile folder", GUILayout.Height(24f)))
            {
                Directory.CreateDirectory(directory);
                EditorUtility.RevealInFinder(directory);
            }

            EditorGUILayout.Space(8f);

            RoguelikeProfile profile = TryGetLive();
            bool isLive = profile != null;
            string error = null;
            if (!isLive)
                profile = TryReadProfile(filePath, out error);

            if (error != null)
            {
                EditorGUILayout.HelpBox("Файл профиля не читается: " + error, MessageType.Error);
                return;
            }

            if (profile == null)
            {
                DrawHelpInfo("Профиль Roguelike ещё не создан.");
                return;
            }

            DrawSectionHeader(isLive ? "Roguelike profile (play):" : "Roguelike profile (file):");
            string playerId = string.IsNullOrEmpty(profile.PlayerId) ? "—" : profile.PlayerId;
            EditorGUILayout.LabelField("PlayerId: " + playerId);
            EditorGUILayout.LabelField("Raid: " + GetRaidText(profile.Raid));
            EditorGUILayout.HelpBox(RoguelikeStatisticsText.CreateSummary(profile.Reports), MessageType.None);
            if (GUILayout.Button("Copy statistics", GUILayout.Height(24f)))
                EditorGUIUtility.systemCopyBuffer = RoguelikeStatisticsText.CreateFull(profile);
        }

        private static string GetRaidText(RoguelikeRaidState raid)
        {
            return raid?.Level == null ? "—" : $"depth {raid.Depth}, {raid.Level.LevelId}, seed {raid.Level.Seed}, turn {raid.TurnCount}";
        }

        private static RoguelikeProfile TryGetLive()
        {
            if (!Application.isPlaying || !ProjectContext.HasInstance)
                return null;

            RoguelikeStateManager state = ProjectContext.Instance.Container.TryResolve<RoguelikeStateManager>();
            return state != null && state.IsReady ? state.State : null;
        }

        private static RoguelikeProfile TryReadProfile(string filePath, out string error)
        {
            error = null;
            if (!File.Exists(filePath))
                return null;

            try
            {
                return JsonConvert.DeserializeObject<RoguelikeProfile>(File.ReadAllText(filePath));
            }
            catch (Exception exception)
            {
                // Shown in the window, not logged: this runs on every repaint.
                error = exception.Message;
                return null;
            }
        }

        private GUIStyle GetPathStyle()
        {
            if (_pathStyle == null)
                _pathStyle = new GUIStyle(EditorStyles.miniLabel) { fontSize = 9, wordWrap = true };

            return _pathStyle;
        }
    }
}
