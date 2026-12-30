using System.Collections.Generic;
using Modules.Definitions.Scripts.Implementation.Defs.Single;
using Modules.Localization.Scripts.Implementation;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Implementation.Roguelike;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeLocalizationTests
    {
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeLocalization _localization;

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _saves = new RoguelikeMemorySaveManager();
            Restart();
        }

        [Test]
        public void SelectedLanguageIsUsedAfterRestart()
        {
            foreach (SystemLanguage language in new[] { SystemLanguage.Russian, SystemLanguage.English })
            {
                Assert.IsTrue(_localization.TrySelect(language));
                StringAssert.Contains($"\"Language\":\"{language}\"", _saves.Json);

                Restart();
                Assert.AreEqual(language, _localization.Language);
            }
        }

        [Test]
        public void ProfileWithoutSettingsFollowsTheDevice()
        {
            _saves.Json = "{\"PlayerId\":\"old\"}";
            Restart();

            Assert.AreEqual("old", _stateManager.State.PlayerId);
            Assert.AreEqual(SystemLanguage.Unknown, _stateManager.State.Settings.Language);
            Assert.IsTrue(_definitions.LocalizationSettings.LanguageFolders.ContainsKey(_localization.Language));
        }

        [Test]
        public void UnsupportedLanguageIsNotSelected()
        {
            SystemLanguage language = _localization.Language;

            Assert.IsFalse(_localization.TrySelect(SystemLanguage.Japanese));
            Assert.AreEqual(language, _localization.Language);
            Assert.AreEqual(SystemLanguage.Unknown, _stateManager.State.Settings.Language);
        }

        [Test]
        public void SavedLanguageWithoutTableDoesNotStopTheGame()
        {
            Assert.IsTrue(_stateManager.SetLanguage(SystemLanguage.Japanese));
            Restart();

            Assert.AreNotEqual(SystemLanguage.Japanese, _localization.Language);
        }

        [Test]
        public void ChestTellsAboutItemsInBothLanguages()
        {
            Assert.AreEqual("Сундук", GetChestText(SystemLanguage.Russian, out string text));
            StringAssert.EndsWith(": взято 2, остальное упало на пол", text);

            Assert.AreEqual("Chest", GetChestText(SystemLanguage.English, out text));
            StringAssert.EndsWith(": took 2, the rest dropped on the floor", text);
        }

        [Test]
        public void ValidationFindsLostDefaultLanguageAndTable()
        {
            List<string> issues = new List<string>();
            RoguelikeDefinitionsValidation.CheckLocalization(_definitions.LocalizationSettings, issues);
            CollectionAssert.IsEmpty(issues);

            RoguelikeDefinitionsValidation.CheckLocalization(new LocalizationSettingsDef
            {
                DefaultLanguage = SystemLanguage.English,
                LanguageFolders = new Dictionary<SystemLanguage, string> { { SystemLanguage.Russian, "Roguelike/none" } }
            }, issues);
            Assert.AreEqual(2, issues.Count);
        }

        private string GetChestText(SystemLanguage language, out string text)
        {
            Assert.IsTrue(_localization.TrySelect(language));
            RoguelikeChestViewModel chest = new RoguelikeChestViewModel(null, new RoguelikeItemDescriber(_definitions, _localization), _localization);
            chest.Init(new[] { new RoguelikeChestItem("Arrow", 5, 2, false) });
            text = chest.Text;
            return _localization.Get(RoguelikeTextKeys.CHEST_TITLE);
        }

        private void Restart()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(_saves);
            _stateManager.Load();
            _localization = new RoguelikeLocalization(new LocalizationManager(), _definitions, _stateManager);
            Assert.IsTrue(_localization.TryInit());
        }
    }
}
