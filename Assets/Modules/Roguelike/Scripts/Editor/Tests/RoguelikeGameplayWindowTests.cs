using System.Collections.Generic;
using System.Reflection;
using Modules.Initializer.Scripts.Core;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Implementation.Roguelike;
using NUnit.Framework;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Controls of a raid. No level is shown.
    /// </summary>
    public sealed class RoguelikeGameplayWindowTests
    {
        private static readonly string[] HALL =
        {
            "#####",
            "#<.>#",
            "#####",
        };

        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeStateManager _stateManager;
        private RoguelikeMainMenuLauncher _launcher;
        private GameplayViewModel _window;

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(new RoguelikeMemorySaveManager());
            _stateManager.Load();
            RoguelikeCharacterState hero = new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human");
            _stateManager.AddCharacter(hero);
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(hero.Id, new List<RoguelikeEnemyState>(), HALL)));
            RoguelikeTestLevels.PlaceAtLastDescent(_stateManager.State.Raid, _definitions);

            RoguelikeLocalization localization = RoguelikeTestLevels.CreateLocalization(_definitions);
            RoguelikeHeroLogic heroLogic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeLevelMapCache maps = new RoguelikeLevelMapCache();
            RoguelikeStatusLogic statusLogic = new RoguelikeStatusLogic(_definitions);
            RoguelikeSignDescriber signDescriber = new RoguelikeSignDescriber(
                _definitions, new RoguelikeEnemyLogic(_definitions, statusLogic, new RoguelikeEnemyFightLogic(statusLogic)), localization);
            _launcher = new RoguelikeMainMenuLauncher();
            _window = new GameplayViewModel(
                new RoguelikeLevelPresenter(_stateManager, _definitions, heroLogic, maps, signDescriber, localization),
                _stateManager,
                heroLogic,
                calculator,
                _launcher,
                new RoguelikeRaidTravel(_stateManager, RoguelikeTestLevels.CreateLevelFactory(_definitions), maps, calculator, _definitions),
                maps,
                _definitions,
                new RoguelikeItemDescriber(_definitions, localization),
                new RoguelikeEnemyDescriber(_definitions, localization),
                signDescriber,
                localization,
                null,
                null);
        }

        [TearDown]
        public void TearDown()
        {
            // The window destroys it with a method that is only for Play.
            UnityEngine.Object.DestroyImmediate(_window.Map.Texture);
            _window.Dispose();
        }

        [Test]
        public void SecondTapAtTheLastDescentEndsTheRaid()
        {
            _window.Descend();
            Assert.IsNotNull(_stateManager.State.Raid);

            _window.Descend();
            Assert.IsNull(_stateManager.State.Raid);
            Assert.IsTrue(_window.IsRaidOver);
        }

        [Test]
        public void RaidDoesNotEndBehindAnotherWindow()
        {
            SetField(_window, "_isWindowOpen", true);
            TapDescentTwice();

            SetField(_window, "_isWindowOpen", false);
            // The menu is being loaded.
            SetField(_launcher, "_tasker", new InitializeTasker(new List<TaskBase>()));
            TapDescentTwice();
        }

        [Test]
        public void NothingHappensBehindTheOpenMenu()
        {
            _window.OpenMenu();
            Assert.IsTrue(_window.IsMenuOpen);
            TapDescentTwice();

            _window.CloseMenu();
            Assert.IsFalse(_window.IsMenuOpen);
            _window.Descend();
            _window.Descend();
            Assert.IsTrue(_window.IsRaidOver);

            // The final panel has its own way to the main menu.
            _window.OpenMenu();
            Assert.IsFalse(_window.IsMenuOpen);
        }

        private void TapDescentTwice()
        {
            string title = _window.DescentTitle;
            _window.Descend();
            _window.Descend();
            Assert.IsNotNull(_stateManager.State.Raid);
            Assert.AreEqual(title, _window.DescentTitle);
        }

        private static void SetField<T>(T target, string name, object value)
        {
            System.Type type = typeof(T);
            FieldInfo field = null;
            for (; field == null && type != null; type = type.BaseType)
                field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.IsNotNull(field, name);
            field.SetValue(target, value);
        }
    }
}
