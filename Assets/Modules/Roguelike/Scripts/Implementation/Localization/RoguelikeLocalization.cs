using System;
using Modules.Definitions.Scripts.Implementation.Defs.Single;
using Modules.Localization.Scripts.Implementation;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Localization
{
    /// <summary>
    /// Connects the shared localization to the Roguelike definitions and profile, and gives texts to view models.
    /// </summary>
    public sealed class RoguelikeLocalization
    {
        private readonly LocalizationManager _manager;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeStateManager _stateManager;

        /// <summary>For open windows whose texts are made by Get.</summary>
        public event Action<SystemLanguage> LanguageChanged
        {
            add => _manager.OnChangeLanguage += value;
            remove => _manager.OnChangeLanguage -= value;
        }

        public SystemLanguage Language => _manager.Language;

        /// <summary>There is a language with texts.</summary>
        public bool IsReady { get; private set; }

        public RoguelikeLocalization(LocalizationManager manager, RoguelikeDefinitionsManager definitions, RoguelikeStateManager stateManager)
        {
            _manager = manager;
            _definitions = definitions;
            _stateManager = stateManager;
        }

        /// <summary>
        /// Takes the language selected by the player, then the language of the device, then the default one.
        /// The definitions must be loaded. Without a profile the first step is skipped.
        /// </summary>
        public bool TryInit()
        {
            LocalizationSettingsDef settings = _definitions.LocalizationSettings;
            if (settings == null)
                return false;

            _manager.SetSettings(settings);
            SystemLanguage selected = _stateManager.State?.Settings?.Language ?? SystemLanguage.Unknown;
            IsReady = (selected != SystemLanguage.Unknown && _manager.TrySetLanguage(selected))
                || _manager.TrySetLanguage(_manager.ResolveSystemLanguageOrDefault())
                || _manager.TrySetLanguage(_manager.GetDefaultLanguage());
            return IsReady;
        }

        /// <summary>Changes the language and remembers it in the profile.</summary>
        public bool TrySelect(SystemLanguage language)
        {
            return _manager.TrySetLanguage(language) && _stateManager.SetLanguage(language);
        }

        /// <summary>
        /// Text for the current language. Static labels use LocalizationText instead, it follows a change of the language by itself.
        /// </summary>
        public string Get(string key, params object[] args)
        {
            string text = _manager.GetString(key);
            if (args.Length == 0)
                return text;

            try
            {
                return string.Format(text, args);
            }
            catch (FormatException exception)
            {
                UnityEngine.Debug.LogWarning($"[Roguelike] Text '{key}' has a wrong format: {exception.Message}");
                return text;
            }
        }
    }
}
