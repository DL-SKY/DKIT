using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Roguelike.Scripts.Implementation.State.Actions;
using Modules.Windows.Scripts.Components;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Candidates, the common inventory and the two ends of a raid.
    /// </summary>
    public sealed class RoguelikeHomeTests
    {
        private const float TIMER_SECONDS = 3f;

        private static readonly string[] HALL =
        {
            "#####",
            "#<.>#",
            "#####",
        };

        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeHiring _hiring;
        private RoguelikeStashLogic _stashLogic;
        private RoguelikeHeroLogic _heroLogic;
        private RoguelikeRaidTravel _travel;
        private Func<float> _oldTapClock;
        private float _tapTime;

        private RoguelikeProfile Profile => _stateManager.State;

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _definitions.Rules.ButtonTimerMs = (int)(TIMER_SECONDS * 1000);
            _saves = new RoguelikeMemorySaveManager();
            _oldTapClock = ButtonTimer.Now;
            ButtonTimer.Now = () => _tapTime;
            _tapTime = 0;
            LoadGame();
        }

        [TearDown]
        public void TearDown()
        {
            ButtonTimer.Now = _oldTapClock;
        }

        [Test]
        public void ThreeCandidatesOfDifferentClassesSurviveARestart()
        {
            Assert.IsTrue(_hiring.TryPrepareCandidates());
            Assert.AreEqual(3, Profile.Candidates.Select(candidate => candidate.ClassId).Distinct().Count());
            Assert.AreEqual(3, Profile.Candidates.Select(candidate => candidate.Name).Distinct().Count());

            List<string> ids = Profile.Candidates.Select(candidate => candidate.Id).ToList();
            LoadGame();
            Assert.IsTrue(_hiring.TryPrepareCandidates());
            CollectionAssert.AreEqual(ids, Profile.Candidates.Select(candidate => candidate.Id));
        }

        [Test]
        public void HiredCandidateLeavesTheListAndPlacesAreLimited()
        {
            Hire();
            LoadGame();
            Assert.AreEqual(1, Profile.Characters.Count);
            Assert.AreEqual(2, Profile.Candidates.Count);

            Hire();
            Hire();
            // Nobody new comes by itself without a raid.
            Assert.IsTrue(_hiring.TryPrepareCandidates());
            Assert.IsEmpty(Profile.Candidates);
            Assert.IsFalse(_hiring.CanHire());
        }

        [Test]
        public void RefreshedCandidatesAreNewAndSurviveARestart()
        {
            // With one hired, the list is not full.
            Hire();
            string hired = JsonConvert.SerializeObject(Profile.Characters.Single());
            List<string> old = Profile.Candidates.Select(candidate => candidate.Id).ToList();
            MainMenuViewModel menu = OpenMenu();
            menu.RefreshCandidates();
            menu.Dispose();

            List<string> ids = Profile.Candidates.Select(candidate => candidate.Id).ToList();
            Assert.AreEqual(3, ids.Distinct().Count());
            CollectionAssert.IsEmpty(ids.Intersect(old));
            CollectionAssert.AreEqual(ids, menu.Candidates.Select(candidate => candidate.Id));
            Assert.AreEqual(3, Profile.Candidates.Select(candidate => candidate.ClassId).Distinct().Count());

            LoadGame();
            Assert.IsTrue(_hiring.TryPrepareCandidates());
            CollectionAssert.AreEqual(ids, Profile.Candidates.Select(candidate => candidate.Id));
            Assert.AreEqual(hired, JsonConvert.SerializeObject(Profile.Characters.Single()));
        }

        [Test]
        public void RefreshSelectsTheNewCandidateOnTheSameCard()
        {
            MainMenuViewModel menu = OpenMenu();
            menu.Select(Profile.Candidates[1].Id);
            for (int i = 0; i < 5; i++)
            {
                menu.RefreshCandidates();
                Assert.AreEqual(Profile.Candidates[1].Id, menu.SelectedId);
                Assert.IsNotNull(menu.SelectedTitle);
            }

            menu.Dispose();
        }

        [Test]
        public void RefreshKeepsTheSelectedCharacterAndCancelsTheDismissal()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            AddWarrior();
            AddWarrior();
            MainMenuViewModel menu = OpenMenu();
            menu.Select(warrior.Id);
            menu.ChangeStaff();
            Assert.IsTrue(menu.StaffTimer.IsRunning);

            // All places are taken, but the list still can be refreshed.
            menu.RefreshCandidates();
            Assert.AreEqual(warrior.Id, menu.SelectedId);
            Assert.IsFalse(menu.StaffTimer.IsRunning);

            // It asks again and does not take the old answer.
            menu.ChangeStaff();
            Assert.AreEqual(3, Profile.Characters.Count);
            menu.Dispose();
        }

        [Test]
        public void CandidatesAreNotRefreshedDuringARaid()
        {
            MainMenuViewModel menu = OpenMenu();
            menu.Dispose();
            StartRaid(AddWarrior());
            List<string> ids = Profile.Candidates.Select(candidate => candidate.Id).ToList();
            menu = OpenMenu();
            Assert.IsFalse(menu.CanRefreshCandidates);
            menu.RefreshCandidates();
            CollectionAssert.AreEqual(ids, Profile.Candidates.Select(candidate => candidate.Id));
            menu.Dispose();
        }

        [Test]
        public void QuickTapsHireACandidateAndDoNotDismissHim()
        {
            MainMenuViewModel menu = OpenMenu();
            string id = SelectCandidate(menu);
            TapStaffQuickly(menu);

            Assert.AreEqual(id, Profile.Characters.Single().Id);

            // After a pause the button works as usual.
            _tapTime += TIMER_SECONDS;
            TapStaffQuickly(menu);
            Assert.AreEqual(1, Profile.Characters.Count);
            _tapTime += TIMER_SECONDS;
            menu.ChangeStaff();
            Assert.IsEmpty(Profile.Characters);
            menu.Dispose();
        }

        [Test]
        public void DismissalIsConfirmedAfterACountdownAndOnlyForOneCharacter()
        {
            AddWarrior();
            RoguelikeCharacterState other = AddWarrior();
            MainMenuViewModel menu = OpenMenu();
            menu.Select(Profile.Characters[0].Id);
            TapStaffQuickly(menu);
            Assert.IsTrue(menu.StaffTimer.IsRunning);
            Assert.AreEqual(2, Profile.Characters.Count);

            _tapTime += TIMER_SECONDS;
            TapStaffQuickly(menu);
            Assert.AreEqual(other.Id, Profile.Characters.Single().Id);
            menu.Dispose();
        }

        [Test]
        public void AnotherCharacterCancelsTheDismissal()
        {
            AddWarrior();
            RoguelikeCharacterState other = AddWarrior();
            MainMenuViewModel menu = OpenMenu();
            menu.Select(Profile.Characters[0].Id);
            menu.ChangeStaff();
            menu.Select(other.Id);
            Assert.IsFalse(menu.StaffTimer.IsRunning);

            // It asks again and does not take the old answer.
            menu.ChangeStaff();
            Assert.IsTrue(menu.StaffTimer.IsRunning);
            Assert.AreEqual(2, Profile.Characters.Count);
            menu.Dispose();
        }

        [Test]
        public void QuickTapsReturnAHeroOfABrokenRaidAndDoNotDismissHim()
        {
            RoguelikeCharacterState hero = AddWarrior();
            StartRaid(hero);
            RoguelikeGameplayLauncher launcher = new RoguelikeGameplayLauncher();
            MainMenuViewModel menu = OpenMenu(launcher);
            RaiseFailed(launcher);
            TapStaffQuickly(menu);
            Assert.IsNotNull(Profile.Raid);

            _tapTime += TIMER_SECONDS;
            TapStaffQuickly(menu);
            Assert.IsNull(Profile.Raid);
            Assert.AreEqual(hero.Id, Profile.Characters.Single().Id);
            menu.Dispose();
        }

        [Test]
        public void FailedStartOfARaidIsExplainedUntilTheNextAction()
        {
            string text = RoguelikeTestLevels.CreateLocalization(_definitions).Get(RoguelikeTextKeys.MENU_RAID_NOT_STARTED);
            RoguelikeCharacterState warrior = AddWarrior();
            RoguelikeGameplayLauncher launcher = new RoguelikeGameplayLauncher();
            MainMenuViewModel menu = OpenMenu(launcher);
            StringAssert.DoesNotContain(text, menu.SelectedText);

            RaiseFailed(launcher);
            StringAssert.Contains(text, menu.SelectedText);
            Assert.IsTrue(menu.CanPlay);

            menu.Select(warrior.Id);
            StringAssert.DoesNotContain(text, menu.SelectedText);
            menu.Dispose();
        }

        [Test]
        public void AnotherCandidateIsHiredWithoutAPause()
        {
            MainMenuViewModel menu = OpenMenu();
            SelectCandidate(menu);
            menu.ChangeStaff();
            SelectCandidate(menu);
            menu.ChangeStaff();
            Assert.AreEqual(2, Profile.Characters.Count);
            menu.Dispose();
        }

        [Test]
        public void PlayerWithoutAnybodyAlwaysGetsCandidates()
        {
            for (int i = 0; i < 3; i++)
                Hire();

            foreach (string id in Profile.Characters.Select(character => character.Id).ToList())
                Assert.IsTrue(_hiring.TryDismiss(id));

            Assert.AreEqual(3, Profile.Candidates.Count);
        }

        [Test]
        public void CandidatesOfALostClassAreReplaced()
        {
            _hiring.TryPrepareCandidates();
            Profile.Candidates[1].ClassId = "Lost";
            Assert.IsTrue(_hiring.TryPrepareCandidates());
            Assert.IsTrue(Profile.Candidates.TrueForAll(candidate => _definitions.Classes.ContainsKey(candidate.ClassId)));
        }

        [Test]
        public void WornThingGoesToTheStashAndBack()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            string sword = warrior.Equipment["RightHand"];
            Assert.IsTrue(_stateManager.StoreItem(_stashLogic, warrior.Id, sword));
            Assert.IsFalse(warrior.Equipment.ContainsKey("RightHand"));
            Assert.IsNull(warrior.FindItem(sword));
            Assert.AreEqual(sword, Profile.Stash.Items.Single().Uid);

            Assert.IsTrue(_stateManager.TakeItem(_stashLogic, warrior.Id, sword));
            Assert.IsEmpty(Profile.Stash.Items);
            Assert.IsNotNull(warrior.FindItem(sword));
        }

        [Test]
        public void OutfitTitleShowsTheName()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            warrior.Name = "Гость";
            StringAssert.StartsWith("Гость", OpenOutfit(warrior).Title);
        }

        [Test]
        public void QuickTapsStoreAThingAndDoNotDeleteIt()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            string sword = warrior.Equipment["RightHand"];
            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);
            outfit.Select(sword);
            for (int i = 0; i < 3; i++)
                outfit.Move();

            Assert.AreEqual(sword, Profile.Stash.Items.Single().Uid);
            Assert.IsNull(outfit.SelectedUid);
            Assert.IsFalse(outfit.CanMove);
        }

        [Test]
        public void ThingThatCannotBePutOnTellsWhy()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            RoguelikeItemState great = Create("GreatSword");
            warrior.Items.Add(great);
            while (warrior.Items.Count < 20)
                warrior.Items.Add(Create("LongSword"));

            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);
            outfit.Select(great.Uid);
            Assert.IsFalse(outfit.CanAct);
            StringAssert.EndsWith("В рюкзаке нет места.", outfit.SelectedText);

            _definitions.Races["Human"].Slots.RemoveAll(slot => slot.Id == "LeftHand");
            warrior.Items.RemoveAll(item => item != great && !warrior.IsEquipped(item.Uid));
            outfit.Select(great.Uid);
            Assert.IsFalse(outfit.CanAct);
            StringAssert.EndsWith("У этого наёмника нет слота для такой вещи.", outfit.SelectedText);
        }

        [TestCase("Classes")]
        [TestCase("Races")]
        public void ThingForOthersIsCarriedButNotPutOn(string field)
        {
            RoguelikeCharacterState warrior = AddWarrior();
            RoguelikeItemState great = Create("GreatSword");
            warrior.Items.Add(great);
            RoguelikeItemDef definition = _definitions.Items["GreatSword"];
            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);
            outfit.Select(great.Uid);
            Assert.IsTrue(outfit.CanAct);
            StringAssert.EndsWith("Только класс: Воин.", outfit.SelectedText);

            definition.Classes = field == "Classes" ? new List<string> { "Pyromancer", "Ranger" } : null;
            definition.Races = field == "Races" ? new List<string> { "Ogre" } : null;
            outfit.Select(great.Uid);
            Assert.IsFalse(outfit.CanAct);
            Assert.IsTrue(outfit.CanMove);
            StringAssert.EndsWith(
                (field == "Classes" ? "Только класс: Пиромант, Стрелок." : "Только раса: Ogre.") + " Этому наёмнику не подходит.",
                outfit.SelectedText);

            // The same is seen before it is taken from the common inventory.
            outfit.Move();
            outfit.Select(great.Uid);
            Assert.IsTrue(outfit.CanAct);
            StringAssert.EndsWith("Этому наёмнику не подходит.", outfit.SelectedText);
        }

        [Test]
        public void ThingOfTheStashIsDeletedByTheSecondTap()
        {
            RoguelikeOutfitViewModel outfit = OpenOutfit(AddWarrior());
            FillStash(1);
            outfit.Select(Profile.Stash.Items[0].Uid);
            outfit.Move();
            Assert.AreEqual(1, Profile.Stash.Items.Count);

            outfit.Move();
            Assert.IsEmpty(Profile.Stash.Items);
        }

        [Test]
        public void RestOfAStackStaysSelected()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            FillStash(_definitions.Rules.StashSize - 1);
            Profile.Stash.Items.Add(Create("HealingPotion", 4));
            RoguelikeItemState potions = Create("HealingPotion", 3);
            warrior.Items.Add(potions);
            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);
            outfit.Select(potions.Uid);
            outfit.Move();

            Assert.AreEqual(potions.Uid, outfit.SelectedUid);
            Assert.IsFalse(outfit.CanMove);
        }

        [Test]
        public void StacksJoinAndTheRestStaysWhereItWas()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            FillStash(_definitions.Rules.StashSize - 1);
            Profile.Stash.Items.Add(Create("HealingPotion", 4));
            RoguelikeItemState potions = Create("HealingPotion", 3);
            warrior.Items.Add(potions);

            Assert.IsTrue(_stateManager.StoreItem(_stashLogic, warrior.Id, potions.Uid));
            Assert.AreEqual(5, Profile.Stash.Items.Last().Count);
            Assert.AreEqual(2, warrior.FindItem(potions.Uid).Count);
            Assert.IsFalse(_stashLogic.CanStore(Profile, "HealingPotion"));
        }

        [Test]
        public void HoldingTheStashButtonExplainsIt()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);
            StringAssert.Contains("ненадетых", outfit.StoreAllHelpText);

            warrior.Items.Add(Create("Dagger"));
            outfit.Init(warrior.Id);
            StringAssert.DoesNotContain("ненадетых", outfit.StoreAllHelpText);
            StringAssert.DoesNotContain("нет места", outfit.StoreAllHelpText);

            warrior.Items.RemoveAll(item => item.ItemId == "Dagger");
            FillStash(_definitions.Rules.StashSize);
            warrior.Items.Add(Create("LongSword"));
            outfit.Init(warrior.Id);
            StringAssert.Contains("нет места", outfit.StoreAllHelpText);
        }

        [Test]
        public void UnequippedThingsGoToTheStashAndWornOnesStay()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            string sword = warrior.Equipment["RightHand"];
            RoguelikeItemState dagger = Create("Dagger");
            RoguelikeItemState potions = Create("HealingPotion", 2);
            warrior.Items.Add(dagger);
            warrior.Items.Add(potions);
            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);
            Assert.IsTrue(outfit.CanStoreUnequipped);

            outfit.StoreUnequipped();

            Assert.AreEqual(sword, warrior.Equipment["RightHand"]);
            Assert.IsNotNull(warrior.FindItem(sword));
            Assert.IsNull(warrior.FindItem(dagger.Uid));
            Assert.IsNull(warrior.FindItem(potions.Uid));
            CollectionAssert.AreEquivalent(new[] { dagger.Uid, potions.Uid }, Profile.Stash.Items.Select(item => item.Uid));
            Assert.IsFalse(outfit.CanStoreUnequipped);
        }

        [Test]
        public void UnequippedThingsFillTheStashInOrder()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            FillStash(_definitions.Rules.StashSize - 1);
            RoguelikeItemState first = Create("Dagger");
            RoguelikeItemState second = Create("LongSword");
            warrior.Items.Add(first);
            warrior.Items.Add(second);
            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);

            outfit.StoreUnequipped();

            Assert.IsNull(warrior.FindItem(first.Uid));
            Assert.AreEqual(second.Uid, warrior.FindItem(second.Uid).Uid);
            Assert.AreEqual(first.Uid, Profile.Stash.Items.Last().Uid);
            Assert.AreEqual(_definitions.Rules.StashSize, Profile.Stash.Items.Count);
            Assert.IsFalse(outfit.CanStoreUnequipped);
        }

        [Test]
        public void DumpingTheBackpackKeepsAStashThingSelected()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            FillStash(1);
            warrior.Items.Add(Create("Dagger"));
            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);
            string stored = Profile.Stash.Items[0].Uid;
            outfit.Select(stored);

            outfit.StoreUnequipped();

            Assert.AreEqual(stored, outfit.SelectedUid);
            Assert.AreEqual(2, Profile.Stash.Items.Count);
        }

        [Test]
        public void DumpingTheBackpackDropsTheSelectionOfAMovedThing()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            RoguelikeItemState dagger = Create("Dagger");
            warrior.Items.Add(dagger);
            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);
            outfit.Select(dagger.Uid);

            outfit.StoreUnequipped();

            Assert.IsNull(outfit.SelectedUid);
            Assert.AreEqual(dagger.Uid, Profile.Stash.Items.Single().Uid);
        }

        [Test]
        public void FullBackpackTakesNothing()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            for (int i = 0; i < 14; i++)
                warrior.Items.Add(Create("Dagger"));

            FillStash(1);
            LogAssert.Expect(LogType.Warning, new Regex("backpack is full"));
            Assert.IsFalse(_stateManager.TakeItem(_stashLogic, warrior.Id, Profile.Stash.Items[0].Uid));
            Assert.AreEqual(1, Profile.Stash.Items.Count);
        }

        [Test]
        public void DismissedCharacterLeavesItsThings()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            RoguelikeItemState dagger = Create("Dagger");
            warrior.Items.Add(dagger);

            Assert.IsTrue(_hiring.CanDismiss(warrior.Id));
            Assert.IsTrue(_hiring.TryDismiss(warrior.Id));
            Assert.IsEmpty(Profile.Characters);
            Assert.AreEqual(dagger.Uid, Profile.Stash.Items.Single().Uid);
        }

        [Test]
        public void DismissedCharacterLeavesThingsThatDoNotFit()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            RoguelikeItemState dagger = Create("Dagger");
            warrior.Items.Add(dagger);
            FillStash(_definitions.Rules.StashSize);

            Assert.IsTrue(_hiring.CanDismiss(warrior.Id));
            Assert.IsTrue(_hiring.TryDismiss(warrior.Id));
            Assert.IsEmpty(Profile.Characters);
            Assert.AreEqual(_definitions.Rules.StashSize, Profile.Stash.Items.Count);
            Assert.IsFalse(Profile.Stash.Items.Exists(item => item.Uid == dagger.Uid));
        }

        [Test]
        public void ThingsOfACharacterInARaidAreOutOfReach()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            StartRaid(warrior);
            FillStash(1);
            string sword = warrior.Equipment["RightHand"];
            for (int i = 0; i < 4; i++)
                LogAssert.Expect(LogType.Warning, new Regex("at home"));

            Assert.IsFalse(_stateManager.StoreItem(_stashLogic, warrior.Id, warrior.Items[0].Uid));
            Assert.IsFalse(_stateManager.TakeItem(_stashLogic, warrior.Id, Profile.Stash.Items[0].Uid));
            RoguelikeEquipmentRules rules = new RoguelikeEquipmentRules(_definitions, new RoguelikeCharacterCalculator(_definitions));
            Assert.IsFalse(_stateManager.EquipItem(rules, warrior.Id, sword, new[] { "LeftHand" }));
            Assert.IsFalse(_stateManager.TakeOffItem(rules, warrior.Id, sword));
            Assert.AreEqual(sword, warrior.Equipment["RightHand"]);
            Assert.IsFalse(_hiring.CanDismiss(warrior.Id));
        }

        [Test]
        public void HeroLeavesFromTheLastDescentWithEverything()
        {
            Hire();
            RoguelikeCharacterState hero = Profile.Characters[0];
            StartRaid(hero);
            Profile.Raid.Gold = 25;
            List<string> old = Profile.Candidates.Select(candidate => candidate.Id).ToList();
            Assert.IsFalse(_travel.CanLeave());
            Assert.IsFalse(_travel.TryLeave());

            RoguelikeTestLevels.PlaceAtLastDescent(Profile.Raid, _definitions);
            int count = hero.Items.Count;
            Assert.IsTrue(_travel.CanLeave());
            Assert.IsTrue(_travel.TryLeave());

            LoadGame();
            Assert.IsNull(Profile.Raid);
            Assert.AreEqual(25, Profile.Gold);
            Assert.AreEqual(count, Profile.Characters.Single().Items.Count);
            _hiring.TryPrepareCandidates();
            Assert.AreEqual(3, Profile.Candidates.Count);
            Assert.IsFalse(Profile.Candidates.Exists(candidate => old.Contains(candidate.Id)));
        }

        [Test]
        public void AbandonedHeroLosesEverythingAndTheStashStays()
        {
            Hire();
            RoguelikeCharacterState hero = Profile.Characters[0];
            StartRaid(hero);
            Profile.Raid.Gold = 25;
            FillStash(2);
            int stash = Profile.Stash.Items.Count;
            int gold = Profile.Gold;
            Assert.IsTrue(_travel.TryAbandon());

            LoadGame();
            Assert.IsNull(Profile.Raid);
            Assert.IsEmpty(Profile.Characters);
            Assert.AreEqual(stash, Profile.Stash.Items.Count);
            Assert.AreEqual(gold, Profile.Gold);
            Assert.AreEqual(AbandonRoguelikeRaidStateAction.KILLED_BY, Profile.Reports.Single().KilledBy);
            Assert.IsFalse(Profile.Reports.Single().IsHome);
        }

        [Test]
        public void DeadHeroLosesEverythingAndNewCandidatesCome()
        {
            Hire();
            StartRaid(Profile.Characters[0], RoguelikeTestLevels.CreateEnemy(1, 2, 1, RoguelikeEnemyMood.Chasing));
            Profile.Raid.Gold = 25;
            Profile.Raid.Hero.Health = 1;
            _definitions.Enemies["Slime"].AttackBonus = 100;
            Execute(RoguelikeHeroCommand.Wait);

            LoadGame();
            Assert.IsNull(Profile.Raid);
            Assert.IsEmpty(Profile.Characters);
            Assert.IsEmpty(Profile.Stash.Items);
            Assert.AreEqual(0, Profile.Gold);
            Assert.IsNull(Profile.Candidates);
            Hire();
            Assert.AreEqual(1, Profile.Characters.Count);
        }

        private void TapStaffQuickly(MainMenuViewModel menu)
        {
            for (int i = 0; i < 10; i++)
            {
                menu.ChangeStaff();
                _tapTime += 0.2f;
            }
        }

        private MainMenuViewModel OpenMenu(RoguelikeGameplayLauncher launcher = null)
        {
            RoguelikeLocalization localization = RoguelikeTestLevels.CreateLocalization(_definitions);
            return new MainMenuViewModel(
                launcher ?? new RoguelikeGameplayLauncher(),
                _stateManager,
                _hiring,
                new RoguelikeRaidPreparation(_stateManager, null, null),
                new RoguelikeCharacterCalculator(_definitions),
                _definitions,
                new RoguelikeItemDescriber(_definitions, localization),
                new RoguelikeOriginDescriber(_definitions, new RoguelikeItemDescriber(_definitions, localization), localization),
                localization,
                null,
                null);
        }

        [Test]
        public void HolyWaterAtHomeReachesThingsOfEveryoneAndOfTheStash()
        {
            RoguelikeCharacterState first = AddWarrior();
            RoguelikeCharacterState second = AddWarrior();
            RoguelikeCharacterState inRaid = AddWarrior();
            StartRaid(inRaid);
            RoguelikeItemState worn = second.FindItem(second.Equipment.Values.First());
            MakeCursed(worn, true);
            RoguelikeItemState carried = MakeCursed(Create("Dagger"), true);
            first.Items.Add(carried);
            first.Items.Add(MakeCursed(Create("Dagger"), false));
            RoguelikeItemState stored = MakeCursed(Create("Dagger"), true);
            Profile.Stash.Items.Add(stored);
            RoguelikeItemState far = MakeCursed(Create("Dagger"), true);
            inRaid.Items.Add(far);
            RoguelikeItemState water = Create("HolyWater");
            water.Count = 2;
            Profile.Stash.Items.Add(water);

            RoguelikeHomeItems items = new RoguelikeHomeItems(_stateManager, _definitions);
            CollectionAssert.AreEqual(new[] { worn.Uid, carried.Uid, stored.Uid },
                items.FindTargets(RoguelikeActivationKind.RemoveCurse, second.Id).Select(target => target.Item.Uid));
            Assert.IsFalse(items.TryApply(water.Uid, far.Uid));
            Assert.IsFalse(items.TryApply(carried.Uid, stored.Uid));
            Assert.AreEqual(2, water.Count);

            // The button is there for a thing of the common inventory, next to the two usual ones.
            RoguelikeOutfitViewModel outfit = OpenOutfit(first);
            outfit.Select(water.Uid);
            Assert.IsTrue(outfit.NeedsTarget && outfit.CanApply);
            Assert.IsNotNull(outfit.ActionTitle);
            Assert.IsNotNull(outfit.MoveTitle);
            outfit.Apply(water.Uid, worn.Uid);
            Assert.AreEqual(1, water.Count);
            Assert.IsFalse(RoguelikeItemProperties.IsCursed(worn, _definitions));
            Assert.AreEqual(1, worn.Properties.Count);
            Assert.IsTrue(second.IsEquipped(worn.Uid));
            Assert.IsNull(outfit.SelectedUid);
            Assert.IsNull(outfit.ActionTitle);
            Assert.IsNull(outfit.MoveTitle);
            Assert.IsNotEmpty(outfit.SelectedTitle);

            // The last bottle goes away, also from a backpack.
            Profile.Stash.Items.Remove(water);
            first.Items.Add(water);
            Assert.IsTrue(items.TryApply(water.Uid, stored.Uid));
            Assert.IsNull(first.FindItem(water.Uid));
            Assert.IsFalse(items.TryApply(water.Uid, carried.Uid));
        }

        [Test]
        public void ScrollAtHomeShowsEverythingAboutAThing()
        {
            RoguelikeCharacterState warrior = AddWarrior();
            RoguelikeItemState scroll = Create("IdentifyScroll");
            warrior.Items.Add(scroll);
            RoguelikeOutfitViewModel outfit = OpenOutfit(warrior);
            outfit.Select(scroll.Uid);
            Assert.IsTrue(outfit.NeedsTarget);
            Assert.IsFalse(outfit.CanApply);

            RoguelikeItemState stored = MakeCursed(Create("Dagger"), false);
            Profile.Stash.Items.Add(stored);
            outfit.Select(scroll.Uid);
            Assert.IsTrue(outfit.CanApply);
            outfit.Apply(scroll.Uid, stored.Uid);
            Assert.IsTrue(stored.Properties.TrueForAll(property => property.IsKnown));
            Assert.IsNull(warrior.FindItem(scroll.Uid));
        }

        private static RoguelikeItemState MakeCursed(RoguelikeItemState item, bool isKnown)
        {
            item.Properties = new List<RoguelikePropertyState>
            {
                new RoguelikePropertyState { Id = "Weakness", IsKnown = isKnown }, new RoguelikePropertyState { Id = "Curse", IsKnown = isKnown },
            };
            return item;
        }

        // The real one loads a scene.
        private static void RaiseFailed(RoguelikeSceneLauncher launcher)
        {
            FieldInfo field = typeof(RoguelikeSceneLauncher).GetField(
                nameof(RoguelikeSceneLauncher.Failed), BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action)field.GetValue(launcher)).Invoke();
        }

        private string SelectCandidate(MainMenuViewModel menu)
        {
            string id = Profile.Candidates[0].Id;
            menu.Select(id);
            return id;
        }

        private RoguelikeOutfitViewModel OpenOutfit(RoguelikeCharacterState character)
        {
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeEquipmentRules rules = new RoguelikeEquipmentRules(_definitions, calculator);
            RoguelikeLocalization localization = RoguelikeTestLevels.CreateLocalization(_definitions);
            RoguelikeOutfitViewModel outfit = new RoguelikeOutfitViewModel(
                null,
                null,
                _stateManager,
                new RoguelikeEquipmentLogic(rules, _stateManager),
                rules,
                _stashLogic,
                RoguelikeTestLevels.CreateHomeProgress(_definitions, _stateManager), new RoguelikeHomeItems(_stateManager, _definitions),
                calculator,
                _definitions,
                new RoguelikeItemDescriber(_definitions, localization),
                localization);
            outfit.Init(character.Id);
            return outfit;
        }

        private void Hire()
        {
            Assert.IsTrue(_hiring.TryPrepareCandidates());
            Assert.IsTrue(_hiring.TryHire(Profile.Candidates[0].Id));
        }

        private RoguelikeCharacterState AddWarrior()
        {
            RoguelikeCharacterState warrior = new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human");
            _stateManager.AddCharacter(warrior);
            return warrior;
        }

        private void StartRaid(RoguelikeCharacterState character, params RoguelikeEnemyState[] enemies)
        {
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(character.Id, enemies.ToList(), HALL)));
        }

        private void FillStash(int count)
        {
            for (int i = 0; i < count; i++)
                Profile.Stash.Items.Add(Create("Dagger"));
        }

        private static RoguelikeItemState Create(string itemId, int count = 1)
        {
            return new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = count };
        }

        private void Execute(RoguelikeHeroAction action)
        {
            Assert.IsTrue(_heroLogic.TryExecute(action, out _));
        }

        private void LoadGame()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(_saves);
            _stateManager.Load();
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            _stashLogic = new RoguelikeStashLogic(_definitions, new RoguelikeBackpackLogic(_definitions, calculator));
            RoguelikeLookLogic lookLogic = new RoguelikeLookLogic(_definitions, RoguelikeTestLevels.CreateLocalization(_definitions));
            _hiring = new RoguelikeHiring(
                _definitions, _stateManager, new RoguelikeCharacterFactory(_definitions), calculator, _stashLogic, lookLogic);
            _heroLogic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
            _travel = new RoguelikeRaidTravel(
                _stateManager, RoguelikeTestLevels.CreateLevelFactory(_definitions), new RoguelikeLevelMapCache(), calculator, _definitions);
        }
    }
}
