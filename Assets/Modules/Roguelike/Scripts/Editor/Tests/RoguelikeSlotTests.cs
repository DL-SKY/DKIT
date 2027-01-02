using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Slots for the head, the feet and rings, and the things for them.
    /// </summary>
    public sealed class RoguelikeSlotTests
    {
        private static readonly RoguelikeItemType[] NEW_TYPES = { RoguelikeItemType.Helmet, RoguelikeItemType.Boots, RoguelikeItemType.Ring };

        private static readonly string[] HALL =
        {
            "######",
            "#....#",
            "#<...#",
            "######",
        };

        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeCharacterCalculator _calculator;
        private RoguelikeEquipmentRules _rules;
        private RoguelikeEquipmentLogic _equipment;
        private RoguelikeHeroLogic _logic;
        private RoguelikeLocalization _localization;
        private RoguelikeItemDescriber _describer;

        private RoguelikeCharacterState Hero => _stateManager.State.Characters[0];
        private RoguelikeCharacterStats Stats => _calculator.Calculate(Hero);

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _localization = RoguelikeTestLevels.CreateLocalization(_definitions);
            _describer = new RoguelikeItemDescriber(_definitions, _localization);
            _saves = new RoguelikeMemorySaveManager();
            LoadGame();
        }

        [TestCase("Human", "RightHand LeftHand RightRing LeftRing Head Body Feet")]
        [TestCase("Dwarf", "RightHand LeftHand RightRing LeftRing Head Body Feet")]
        [TestCase("Elf", "RightHand LeftHand RightRing LeftRing Head Body Feet")]
        [TestCase("Gnome", "RightHand LeftHand RightRing LeftRing Head Body Feet")]
        [TestCase("Goblin", "RightHand LeftHand RightRing LeftRing Head Body Feet")]
        [TestCase("Orc", "RightHand LeftHand RightRing LeftRing Head Body Feet")]
        [TestCase("Tengu", "RightHand LeftHand RightRing LeftRing Head Body")]
        [TestCase("Dragonborn", "RightHand LeftHand RightRing LeftRing Body Feet")]
        public void RaceHasItsSlots(string raceId, string slotIds)
        {
            Assert.AreEqual(slotIds, string.Join(" ", _definitions.Races[raceId].Slots.Select(slot => slot.Id)));
        }

        [Test]
        public void DefinitionsAreRightAndNewThingsAreFoundOnEveryLevel()
        {
            List<string> issues = new List<string>();
            RoguelikeCharactersValidation.CheckCatalog(_definitions, issues);
            Assert.IsEmpty(issues, string.Join("\n", issues));
            foreach (RoguelikeItemType type in NEW_TYPES)
            {
                List<string> ids = _definitions.Items.Values.Where(item => item.Type == type).Select(item => item.Id).ToList();
                Assert.AreEqual(4, ids.Count, type.ToString());
                foreach (RoguelikeLevelDef level in _definitions.Levels.Values)
                    CollectionAssert.IsSubsetOf(ids, level.Loot.Items.Where(item => item.Weight > 0).Select(item => item.Id), level.Id);
            }
        }

        [Test]
        public void EveryNewThingIsWornAndChangesTheNumbers()
        {
            foreach (RoguelikeItemDef definition in _definitions.Items.Values.Where(item => NEW_TYPES.Contains(item.Type)))
            {
                AddHero("Human");
                string before = GetNumbers();
                RoguelikeItemState item = Give(definition.Id);
                Assert.AreEqual(before, GetNumbers(), definition.Id);
                Assert.IsTrue(_equipment.TryEquip(Hero.Id, item.Uid), definition.Id);
                Assert.AreNotEqual(before, GetNumbers(), definition.Id);
                Assert.IsFalse(Stats.HasUnknown, definition.Id);
                Assert.AreEqual(GetNumbers(), GetNumbers(_calculator.CalculateKnown(Hero)), definition.Id);
                Assert.IsTrue(_equipment.TryTakeOff(Hero.Id, item.Uid), definition.Id);
                Assert.AreEqual(before, GetNumbers(), definition.Id);
            }
        }

        [Test]
        public void TwoEqualRingsAreWornAtOnceAndAddUp()
        {
            AddHero("Human");
            int health = Stats.MaxHealth;
            RoguelikeItemState[] rings = { Give("VitalityRing"), Give("VitalityRing"), Give("MightRing") };
            foreach (RoguelikeItemState ring in rings)
                Assert.IsTrue(_equipment.TryEquip(Hero.Id, ring.Uid));

            // The third ring takes the place of the first one.
            Assert.IsFalse(Hero.IsEquipped(rings[0].Uid));
            Assert.AreEqual(rings[1].Uid, Hero.Equipment["LeftRing"]);
            Assert.AreEqual(rings[2].Uid, Hero.Equipment["RightRing"]);
            Assert.AreEqual(health + 4, Stats.MaxHealth);

            Assert.IsTrue(_equipment.TryEquip(Hero.Id, rings[0].Uid, "RightRing"));
            Assert.AreEqual(health + 8, Stats.MaxHealth);
            Assert.IsFalse(_equipment.TryEquip(Hero.Id, rings[0].Uid, "RightHand"));
        }

        [Test]
        public void SecondHelmetTakesThePlaceOfTheFirst()
        {
            AddHero("Human");
            RoguelikeItemState cap = Give("LeatherCap");
            RoguelikeItemState helm = Give("IronHelm");
            int armor = Stats.ArmorClass;
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, cap.Uid));
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, helm.Uid));
            Assert.IsFalse(Hero.IsEquipped(cap.Uid));
            Assert.AreEqual(armor + 2, Stats.ArmorClass);
        }

        [TestCase("Tengu", "LeatherBoots", "LeatherCap", "Ноги")]
        [TestCase("Dragonborn", "LeatherCap", "LeatherBoots", "Голова")]
        public void RaceWithoutASlotIsToldWhy(string raceId, string refusedId, string fittingId, string slotName)
        {
            AddHero(raceId);
            RoguelikeItemState refused = Give(refusedId);
            Assert.IsFalse(_rules.HasSlotsFor(Hero, refusedId));
            Assert.IsFalse(_rules.IsBlockedByCurse(Hero, refusedId));
            Assert.IsFalse(_equipment.TryEquip(Hero.Id, refused.Uid));
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, Give(fittingId).Uid));

            RoguelikeOutfitViewModel outfit = CreateOutfit();
            outfit.Select(refused.Uid);
            Assert.IsFalse(outfit.CanAct);
            StringAssert.Contains("нет слота", outfit.SelectedText);
            Assert.AreEqual(6, outfit.Worn.Count);

            // The common inventory tells it before the thing is taken.
            outfit.Move();
            outfit.Select(_stateManager.State.Stash.Items.Single().Uid);
            StringAssert.Contains("нет слота", outfit.SelectedText);

            RoguelikeOriginDescriber origins = new RoguelikeOriginDescriber(_definitions, _describer, _localization);
            StringAssert.Contains("Нет слота «" + slotName + "»", origins.DescribeRace(raceId).Text);
            StringAssert.DoesNotContain("Нет слота", origins.DescribeRace("Elf").Text);
        }

        [TestCase("RenewalRing", "FortuneRing")]
        [TestCase("IronHelm", "LeatherCap")]
        [TestCase("IronBoots", "LeatherBoots")]
        public void CursedThingInANewSlotIsHeldTillTheCurseIsRemoved(string cursedId, string otherId)
        {
            AddHero("Human");
            StartRaid();
            RoguelikeItemState cursed = Give(cursedId, "GreatVitality", "Weakness", "Curse");
            RoguelikeItemState other = Give(otherId);
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.Equip, cursed);
            Assert.IsTrue(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.CurseFound));
            Assert.IsTrue(_logic.IsHeld(cursed.Uid));
            Assert.IsFalse(_logic.CanTakeOff(cursed.Uid));

            // A ring has another slot, a helmet and boots do not.
            bool isRing = _definitions.Items[otherId].Type == RoguelikeItemType.Ring;
            Assert.AreEqual(isRing, _logic.CanEquip(other.Uid));
            Assert.AreEqual(!isRing, _logic.IsBlockedByCurse(other.ItemId));
            LoadGame();
            Assert.IsTrue(_rules.IsHeld(Hero, cursed.Uid));

            _stateManager.State.Raid = null;
            RoguelikeItemState water = Give("HolyWater");
            Assert.IsTrue(new RoguelikeHomeItems(_stateManager, _definitions).TryApply(water.Uid, cursed.Uid));
            Assert.IsTrue(_equipment.TryTakeOff(Hero.Id, cursed.Uid));
        }

        [Test]
        public void TwoCursedRingsBlockTheThirdOne()
        {
            AddHero("Human");
            RoguelikeItemState first = Give("VitalityRing", "Curse");
            RoguelikeItemState second = Give("MightRing", "Curse");
            RoguelikeItemState third = Give("FortuneRing");
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, first.Uid));
            Assert.IsFalse(_rules.IsBlockedByCurse(Hero, third.ItemId));
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, second.Uid));
            Assert.IsTrue(_rules.IsBlockedByCurse(Hero, third.ItemId));
            Assert.IsFalse(_equipment.TryEquip(Hero.Id, third.Uid));
        }

        [Test]
        public void RingGoesNextToACursedOne()
        {
            AddHero("Human");
            RoguelikeItemState cursed = Give("VitalityRing", "Curse");
            RoguelikeItemState worn = Give("MightRing");
            RoguelikeItemState other = Give("FortuneRing");
            foreach (RoguelikeItemState ring in new[] { cursed, worn, other })
                Assert.IsTrue(_equipment.TryEquip(Hero.Id, ring.Uid));

            Assert.IsTrue(Hero.IsEquipped(cursed.Uid));
            Assert.IsFalse(Hero.IsEquipped(worn.Uid));
            Assert.IsTrue(Hero.IsEquipped(other.Uid));
        }

        [Test]
        public void FoundThingGetsNoSecondPropertyOfItsGroup()
        {
            RoguelikeRandom random = RoguelikeRandom.FromState(3);
            foreach (RoguelikeItemDef item in _definitions.Items.Values.Where(item => item.Properties.Count > 0))
            {
                HashSet<string> groups = new HashSet<string>(item.Properties.Select(id => _definitions.Properties[id].Group));
                for (int i = 0; i < 500; i++)
                {
                    List<RoguelikePropertyState> rolled = RoguelikeItemProperties.Roll(item, 100, _definitions, random);
                    Assert.IsFalse(rolled.Exists(property => groups.Contains(_definitions.Properties[property.Id].Group)), item.Id);
                }
            }
        }

        [Test]
        public void ConstantPropertyIsAlwaysTold()
        {
            StringAssert.Contains("Живучесть: здоровье +4", _describer.Describe("VitalityRing"));
            AddHero("Human");
            RoguelikeItemState hood = Give("HunterHood");
            StringAssert.Contains("Острота", _describer.Describe(hood));
            Assert.AreEqual(RoguelikeItemMark.None, _describer.GetMark(hood));
        }

        [Test]
        public void ProfileFromBeforeTheNewSlotsWorks()
        {
            AddHero("Tengu");
            StartRaid();
            // Only the old slots are known to such a profile.
            CollectionAssert.IsSubsetOf(Hero.Equipment.Keys, new[] { "RightHand", "LeftHand", "Body" });
            string json = _saves.Json;
            LoadGame();
            _stateManager.TakeOffLostItems(_rules);
            Assert.AreEqual(json, JsonConvert.SerializeObject(_stateManager.State));
            Assert.AreEqual(0, Stats.BackpackUsed);
            Execute(RoguelikeHeroCommand.Equip, Give("MightRing"));
            Assert.AreEqual(1, Hero.Items.Count(item => item.ItemId == "MightRing" && Hero.IsEquipped(item.Uid)));
        }

        [Test]
        public void RaceNeedsAsManyRingsAsHands()
        {
            RoguelikeRaceDef human = _definitions.Races["Human"];
            human.Slots.RemoveAll(slot => slot.Id == "LeftRing");
            List<string> issues = new List<string>();
            RoguelikeCharactersValidation.CheckRace(human, issues);
            Assert.AreEqual(1, issues.Count);
            StringAssert.Contains("hands 2, rings 1", issues[0]);
        }

        [Test]
        public void BrokenConstantPropertiesAreReported()
        {
            AssertItemIssue("VitalityRing", "needs Properties");
            AssertItemIssue("VitalityRing", "'Nope' does not exist", "Nope");
            AssertItemIssue("VitalityRing", "a curse must not", "Curse");
            AssertItemIssue("VitalityRing", "more than one property of the group", "Vitality", "GreatVitality");
            AssertItemIssue("HealingPotion", "only a worn item", "Vitality");
        }

        [Test]
        public void SlotNamesAreInEveryLanguage([Values(SystemLanguage.Russian, SystemLanguage.English)] SystemLanguage language)
        {
            Assert.IsTrue(_localization.TrySelect(language));
            List<string> names = _definitions.Races["Human"].Slots.Select(_describer.GetSlotName).ToList();
            // Only the two rings are called the same.
            Assert.AreEqual(6, names.Distinct().Count());
            Assert.IsFalse(names.Exists(name => name.Contains(".")));
        }

        private void AssertItemIssue(string itemId, string expected, params string[] propertyIds)
        {
            RoguelikeItemDef item = _definitions.Items[itemId];
            List<string> old = item.Properties;
            item.Properties = propertyIds.ToList();
            List<string> issues = new List<string>();
            RoguelikeCharactersValidation.CheckItem(item, _definitions.Races.Values.ToList(), _definitions, issues);
            item.Properties = old;
            Assert.AreEqual(1, issues.Count, string.Join("\n", issues));
            StringAssert.Contains(expected, issues[0]);
        }

        private string GetNumbers()
        {
            return GetNumbers(Stats);
        }

        private static string GetNumbers(RoguelikeCharacterStats stats)
        {
            return string.Join(" ", stats.Stats.Strength, stats.Stats.Dexterity, stats.Stats.Magic, stats.Stats.Luck, stats.MaxHealth, stats.ArmorClass,
                stats.BackpackSize, stats.CritChance, stats.Bonuses.Sum(bonus => bonus.HealAmount));
        }

        private RoguelikeOutfitViewModel CreateOutfit()
        {
            RoguelikeOutfitViewModel outfit = new RoguelikeOutfitViewModel(
                null, null, _stateManager, _equipment, _rules, new RoguelikeStashLogic(_definitions, new RoguelikeBackpackLogic(_definitions, _calculator)),
                RoguelikeTestLevels.CreateHomeProgress(_definitions, _stateManager), new RoguelikeHomeItems(_stateManager, _definitions),
                _calculator, _definitions, _describer, _localization);
            outfit.Init(Hero.Id);
            return outfit;
        }

        private void AddHero(string raceId)
        {
            _saves = new RoguelikeMemorySaveManager();
            LoadGame();
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create("Warrior", raceId));
        }

        private RoguelikeItemState Give(string itemId, params string[] propertyIds)
        {
            RoguelikeItemState item = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId };
            if (propertyIds.Length > 0)
                item.Properties = propertyIds.Select(id => new RoguelikePropertyState { Id = id }).ToList();

            Hero.Items.Add(item);
            return item;
        }

        private void StartRaid()
        {
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(Hero.Id, new List<RoguelikeEnemyState>(), HALL)));
        }

        private RoguelikeTurn Execute(RoguelikeHeroCommand command, RoguelikeItemState item)
        {
            Assert.IsTrue(_logic.TryExecute(new RoguelikeHeroAction(command, itemUid: item.Uid), out RoguelikeTurn turn));
            return turn;
        }

        private void LoadGame()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(_saves);
            _stateManager.Load();
            _calculator = new RoguelikeCharacterCalculator(_definitions);
            _rules = new RoguelikeEquipmentRules(_definitions, _calculator);
            _equipment = new RoguelikeEquipmentLogic(_rules, _stateManager);
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
        }
    }
}
