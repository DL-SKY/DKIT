using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Modules.Windows.Scripts.Managers;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Taps on the choice for a new level.
    /// </summary>
    public sealed class RoguelikeRewardWindowTests
    {
        private RoguelikeStateManager _stateManager;
        private RoguelikeCharacterState _hero;
        private GameObject _scene;
        private RoguelikeRewardViewModel _window;
        private int _closedCount;

        [SetUp]
        public void SetUp()
        {
            _closedCount = 0;

            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            definitions.Init();
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(new RoguelikeMemorySaveManager());
            _stateManager.Load();
            _hero = new RoguelikeCharacterFactory(definitions).Create("Warrior", "Human");
            _stateManager.AddCharacter(_hero);
            AddChoice(2, "Luck", "Strength");
            AddChoice(3, "Dexterity", "Magic");
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(_hero.Id, new List<RoguelikeEnemyState>())));

            _scene = new GameObject("Scene");
            RoguelikeLocalization localization = RoguelikeTestLevels.CreateLocalization(definitions);
            RoguelikeHeroLogic heroLogic = RoguelikeTestLevels.CreateLogic(definitions, _stateManager);
            _window = new RoguelikeRewardViewModel(
                _scene.AddComponent<WindowsManager>(),
                CreatePresenter(definitions, heroLogic, localization),
                heroLogic,
                RoguelikeTestLevels.CreateHomeProgress(definitions, _stateManager),
                definitions,
                new RoguelikeItemDescriber(definitions, localization),
                localization);
            _window.Init();
            _window.Closed += () => _closedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_scene);
        }

        [Test]
        public void NothingIsChosenWithoutASelection()
        {
            Assert.IsNull(_window.SelectedIndex);
            _window.Confirm();
            Assert.IsEmpty(_hero.StatBonuses);

            _window.Select(5);
            Assert.IsNull(_window.SelectedIndex);
        }

        [Test]
        public void SelectionAloneChoosesNothingAndMayBeChanged()
        {
            _window.Select(0);
            _window.Select(1);
            Assert.AreEqual(1, _window.SelectedIndex);
            Assert.IsEmpty(_hero.StatBonuses);

            _window.Confirm();
            Assert.AreEqual(1, _hero.StatBonuses[RoguelikeStat.Strength]);
            Assert.AreEqual(1, _hero.StatBonuses.Values.Sum());
        }

        [Test]
        public void QuickTapsOnTheButtonMakeOnlyOneChoice()
        {
            _window.Select(0);
            for (int i = 0; i < 10; i++)
                _window.Confirm();

            Assert.IsNull(_window.SelectedIndex);
            Assert.AreEqual(1, _hero.StatBonuses.Values.Sum());
            Assert.AreEqual(1, _hero.Rewards.Count);
            Assert.AreEqual(0, _closedCount);
        }

        [Test]
        public void LastChoiceClosesTheWindow()
        {
            _window.Select(1);
            _window.Confirm();
            _window.Select(0);
            _window.Confirm();
            _window.Confirm();

            Assert.AreEqual(1, _hero.StatBonuses[RoguelikeStat.Strength]);
            Assert.AreEqual(1, _hero.StatBonuses[RoguelikeStat.Dexterity]);
            Assert.IsEmpty(_hero.Rewards);
            Assert.AreEqual(1, _closedCount);
        }

        [Test]
        public void ChoicesAtHomeDoNotTouchTheHeroOfTheRaid()
        {
            RoguelikeCharacterState atHome = new RoguelikeCharacterState { Id = "AtHome", ClassId = "Warrior", RaceId = "Human" };
            _stateManager.AddCharacter(atHome);
            AddChoice(atHome, 2, "Luck", "Strength");
            AddChoice(atHome, 3, "Dexterity", "Magic");

            _window.Init(atHome.Id);
            for (int i = 0; i < 2; i++)
            {
                _window.Select(0);
                _window.Confirm();
                _window.Confirm();
            }

            Assert.AreEqual(1, atHome.StatBonuses[RoguelikeStat.Luck]);
            Assert.AreEqual(1, atHome.StatBonuses[RoguelikeStat.Dexterity]);
            Assert.IsEmpty(atHome.Rewards);
            Assert.AreEqual(1, _closedCount);
            Assert.IsEmpty(_hero.StatBonuses);
            Assert.AreEqual(2, _hero.Rewards.Count);
        }

        private void AddChoice(int level, params string[] stats)
        {
            AddChoice(_hero, level, stats);
        }

        private static void AddChoice(RoguelikeCharacterState character, int level, params string[] stats)
        {
            character.Rewards.Add(new RoguelikeRewardState { Level = level, Kind = RoguelikeRewardKind.StatChoice, Options = stats.ToList() });
        }

        // No level is shown, but a choice updates the marks of enemies.
        private RoguelikeLevelPresenter CreatePresenter(
            RoguelikeDefinitionsManager definitions, RoguelikeHeroLogic heroLogic, RoguelikeLocalization localization)
        {
            RoguelikeStatusLogic statusLogic = new RoguelikeStatusLogic(definitions);
            RoguelikeSignDescriber signDescriber = new RoguelikeSignDescriber(
                definitions, new RoguelikeEnemyLogic(definitions, statusLogic, new RoguelikeEnemyFightLogic(statusLogic)), localization);
            RoguelikeLevelPresenter presenter = new RoguelikeLevelPresenter(
                _stateManager, definitions, heroLogic, new RoguelikeLevelMapCache(), signDescriber, localization);
            FieldInfo field = typeof(RoguelikeLevelPresenter).GetField("_enemies", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(presenter, _scene.AddComponent<RoguelikeEnemiesView>());
            return presenter;
        }
    }
}
