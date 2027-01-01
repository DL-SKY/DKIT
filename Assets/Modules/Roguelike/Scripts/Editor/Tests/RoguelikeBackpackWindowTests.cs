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
        private RoguelikeItemDescriber _describer;
        private RoguelikeDefinitionsManager _definitions;
        private GameObject _scene;
        private string _wornUid;
        private int _closedCount;

        [SetUp]
        public void SetUp()
        {
            _closedCount = 0;
            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            definitions.Init();
            _definitions = definitions;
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
            _describer = describer;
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

            Give("Dagger", "Might");
            _window.Select(Give("IdentifyScroll"));
            Assert.IsTrue(_window.NeedsTarget);
            Assert.IsFalse(_window.CanApply);

            SetField(motion, "_isMoving", false);
            RaiseChanged();
            Assert.IsTrue(_window.CanApply);
            _window.Select(_wornUid);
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

        [Test]
        public void HolyWaterDoesNotTellAboutAHiddenCurse()
        {
            string noCurse = _localization.Get(RoguelikeTextKeys.TARGET_NO_CURSE);
            string cursedUid = Give("Dagger", "Weakness", "Curse");
            string otherUid = Give("Dagger", "Might");
            string waterUid = Give("HolyWater");

            _window.Select(otherUid);
            string text = _window.SelectedText;
            _window.Select(cursedUid);
            Assert.AreEqual(text, _window.SelectedText);
            Assert.IsFalse(_window.NeedsTarget);

            _window.Select(waterUid);
            Assert.IsTrue(_window.NeedsTarget);
            Assert.IsFalse(_window.IsPotion);
            Assert.IsFalse(_window.CanApply);
            Assert.IsNull(_window.ActionTitle);
            StringAssert.Contains(noCurse, _window.SelectedText);

            Hero.FindItem(cursedUid).Properties[1].IsKnown = true;
            _window.Select(waterUid);
            Assert.IsTrue(_window.CanApply);
            StringAssert.DoesNotContain(noCurse, _window.SelectedText);
        }

        [Test]
        public void ReturnScrollAsksToBeReadAndDoesNotNeedATarget()
        {
            string uid = Give("ReturnScroll");
            _window.Select(uid);
            Assert.IsTrue(_window.IsReturn);
            Assert.IsTrue(_window.CanReturn);
            Assert.IsFalse(_window.NeedsTarget || _window.IsPotion || _window.CanApply);
            StringAssert.Contains(_localization.Get(RoguelikeTextKeys.ITEM_RETURN), _window.SelectedText);
        }

        [Test]
        public void ScrollNeedsAThingWithUnknownProperties()
        {
            string scrollUid = Give("IdentifyScroll");
            _window.Select(scrollUid);
            Assert.IsFalse(_window.CanApply);
            StringAssert.Contains(_localization.Get(RoguelikeTextKeys.TARGET_NO_UNKNOWN), _window.SelectedText);

            Give("Dagger", "Might");
            _window.Select(scrollUid);
            Assert.IsTrue(_window.CanApply);
        }

        [Test]
        public void ResultIsShownAndNothingIsUnderTheFinger()
        {
            string uid = Give("Dagger", "Curse", "Weakness");
            Hero.FindItem(uid).Properties[0].IsKnown = true;
            string waterUid = Give("HolyWater");
            _window.Select(waterUid);
            _window.Apply(waterUid, uid);
            PlayTurn(RoguelikeHeroCommand.RemoveCurse, uid);

            Assert.IsNull(Hero.FindItem(waterUid));
            Assert.IsNull(_window.SelectedUid);
            Assert.IsNull(_window.ActionTitle);
            Assert.IsFalse(_window.NeedsTarget || _window.IsPotion || _window.CanThrow || _window.CanAct);
            Assert.AreEqual(_describer.GetName("Dagger"), _window.SelectedTitle);
            Assert.AreEqual(_describer.Describe(Hero.FindItem(uid)), _window.SelectedText);

            // The next tap forgets the result.
            _window.Select(null);
            Assert.IsEmpty(_window.SelectedTitle);
        }

        [TestCase("HolyWater", "Curse", RoguelikeHeroCommand.RemoveCurse)]
        [TestCase("IdentifyScroll", "Might", RoguelikeHeroCommand.Identify)]
        public void ApplySendsTheCommandAndSpendsTheChosenStack(string sourceId, string propertyId, RoguelikeHeroCommand command)
        {
            string targetUid = Give("Dagger", propertyId);
            Hero.FindItem(targetUid).Properties[0].IsKnown = command == RoguelikeHeroCommand.RemoveCurse;
            string firstUid = Give(sourceId);
            string chosenUid = Give(sourceId);
            // A busy hero keeps the command, so the test can look at it.
            RoguelikeHeroMotion motion = _scene.AddComponent<RoguelikeHeroMotion>();
            SetField(motion, "_isMoving", true);
            SetField(_presenter, "_heroMotion", motion);

            _window.Apply(chosenUid, targetUid);
            RoguelikeHeroAction action = (RoguelikeHeroAction)GetField(motion, "_nextAction").GetValue(motion);
            Assert.AreEqual(command, action.Command);
            Assert.AreEqual(targetUid, action.ItemUid);

            Assert.IsTrue(_heroLogic.TryExecute(action, out RoguelikeTurn turn));
            Assert.AreNotEqual(RoguelikeHeroMoveKind.Blocked, turn.Move.Kind);
            Assert.IsNotNull(Hero.FindItem(firstUid));
            Assert.IsNull(Hero.FindItem(chosenUid));
        }

        [Test]
        public void TargetWindowSpendsOnePieceOnlyAfterAChoice()
        {
            string wornUid = _wornUid;
            Hero.FindItem(wornUid).Properties = new List<RoguelikePropertyState> { new RoguelikePropertyState { Id = "Curse", IsKnown = true } };
            string uid = Give("Dagger", "Curse");
            Hero.FindItem(uid).Properties[0].IsKnown = true;
            Give("Dagger", "Curse");
            RoguelikeItemState water = Hero.FindItem(Give("HolyWater"));

            List<string> applied = new List<string>();
            RoguelikeItemTargetViewModel targets = OpenTargets(water, applied);
            CollectionAssert.AreEqual(new[] { wornUid, uid }, targets.Targets.Select(target => target.Cell.Uid));
            Assert.AreNotEqual(targets.Targets[0].Place, targets.Targets[1].Place);
            Assert.IsNull(targets.SelectedUid);
            Assert.IsFalse(targets.CanApply);
            targets.Apply();
            Assert.IsEmpty(applied);

            targets.Select(uid);
            Assert.AreEqual(_describer.Describe(Hero.FindItem(uid)), targets.SelectedText);
            targets.Apply();
            targets.Apply();
            targets.Cancel();
            CollectionAssert.AreEqual(new[] { uid }, applied);
            Assert.AreEqual(1, _closedCount);

            // The cross spends nothing, even when the other button is tapped after it.
            targets = OpenTargets(water, applied);
            targets.Select(uid);
            targets.Cancel();
            targets.Apply();
            Assert.AreEqual(1, applied.Count);
        }

        private RoguelikeCharacterState Hero => _stateManager.State.Characters[0];

        private RoguelikeItemTargetViewModel OpenTargets(RoguelikeItemState source, List<string> applied)
        {
            RoguelikeItemTargetViewModel targets = new RoguelikeItemTargetViewModel(_scene.GetComponent<WindowsManager>(), _describer, _localization);
            targets.Init(source, RoguelikeItemUse.FindTargets(RoguelikeActivationKind.RemoveCurse, Hero, _definitions).ToList(), applied.Add);
            targets.Closed += () => _closedCount++;
            return targets;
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
