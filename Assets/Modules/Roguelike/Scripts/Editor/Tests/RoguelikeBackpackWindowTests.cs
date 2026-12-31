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
using Modules.Windows.Scripts.Implementation.Roguelike;
using Modules.Windows.Scripts.Managers;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Changing worn items in a raid. No level is shown, so the tests carry out the turns themselves.
    /// </summary>
    public sealed class RoguelikeBackpackWindowTests
    {
        private RoguelikeStateManager _stateManager;
        private RoguelikeHeroLogic _heroLogic;
        private RoguelikeLevelPresenter _presenter;
        private RoguelikeBackpackViewModel _window;
        private GameObject _scene;
        private string _wornUid;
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
            RoguelikeCharacterState hero = new RoguelikeCharacterFactory(definitions).Create("Warrior", "Human");
            _stateManager.AddCharacter(hero);
            _wornUid = hero.Equipment.Values.First();
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(hero.Id, new List<RoguelikeEnemyState>())));

            RoguelikeLocalization localization = RoguelikeTestLevels.CreateLocalization(definitions);
            RoguelikeStatusLogic statusLogic = new RoguelikeStatusLogic(definitions);
            RoguelikeItemDescriber describer = new RoguelikeItemDescriber(definitions, localization);
            _heroLogic = RoguelikeTestLevels.CreateLogic(definitions, _stateManager);
            _presenter = new RoguelikeLevelPresenter(
                _stateManager,
                definitions,
                _heroLogic,
                new RoguelikeLevelMapCache(),
                new RoguelikeSignDescriber(
                    definitions, new RoguelikeEnemyLogic(definitions, statusLogic, new RoguelikeEnemyFightLogic(statusLogic)), localization),
                localization);
            _scene = new GameObject("Scene");
            _window = new RoguelikeBackpackViewModel(
                _scene.AddComponent<WindowsManager>(),
                null,
                _stateManager,
                _presenter,
                _heroLogic,
                statusLogic,
                new RoguelikeCharacterCalculator(definitions),
                definitions,
                describer,
                new RoguelikeOriginDescriber(definitions, describer, localization),
                localization);
            _window.Closed += () => _closedCount++;
        }

        [TearDown]
        public void TearDown()
        {
            _window.Dispose();
            UnityEngine.Object.DestroyImmediate(_scene);
        }

        [Test]
        public void WindowStaysOpenAndShowsTheChange()
        {
            _window.Select(_wornUid);
            string takeOff = _window.ActionTitle;
            _window.Act();
            PlayTurn(RoguelikeHeroCommand.TakeOff);

            Assert.AreEqual(0, _closedCount);
            Assert.AreEqual(_wornUid, _window.SelectedUid);
            Assert.IsFalse(_window.Worn.Any(item => item.Uid == _wornUid));
            Assert.IsTrue(_window.Items.Any(item => item.Uid == _wornUid));
            Assert.AreNotEqual(takeOff, _window.ActionTitle);
            Assert.IsTrue(_window.CanAct);

            _window.Act();
            PlayTurn(RoguelikeHeroCommand.Equip);
            Assert.AreEqual(0, _closedCount);
            Assert.IsTrue(_window.Worn.Any(item => item.Uid == _wornUid));
            Assert.AreEqual(takeOff, _window.ActionTitle);
        }

        [Test]
        public void ButtonsWaitForTheEndOfTheTurn()
        {
            _window.Select(_wornUid);
            Assert.IsTrue(_window.CanAct);

            RoguelikeHeroMotion motion = _scene.AddComponent<RoguelikeHeroMotion>();
            SetField(motion, "_isMoving", true);
            SetField(_presenter, "_heroMotion", motion);
            RaiseChanged();
            Assert.IsFalse(_window.CanAct);

            SetField(motion, "_isMoving", false);
            RaiseChanged();
            Assert.IsTrue(_window.CanAct);
        }

        [Test]
        public void DeathOfTheHeroClosesTheWindowOnce()
        {
            _stateManager.State.Raid = null;
            RaiseChanged();
            RaiseChanged();
            Assert.AreEqual(1, _closedCount);
        }

        private void PlayTurn(RoguelikeHeroCommand command)
        {
            Assert.IsTrue(_heroLogic.TryExecute(new RoguelikeHeroAction(command, itemUid: _wornUid), out _));
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            ((Action)GetField(_presenter, "Changed").GetValue(_presenter))?.Invoke();
        }

        private static void SetField(object target, string name, object value)
        {
            GetField(target, name).SetValue(target, value);
        }

        private static FieldInfo GetField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            return field;
        }
    }
}
