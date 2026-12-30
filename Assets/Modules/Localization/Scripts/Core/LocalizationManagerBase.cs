using System;
using UnityEngine;

namespace Modules.Localization.Scripts.Core
{
    public abstract class LocalizationManagerBase
    {
        public event Action<SystemLanguage> OnChangeLanguage;

        public SystemLanguage Language => _language;
        protected SystemLanguage _language;

        public int Version => _data?.Version ?? -1;

        public string Description => _data?.Description ?? string.Empty;

        protected LocalizationData _data;

        public void Init()
        {
            TrySetLanguage(GetCurrentLanguage());
        }

        public void Init(SystemLanguage language)
        {
            TrySetLanguage(language);
        }

        public bool TrySetLanguage(SystemLanguage newLanguage)
        {
            if (!CheckAvailableLanguage(newLanguage))
            {
                UnityEngine.Debug.LogWarning($"[LocalizationManager] TrySetLanguage({newLanguage}) -> not supported language: {newLanguage}!");
                return false;
            }

            // The current language and its texts stay when the new ones cannot be read.
            var data = LoadLanguage(newLanguage);
            if (data == null)
            {
                UnityEngine.Debug.LogWarning($"[LocalizationManager] TrySetLanguage({newLanguage}) -> language was not loaded.");
                return false;
            }

            _language = newLanguage;
            _data = data;

            OnChangeLanguage?.Invoke(Language);
            return true;
        }

        public string GetString(string key)
        {
            if (_data == null)
            {
                UnityEngine.Debug.LogWarning($"[LocalizationManager] GetString({key}) -> data is NULL!");
                return string.Empty;
            }

            if (_data.Locals.TryGetValue(key, out var value))
            {
                return value;
            }

            UnityEngine.Debug.LogWarning($"[LocalizationManager] GetString({key}) -> not contains key: {key}!");
            return key;
            //return string.Empty;
        }

        protected abstract SystemLanguage GetCurrentLanguage();

        protected abstract bool CheckAvailableLanguage(SystemLanguage language);

        /// <summary>Returns null when the language cannot be loaded.</summary>
        protected abstract LocalizationData LoadLanguage(SystemLanguage language);
    }
}
