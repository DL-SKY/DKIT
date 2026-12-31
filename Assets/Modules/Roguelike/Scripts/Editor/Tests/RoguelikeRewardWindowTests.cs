using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Components;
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
        private const float TIMER_SECONDS = 3f;

        private RoguelikeStateManager _stateManager;
        private RoguelikeCharacterState _hero;
        private GameObject _scene;
        private RoguelikeRewardViewModel _window;
        private int _closedCount;
        private Func<float> _oldTapClock;
        private float _tapTime;

        [SetUp]
        public void SetUp()
        {
            _oldTapClock = ButtonTimer.Now;
            ButtonTimer.Now = () => _tapTime;
            _tapTime = 0;
            _closedCount = 0;

            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            definitions.Init();
            definitions.Rules.ButtonTimerMs = (int)(TIMER_SECONDS * 1000);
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
                definitions,
                new RoguelikeItemDescriber(definitions, localization),
                localization);
            _window.Closed += () => _closedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            ButtonTimer.Now = _oldTapClock;
            UnityEngine.Object.DestroyImmediate(_scene);
        }

        [Test]
        public void TapsMeantForTheFightChooseNothing()
        {
            TapQuickly();
            Assert.IsEmpty(_hero.StatBonuses);
            Assert.AreEqual(2, _hero.Rewards.Count);
        }

        [Test]
        public void QuickTapsMakeOnlyOneChoice()
        {
            _tapTime += TIMER_SECONDS;
            TapQuickly();

            Assert.AreEqual(1, _hero.StatBonuses[RoguelikeStat.Luck]);
            Assert.AreEqual(1, _hero.StatBonuses.Values.Sum());
            Assert.AreEqual(1, _hero.Rewards.Count);
            Assert.AreEqual(0, _closedCount);
        }

        [Test]
        public void NextChoiceIsMadeAfterAPauseAndClosesTheWindow()
        {
            _tapTime += TIMER_SECONDS;
            _window.Choose(1);
            _tapTime += TIMER_SECONDS;
            _window.Choose(0);

            Assert.AreEqual(1, _hero.StatBonuses[RoguelikeStat.Strength]);
            Assert.AreEqual(1, _hero.StatBonuses[RoguelikeStat.Dexterity]);
            Assert.IsEmpty(_hero.Rewards);
            Assert.AreEqual(1, _closedCount);
        }

        private void TapQuickly()
        {
            for (int i = 0; i < 10; i++)
            {
                _window.Choose(i % 2);
                _tapTime += 0.2f;
            }
        }

        private void AddChoice(int level, params string[] stats)
        {
            _hero.Rewards.Add(new RoguelikeRewardState { Level = level, Kind = RoguelikeRewardKind.StatChoice, Options = stats.ToList() });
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
