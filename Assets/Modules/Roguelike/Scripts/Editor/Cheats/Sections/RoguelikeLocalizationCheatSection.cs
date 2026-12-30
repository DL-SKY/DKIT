using Modules.Cheats.Scripts.Editor.Core;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace Modules.Roguelike.Scripts.Editor.Cheats.Sections
{
    public sealed class RoguelikeLocalizationCheatSection : CheatSectionBase
    {
        public override string Id => "Localization";

        public override int Order => -997;

        public override void DrawContent()
        {
            RoguelikeStateManager state = TryResolve<RoguelikeStateManager>();
            RoguelikeDefinitionsManager definitions = TryResolve<RoguelikeDefinitionsManager>();
            RoguelikeLocalization localization = TryResolve<RoguelikeLocalization>();
            if (state == null || !state.IsReady || definitions?.LocalizationSettings?.LanguageFolders == null || localization == null)
            {
                DrawHelpInfo("Доступно только в Play, после загрузки игры.");
                return;
            }

            EditorGUILayout.LabelField("Current language: " + localization.Language);
            EditorGUILayout.LabelField("In the profile: " + state.State.Settings.Language);
            foreach (SystemLanguage language in definitions.LocalizationSettings.LanguageFolders.Keys)
            {
                if (GUILayout.Button(language.ToString(), GUILayout.Height(24f)))
                    localization.TrySelect(language);
            }
        }

        private static T TryResolve<T>() where T : class
        {
            return Application.isPlaying && ProjectContext.HasInstance ? ProjectContext.Instance.Container.TryResolve<T>() : null;
        }
    }
}
