using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Modules.Definitions.Scripts.Implementation.Defs.Single;
using Modules.Localization.Scripts.Components;
using Modules.Localization.Scripts.Core;
using Modules.Localization.Scripts.Implementation;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Components;
using Modules.Windows.Scripts.Implementation.Roguelike;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Zenject;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeLocalizationTests
    {
        // Tables of these tests, they are not in a build.
        private const string BROKEN_FOLDER = "RoguelikeTests/broken";
        private const string NO_TEXTS_FOLDER = "RoguelikeTests/no_texts";

        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private LocalizationManager _manager;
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

        [TestCase(BROKEN_FOLDER)]
        [TestCase(NO_TEXTS_FOLDER)]
        public void BrokenTableLeavesTheOldLanguage(string folder)
        {
            Assert.IsTrue(_localization.TrySelect(SystemLanguage.Russian));
            _definitions.LocalizationSettings.LanguageFolders[SystemLanguage.English] = folder;
            int changes = 0;
            _localization.LanguageChanged += _ => changes++;

            Assert.IsFalse(_localization.TrySelect(SystemLanguage.English));
            Assert.AreEqual(SystemLanguage.Russian, _localization.Language);
            Assert.AreEqual(SystemLanguage.Russian, _stateManager.State.Settings.Language);
            Assert.AreEqual("Сундук", _localization.Get(RoguelikeTextKeys.CHEST_TITLE));
            Assert.AreEqual(0, changes);
        }

        [Test]
        public void GameStartsInTheDefaultLanguageWhenOtherTablesAreBroken()
        {
            // The selected language and the language of the device are both broken.
            SystemLanguage device = Application.systemLanguage;
            SystemLanguage working = device == SystemLanguage.English ? SystemLanguage.Russian : SystemLanguage.English;
            LocalizationSettingsDef settings = _definitions.LocalizationSettings;
            settings.DefaultLanguage = working;
            settings.LanguageFolders = new Dictionary<SystemLanguage, string>
            {
                { working, settings.LanguageFolders[working] },
                { SystemLanguage.Japanese, BROKEN_FOLDER }
            };
            settings.LanguageFolders[device] = BROKEN_FOLDER;
            Assert.IsTrue(_stateManager.SetLanguage(SystemLanguage.Japanese));
            Restart();
            Assert.AreEqual(working, _localization.Language);

            settings.LanguageFolders[working] = BROKEN_FOLDER;
            Assert.IsFalse(new RoguelikeLocalization(new LocalizationManager(), _definitions, _stateManager).TryInit());
        }

        [Test]
        public void LanguageIsFoundWithoutAProfile()
        {
            RoguelikeStateManager noProfile = new RoguelikeStateManager();
            RoguelikeLocalization localization = new RoguelikeLocalization(new LocalizationManager(), _definitions, noProfile);

            Assert.IsNull(noProfile.State);
            Assert.IsTrue(localization.TryInit());
            StringAssert.Contains("2", localization.Get(RoguelikeTextKeys.LOAD_FAILED, RoguelikeInitErrorCodes.STATE));

            // A damaged profile is not a reason to stop either.
            _stateManager.State.Settings = null;
            Assert.IsTrue(new RoguelikeLocalization(new LocalizationManager(), _definitions, _stateManager).TryInit());
        }

        [Test]
        public void ErrorOfTheLoadingIsShownOnTheSign()
        {
            GameObject window = UnityEngine.Object.Instantiate(Resources.Load<GameObject>(RoguelikeLoadView.Path));
            try
            {
                // Unity does not call it outside of Play.
                ProgressBar bar = window.GetComponentInChildren<ProgressBar>(true);
                typeof(ProgressBar).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bar, null);
                RoguelikeLoadViewModel viewModel = new RoguelikeLoadViewModel();
                window.GetComponent<RoguelikeLoadView>().Init(viewModel);
                TMP_Text sign = window.GetComponentInChildren<TMP_Text>(true);
                Assert.AreEqual("ROGUELIKE", sign.text);

                foreach (SystemLanguage language in new[] { SystemLanguage.Russian, SystemLanguage.English })
                {
                    Assert.IsTrue(_localization.TrySelect(language));
                    viewModel.ShowError(_localization.Get(RoguelikeTextKeys.LOAD_FAILED, RoguelikeInitErrorCodes.STATE));
                    Assert.AreEqual(viewModel.ErrorText, sign.text);
                    sign.ForceMeshUpdate(true, true);
                    Assert.IsFalse(sign.isTextOverflowing, language.ToString());
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(window);
            }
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

        [TestCase(BROKEN_FOLDER)]
        [TestCase(NO_TEXTS_FOLDER)]
        public void ValidationFindsATableThatCannotBeRead(string folder)
        {
            _definitions.LocalizationSettings.LanguageFolders[SystemLanguage.English] = folder;
            List<string> issues = new List<string>();
            RoguelikeDefinitionsValidation.CheckLocalization(_definitions.LocalizationSettings, issues);

            Assert.AreEqual(1, issues.Count);
            StringAssert.Contains(folder, issues[0]);
            StringAssert.Contains("cannot be read", issues[0]);
        }

        [Test]
        public void LabelIsSubscribedOnceAndOnlyWhileItIsShown()
        {
            LocalizationManager manager = CreateManager();
            LocalizationText label = CreateLabel(manager);
            try
            {
                Assert.AreEqual(1, CountSubscribers(manager));

                label.gameObject.SetActive(false);
                Assert.AreEqual(0, CountSubscribers(manager));

                label.gameObject.SetActive(true);
                Assert.AreEqual(1, CountSubscribers(manager));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(label.gameObject);
            }

            Assert.AreEqual(0, CountSubscribers(manager));
        }

        [Test]
        public void LabelFollowsTheLanguageAlsoAfterItWasHidden()
        {
            LocalizationManager manager = CreateManager();
            LocalizationText label = CreateLabel(manager);
            try
            {
                TMP_Text text = label.GetComponent<TMP_Text>();
                label.SetText(RoguelikeTextKeys.CHEST_TITLE);
                Assert.AreEqual("Сундук", text.text);

                Assert.IsTrue(manager.TrySetLanguage(SystemLanguage.English));
                Assert.AreEqual("Chest", text.text);

                label.gameObject.SetActive(false);
                Assert.IsTrue(manager.TrySetLanguage(SystemLanguage.Russian));
                label.gameObject.SetActive(true);
                Assert.AreEqual("Сундук", text.text);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(label.gameObject);
            }
        }

        [Test]
        public void OpenMenuFollowsTheLanguageUntilItIsClosed()
        {
            // Names keep the language they were given in, everything else is translated.
            Assert.IsTrue(_localization.TrySelect(SystemLanguage.English));
            CreateMenu().Dispose();
            string name = _stateManager.State.Candidates[0].Name;
            StringAssert.IsMatch("^[A-Za-z]+$", name);
            Assert.IsTrue(_localization.TrySelect(SystemLanguage.Russian));
            int subscribers = CountSubscribers(_manager);
            MainMenuViewModel menu = CreateMenu();
            StringAssert.StartsWith(name, menu.Candidates[0].Text);
            Assert.AreEqual(name, menu.SelectedTitle.Name);
            int changes = 0;
            menu.OnChange += () => changes++;
            List<string> russian = GetTexts(menu);

            Assert.IsTrue(_localization.TrySelect(SystemLanguage.English));
            Assert.AreEqual(1, changes);
            Assert.AreEqual("Statistics", menu.StatisticsTitle);
            foreach (string text in GetTexts(menu))
                StringAssert.DoesNotMatch("[А-Яа-яЁё]", text);

            Assert.IsTrue(_localization.TrySelect(SystemLanguage.Russian));
            CollectionAssert.AreEqual(russian, GetTexts(menu));

            menu.Dispose();
            Assert.AreEqual(subscribers, CountSubscribers(_manager));
        }

        private MainMenuViewModel CreateMenu()
        {
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeStashLogic stashLogic = new RoguelikeStashLogic(_definitions, new RoguelikeBackpackLogic(_definitions, calculator));
            return new MainMenuViewModel(
                new RoguelikeGameplayLauncher(),
                _stateManager,
                new RoguelikeHiring(
                    _definitions,
                    _stateManager,
                    new RoguelikeCharacterFactory(_definitions),
                    calculator,
                    stashLogic,
                    new RoguelikeLookLogic(_definitions, _localization)),
                new RoguelikeRaidPreparation(_stateManager, null, null),
                calculator,
                _definitions,
                new RoguelikeItemDescriber(_definitions, _localization),
                new RoguelikeOriginDescriber(_definitions, new RoguelikeItemDescriber(_definitions, _localization), _localization),
                _localization,
                null,
                null);
        }

        private static List<string> GetTexts(MainMenuViewModel menu)
        {
            return new[] { menu.GoldText, menu.StatisticsTitle, menu.CharactersTitle, menu.SelectedTitle.Race, menu.SelectedTitle.Class, menu.SelectedText, menu.PlayTitle, menu.StaffTitle }
                .Concat(menu.Characters.Concat(menu.Candidates).Select(character => character.Text))
                .ToList();
        }

        private LocalizationManager CreateManager()
        {
            LocalizationManager manager = new LocalizationManager();
            manager.SetSettings(_definitions.LocalizationSettings);
            Assert.IsTrue(manager.TrySetLanguage(SystemLanguage.Russian));
            return manager;
        }

        private static LocalizationText CreateLabel(LocalizationManager manager)
        {
            DiContainer container = new DiContainer();
            container.Bind<LocalizationManager>().FromInstance(manager);
            LocalizationText label = new GameObject("Label", typeof(TextMeshProUGUI)).AddComponent<LocalizationText>();
            container.Inject(label);
            // Awake, OnEnable and OnDisable are called as in the game.
            label.runInEditMode = true;
            return label;
        }

        private static int CountSubscribers(LocalizationManager manager)
        {
            FieldInfo field = typeof(LocalizationManagerBase).GetField(
                nameof(LocalizationManagerBase.OnChangeLanguage), BindingFlags.Instance | BindingFlags.NonPublic);
            return ((Delegate)field.GetValue(manager))?.GetInvocationList().Length ?? 0;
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
            _manager = new LocalizationManager();
            _localization = new RoguelikeLocalization(_manager, _definitions, _stateManager);
            Assert.IsTrue(_localization.TryInit());
        }
    }
}
