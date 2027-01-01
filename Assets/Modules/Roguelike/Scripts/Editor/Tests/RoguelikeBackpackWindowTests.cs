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
        private RoguelikeLocalization _localization;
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
            _localization = localization;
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

            string cursedUid = Give("Dagger", "Curse");
            _stateManager.State.Characters[0].FindItem(cursedUid).Properties[0].IsKnown = true;
            Give("HolyWater");
            _window.Select(cursedUid);
            Assert.IsTrue(_window.IsCurseOffered);
            Assert.IsFalse(_window.CanRemoveCurse);

            SetField(motion, "_isMoving", false);
            RaiseChanged();
            Assert.IsTrue(_window.CanAct);
            Assert.IsTrue(_window.CanRemoveCurse);
        }

        [Test]
        public void DeathOfTheHeroClosesTheWindowOnce()
        {
            _stateManager.State.Raid = null;
            RaiseChanged();
            RaiseChanged();
            Assert.AreEqual(1, _closedCount);
        }

        [Test]
        public void HolyWaterIsOfferedOnlyForAKnownCurse()
        {
            string removeCurse = _localization.Get(RoguelikeTextKeys.BACKPACK_REMOVE_CURSE);
            string noWater = _localization.Get(RoguelikeTextKeys.BACKPACK_NO_HOLY_WATER);
            string noCurse = _localization.Get(RoguelikeTextKeys.BACKPACK_NO_KNOWN_CURSE);
            string cursedUid = Give("Dagger", "Weakness", "Curse");
            string otherUid = Give("Dagger", "Might");

            // Nothing of it tells an unknown curse from another unknown property, with the water and without.
            string waterUid = null;
            for (int i = 0; i < 2; i++)
            {
                _window.Select(otherUid);
                string text = _window.SelectedText;
                _window.Select(cursedUid);
                Assert.AreEqual(text, _window.SelectedText);
                Assert.IsFalse(_window.IsCurseOffered);
                Assert.IsFalse(_window.CanRemoveCurse);
                waterUid = waterUid ?? Give("HolyWater");
            }

            _window.Select(waterUid);
            StringAssert.Contains(noCurse, _window.SelectedText);
            Assert.IsFalse(_window.IsPotion);

            RoguelikeCharacterState hero = _stateManager.State.Characters[0];
            hero.FindItem(cursedUid).Properties.ForEach(property => property.IsKnown = true);
            _window.Select(waterUid);
            StringAssert.DoesNotContain(noCurse, _window.SelectedText);
            hero.FindItem(waterUid).Count = 2;
            _window.Select(cursedUid);
            Assert.IsTrue(_window.IsCurseOffered);
            Assert.IsTrue(_window.CanRemoveCurse);
            PlayTurn(RoguelikeHeroCommand.RemoveCurse, cursedUid);
            Assert.IsFalse(_window.IsCurseOffered);
            StringAssert.DoesNotContain(noWater, _window.SelectedText);

            // A worn one has the other button, and only while there is water.
            RoguelikeItemState worn = hero.FindItem(_wornUid);
            worn.Properties = new List<RoguelikePropertyState> { new RoguelikePropertyState { Id = "Curse", IsKnown = true } };
            _window.Select(_wornUid);
            Assert.IsFalse(_window.IsCurseOffered);
            Assert.AreEqual(removeCurse, _window.ActionTitle);
            Assert.IsTrue(_window.CanAct);
            hero.Items.RemoveAll(item => item.Uid == waterUid);
            _window.Select(_wornUid);
            Assert.AreNotEqual(removeCurse, _window.ActionTitle);
            Assert.IsFalse(_window.CanAct);
            hero.FindItem(otherUid).Properties[0] = new RoguelikePropertyState { Id = "Curse", IsKnown = true };
            _window.Select(otherUid);
            Assert.IsTrue(_window.IsCurseOffered);
            Assert.IsFalse(_window.CanRemoveCurse);
            StringAssert.Contains(noWater, _window.SelectedText);
        }

        [Test]
        public void HolyWaterIsSpentOnlyByTheSecondTap()
        {
            string sure = _localization.Get(RoguelikeTextKeys.COMMON_SURE);
            string waterUid = Give("HolyWater");
            RoguelikeCharacterState hero = _stateManager.State.Characters[0];
            hero.FindItem(_wornUid).Properties = new List<RoguelikePropertyState> { new RoguelikePropertyState { Id = "Curse", IsKnown = true } };
            _window.Select(_wornUid);
            _window.Act();
            Assert.IsTrue(_window.IsCurseAsked);
            Assert.AreEqual(sure, _window.ActionTitle);

            string carriedUid = Give("Dagger", "Curse");
            hero.FindItem(carriedUid).Properties[0].IsKnown = true;
            _window.Select(carriedUid);
            Assert.IsFalse(_window.IsCurseAsked);
            _window.RemoveCurse();
            Assert.IsTrue(_window.IsCurseAsked);
            Assert.AreNotEqual(sure, _window.ActionTitle);
            Assert.IsNotNull(hero.FindItem(waterUid));

            // Another thing or the end of a turn forgets the first tap.
            RaiseChanged();
            Assert.IsFalse(_window.IsCurseAsked);
        }

        [Test]
        public void ScrollAndHolyWaterShareTheButton()
        {
            string uid = Give("Dagger", "Curse", "Weakness");
            _stateManager.State.Characters[0].FindItem(uid).Properties[0].IsKnown = true;
            _window.Select(uid);
            Assert.IsFalse(_window.IsCurseOffered);
            Give("HolyWater");
            _window.Select(uid);
            Assert.IsTrue(_window.IsCurseOffered);
            Give("IdentifyScroll");
            _window.Select(uid);
            Assert.IsFalse(_window.IsCurseOffered);
            Assert.IsTrue(_window.CanIdentify);
        }

        private string Give(string itemId, params string[] unknownPropertyIds)
        {
            RoguelikeItemState item = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId };
            if (unknownPropertyIds.Length > 0)
                item.Properties = unknownPropertyIds.Select(id => new RoguelikePropertyState { Id = id }).ToList();

            _stateManager.State.Characters[0].Items.Add(item);
            return item.Uid;
        }

        private void PlayTurn(RoguelikeHeroCommand command, string itemUid = null)
        {
            Assert.IsTrue(_heroLogic.TryExecute(new RoguelikeHeroAction(command, itemUid: itemUid ?? _wornUid), out RoguelikeTurn turn));
            Assert.AreNotEqual(RoguelikeHeroMoveKind.Blocked, turn.Move.Kind);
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
