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

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Properties of found items: unknown ones, curses and the ways to learn and to remove them.
    /// </summary>
    public sealed class RoguelikePropertyTests
    {
        private static readonly string[] HALL =
        {
            "##########",
            "#........#",
            "#<.......#",
            "#........#",
            "##########",
        };

        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeHeroLogic _logic;
        private RoguelikeCharacterCalculator _calculator;
        private RoguelikeEquipmentRules _rules;
        private RoguelikeEquipmentLogic _equipment;
        private RoguelikeStashLogic _stash;
        private RoguelikeItemDescriber _describer;

        private RoguelikeRaidState Raid => _stateManager.State.Raid;
        private RoguelikeCharacterState Hero => _stateManager.State.Characters[0];

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _definitions.Rules.LearnChance = 0;
            _definitions.Rules.MinLearnChance = 0;
            _saves = new RoguelikeMemorySaveManager();
            _describer = new RoguelikeItemDescriber(_definitions, RoguelikeTestLevels.CreateLocalization(_definitions));
            LoadGame();
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human"));
        }

        [Test]
        public void ItemWithoutPropertiesIsSavedAsBefore()
        {
            string json = JsonConvert.SerializeObject(new RoguelikeItemState { Uid = "1", ItemId = "Dagger" });
            Assert.AreEqual("{\"Uid\":\"1\",\"ItemId\":\"Dagger\",\"Count\":1}", json);
            Assert.IsNull(JsonConvert.DeserializeObject<RoguelikeItemState>(json).Properties);
        }

        [Test]
        public void LostPropertyDoesNotBreakTheItem()
        {
            StartRaid();
            RoguelikeItemState armor = Give("StuddedArmor", false, "NoSuchProperty");
            armor.Properties.Add(null);
            Assert.IsNotNull(_calculator.Calculate(Hero));
            Assert.IsFalse(_describer.HasUnknown(armor));
            Execute(RoguelikeHeroCommand.Equip, armor);
            Execute(RoguelikeHeroCommand.TakeOff, armor);
        }

        [Test]
        public void UnknownPropertyWorksAndIsNotTold()
        {
            StartRaid();
            RoguelikeItemState armor = Give("StuddedArmor", false, "Might", "Vitality");
            string plain = _describer.Describe("StuddedArmor");
            string text = _describer.Describe(armor);
            StringAssert.StartsWith(plain, text);
            foreach (string id in new[] { "Might", "Vitality" })
                StringAssert.DoesNotContain(_describer.GetPropertyName(id), text);

            // The text is the same whatever is hidden, or the number of properties would give a curse away.
            Assert.AreEqual(text, _describer.Describe(Give("StuddedArmor", false, "GreatMight", "Fragility", "Curse")));

            RoguelikeCharacterStats before = _calculator.Calculate(Hero);
            Execute(RoguelikeHeroCommand.Equip, armor);
            RoguelikeCharacterStats real = _calculator.Calculate(Hero);
            RoguelikeCharacterStats known = _calculator.CalculateKnown(Hero);
            Assert.AreEqual(before.Stats.Strength + 1, real.Stats.Strength);
            Assert.AreEqual(before.MaxHealth + 4, real.MaxHealth);
            Assert.AreEqual(before.Stats.Strength, known.Stats.Strength);
            Assert.IsTrue(known.HasUnknown);
        }

        [Test]
        public void PropertyInTheBackpackDoesNothing()
        {
            int health = _calculator.Calculate(Hero).MaxHealth;
            Give("StuddedArmor", true, "GreatVitality");
            Assert.AreEqual(health, _calculator.Calculate(Hero).MaxHealth);
        }

        [Test]
        public void HealthFallsToTheNewMaximumAndDoesNotGrow()
        {
            StartRaid();
            Raid.Hero.Health = _calculator.Calculate(Hero).MaxHealth;
            RoguelikeItemState sick = Give("StuddedArmor", false, "Sickness");
            int health = Raid.Hero.Health;
            Execute(RoguelikeHeroCommand.Equip, sick);
            Assert.AreEqual(health - 4, Raid.Hero.Health);
            Execute(RoguelikeHeroCommand.TakeOff, sick);
            Assert.AreEqual(health - 4, Raid.Hero.Health);
        }

        [Test]
        public void CurseIsFoundWhenWornAndHoldsTheItemInARaid()
        {
            StartRaid();
            RoguelikeItemState cursed = Give("StuddedArmor", false, "GreatSturdiness", "Weakness", "Curse");
            RoguelikeItemState other = Give("StuddedArmor", true);
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.Equip, cursed);
            Assert.AreEqual("Curse", turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.CurseFound).PropertyId);
            LoadGame();
            cursed = Hero.FindItem(cursed.Uid);
            Assert.AreEqual(RoguelikeItemMark.Cursed, _describer.GetMark(cursed));
            Assert.IsTrue(_describer.HasUnknown(cursed));

            Assert.IsFalse(_logic.CanTakeOff(cursed.Uid));
            Assert.IsFalse(_logic.CanEquip(other.Uid));
            Assert.IsTrue(_logic.IsBlockedByCurse(other.ItemId));
            Assert.IsFalse(_logic.TryThrow(cursed.Uid));
            Assert.IsTrue(_logic.TryExecute(new RoguelikeHeroAction(RoguelikeHeroCommand.TakeOff, itemUid: cursed.Uid), out turn));
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, turn.Move.Kind);
            Assert.IsTrue(Hero.IsEquipped(cursed.Uid));
        }

        [Test]
        public void CursedItemInTheBackpackIsFree()
        {
            StartRaid();
            RoguelikeItemState cursed = Give("StuddedArmor", true, "Curse");
            Assert.IsTrue(_logic.TryThrow(cursed.Uid));
        }

        [Test]
        public void TwoHandedWeaponDoesNotPushACursedItemOut()
        {
            Hero.Equipment.Remove("LeftHand");
            Hero.Equipment.Remove("RightHand");
            RoguelikeItemState shield = Give(FindShield(), true, "Curse");
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, shield.Uid));
            RoguelikeItemState great = Give("GreatSword", true);
            Assert.IsFalse(_equipment.TryEquip(Hero.Id, great.Uid));
            string[] hands = { "RightHand", "LeftHand" };
            Assert.IsFalse(_stateManager.EquipItem(_rules, Hero.Id, great.Uid, hands));

            // The other hand is free, but only weapons go in pairs.
            RoguelikeItemState second = Give(FindShield(), true);
            Assert.IsFalse(_equipment.TryEquip(Hero.Id, second.Uid));
            Assert.IsTrue(_rules.IsBlockedByCurse(Hero, second.ItemId));
            RoguelikeItemState dagger = Give("Dagger", true);
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, dagger.Uid));
            Assert.IsTrue(Hero.IsEquipped(shield.Uid));
        }

        [Test]
        public void CurseIsNotRemovedAtHomeForGold()
        {
            RoguelikeItemState cursed = Give("StuddedArmor", false, "Sturdiness", "Curse");
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, cursed.Uid));
            Assert.IsFalse(_equipment.TryTakeOff(Hero.Id, cursed.Uid));
            Assert.IsFalse(_stateManager.TakeOffItem(_rules, Hero.Id, cursed.Uid));
            Assert.IsFalse(_stateManager.StoreItem(_stash, Hero.Id, cursed.Uid));

            _stateManager.State.Gold = _definitions.Rules.CurseRemovalPrice + 1;
            Assert.IsFalse(_equipment.CanRemoveCurse(Hero.Id, cursed.Uid));
            Assert.IsFalse(_equipment.TryRemoveCurse(Hero.Id, cursed.Uid));
            Assert.AreEqual(_definitions.Rules.CurseRemovalPrice + 1, _stateManager.State.Gold);
            Assert.IsTrue(Hero.IsEquipped(cursed.Uid));
            Assert.IsTrue(RoguelikeItemProperties.IsCursed(cursed, _definitions));
            Assert.IsFalse(_equipment.TryTakeOff(Hero.Id, cursed.Uid));
        }

        [Test]
        public void OutfitWindowDoesNotRemoveACurseForGold()
        {
            RoguelikeItemState cursed = Give("StuddedArmor", false, "Curse");
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, cursed.Uid));
            RoguelikeLocalization localization = RoguelikeTestLevels.CreateLocalization(_definitions);
            RoguelikeOutfitViewModel window = new RoguelikeOutfitViewModel(
                null, null, _stateManager, _equipment, _rules, _stash, RoguelikeTestLevels.CreateHomeProgress(_definitions, _stateManager), new RoguelikeHomeItems(_stateManager, _definitions), _calculator, _definitions, _describer, localization);
            window.Init(Hero.Id);
            _stateManager.State.Gold = _definitions.Rules.CurseRemovalPrice;
            window.Select(cursed.Uid);
            Assert.AreEqual(localization.Get(RoguelikeTextKeys.COMMON_TAKE_OFF), window.ActionTitle);
            Assert.IsFalse(window.CanAct);
            Assert.IsFalse(window.CanMove);
            StringAssert.Contains(localization.Get(RoguelikeTextKeys.COMMON_CURSE_HOLDS), window.SelectedText);
            StringAssert.DoesNotContain(_definitions.Rules.CurseRemovalPrice.ToString(), window.ActionTitle);
            window.Act();
            Assert.AreEqual(_definitions.Rules.CurseRemovalPrice, _stateManager.State.Gold);
            Assert.IsTrue(RoguelikeItemProperties.IsCursed(cursed, _definitions));
        }

        [Test]
        public void DismissedCharacterLeavesPricedThingsIncludingCursedOnes()
        {
            RoguelikeItemState worn = Give("StuddedArmor", false, "Curse");
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, worn.Uid));
            RoguelikeItemState carried = Give("Dagger", false, "Might", "Curse");
            Assert.IsTrue(_stateManager.DismissCharacter(_stash, Hero.Id));
            List<RoguelikeItemState> stored = _stateManager.State.Stash.Items;
            Assert.IsTrue(stored.Exists(item => item.Uid == worn.Uid));
            // Things keep their properties and stay unknown.
            RoguelikeItemState found = stored.Single(item => item.Uid == carried.Uid);
            CollectionAssert.AreEqual(new[] { "Might", "Curse" }, found.Properties.Select(property => property.Id));
            Assert.IsTrue(found.Properties.TrueForAll(property => !property.IsKnown));
        }

        [Test]
        public void PropertiesSurviveTheFloorAndTheSave()
        {
            StartRaid();
            RoguelikeItemState dagger = Give("Dagger", false, "Might", "Clumsiness");
            dagger.Properties[0].IsKnown = true;
            Assert.IsTrue(_logic.TryThrow(dagger.Uid));
            LoadGame();
            RoguelikeItemState lying = Raid.FloorItems.Single().Item;
            CollectionAssert.AreEqual(new[] { true, false }, lying.Properties.Select(property => property.IsKnown));

            Raid.FloorItems.Single().Cell = new RoguelikeCellState { X = 2, Y = 2 };
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.StepForward);
            Assert.IsTrue(turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.ItemTaken).HasUnknown);
            CollectionAssert.AreEqual(new[] { "Might", "Clumsiness" }, Hero.FindItem(dagger.Uid).Properties.Select(property => property.Id));
        }

        [Test]
        public void WornItemIsLearnedOnePropertyATurn()
        {
            StartRaid();
            RoguelikeItemState worn = Give("StuddedArmor", false, "Might", "Vitality");
            RoguelikeItemState carried = Give("Dagger", false, "Might");
            Execute(RoguelikeHeroCommand.Equip, worn);
            _definitions.Rules.MinLearnChance = 100;
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual("Might", turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.PropertyLearned).PropertyId);
            Assert.AreEqual(1, worn.Properties.Count(property => property.IsKnown));
            Execute(RoguelikeHeroCommand.Wait);
            Assert.IsFalse(_describer.HasUnknown(worn));
            StringAssert.Contains(_describer.GetPropertyName("Vitality"), _describer.Describe(worn));
            Assert.IsEmpty(Execute(RoguelikeHeroCommand.Wait).Events);
            Assert.IsTrue(_describer.HasUnknown(carried));
        }

        [TestCase(-3, 1)]
        [TestCase(0, 1)]
        [TestCase(4, 4)]
        [TestCase(500, 100)]
        public void ChanceToLearnDependsOnMagic(int magic, int expected)
        {
            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            definitions.Init();
            Assert.AreEqual(expected, definitions.Rules.GetLearnChance(magic));
        }

        [Test]
        public void ScrollShowsEverythingAndIsSpent()
        {
            StartRaid();
            RoguelikeItemState cursed = Give("Dagger", false, "GreatMight", "Fragility", "Curse");
            Assert.IsFalse(_logic.CanIdentify(cursed.Uid));
            RoguelikeItemState scroll = Give("IdentifyScroll", true);
            scroll.Count = 2;
            RoguelikeItemState plain = Give("Dagger", true);
            Assert.IsFalse(_logic.CanIdentify(plain.Uid));
            Assert.IsFalse(_logic.CanIdentify(scroll.Uid));

            int turnCount = Raid.TurnCount;
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.Identify, cursed);
            Assert.AreEqual(cursed.ItemId, turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.ItemIdentified).ItemId);
            Assert.AreEqual(turnCount + 1, Raid.TurnCount);
            Assert.AreEqual(1, scroll.Count);
            LoadGame();
            cursed = Hero.FindItem(cursed.Uid);
            Assert.IsTrue(cursed.Properties.TrueForAll(property => property.IsKnown));
            Assert.IsFalse(_logic.CanIdentify(cursed.Uid));
        }

        [Test]
        public void HolyWaterRemovesOnlyTheCurse()
        {
            StartRaid();
            RoguelikeItemState worn = Give("StuddedArmor", false, "Weakness", "Sickness", "Curse");
            Execute(RoguelikeHeroCommand.Equip, worn);
            Assert.IsTrue(_logic.IsHeld(worn.Uid));
            Assert.IsFalse(_logic.CanRemoveCurse(worn.Uid));
            RoguelikeItemState water = Give("HolyWater", true);
            water.Count = 2;
            Assert.IsFalse(_logic.CanRemoveCurse(water.Uid));
            Assert.IsFalse(_logic.CanDrink(water.Uid));

            int turnCount = Raid.TurnCount;
            int health = Raid.Hero.Health;
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.RemoveCurse, worn);
            Assert.AreEqual(worn.ItemId, turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.CurseRemoved).ItemId);
            Assert.AreEqual(turnCount + 1, Raid.TurnCount);
            Assert.AreEqual(health, Raid.Hero.Health);
            LoadGame();
            worn = Hero.FindItem(worn.Uid);
            Assert.AreEqual(1, Hero.FindItem(water.Uid).Count);
            // The drawbacks are still there and still unknown.
            CollectionAssert.AreEqual(new[] { "Weakness", "Sickness" }, worn.Properties.Select(property => property.Id));
            Assert.IsTrue(worn.Properties.TrueForAll(property => !property.IsKnown));
            Assert.AreEqual(RoguelikeItemMark.Unknown, _describer.GetMark(worn));
            Assert.IsTrue(Hero.IsEquipped(worn.Uid));
            Assert.IsFalse(_logic.CanRemoveCurse(worn.Uid));
            Execute(RoguelikeHeroCommand.TakeOff, worn);

            // The same in the backpack, and the last bottle is gone.
            RoguelikeItemState carried = Give("Dagger", true, "Curse");
            Execute(RoguelikeHeroCommand.RemoveCurse, carried);
            Assert.IsNull(carried.Properties);
            Assert.IsNull(Hero.FindItem(water.Uid));
        }

        [Test]
        public void HolyWaterDoesNotTellAboutAHiddenCurse()
        {
            StartRaid();
            RoguelikeItemState water = Give("HolyWater", true);
            RoguelikeItemState cursed = Give("Dagger", false, "Weakness", "Curse");
            RoguelikeItemState other = Give("Dagger", false, "Might");
            RoguelikeItemState plain = Give("Dagger", true, "Weakness");
            int turnCount = Raid.TurnCount;
            foreach (RoguelikeItemState item in new[] { cursed, other, plain })
            {
                Assert.IsFalse(_logic.CanRemoveCurse(item.Uid));
                Assert.IsTrue(_logic.TryExecute(new RoguelikeHeroAction(RoguelikeHeroCommand.RemoveCurse, itemUid: item.Uid), out RoguelikeTurn turn));
                Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, turn.Move.Kind);
            }

            Assert.AreEqual(turnCount, Raid.TurnCount);
            Assert.AreEqual(1, water.Count);
            Assert.AreEqual(_describer.Describe(other), _describer.Describe(cursed));
            Assert.AreEqual(_describer.GetMark(other), _describer.GetMark(cursed));
        }

        [Test]
        public void HitChanceIsNotSureWithUnknownProperties()
        {
            _stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(
                Hero.Id, new List<RoguelikeEnemyState> { RoguelikeTestLevels.CreateEnemy(1, 2, 2) }, HALL));
            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget before));
            Assert.IsFalse(before.IsHitUnsure);
            RoguelikeItemState body = Hero.FindEquipped("Body");
            body.Properties = new List<RoguelikePropertyState> { new RoguelikePropertyState { Id = "GreatMight" } };
            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget target));
            Assert.IsTrue(target.IsHitUnsure);
            Assert.AreEqual(before.HitPercent, target.HitPercent);
            // After several misses the hit is sure whatever is unknown.
            Raid.MissCount = _definitions.Rules.MissesBeforeSureHit;
            Assert.IsTrue(_logic.TryGetTarget(out target));
            Assert.IsFalse(target.IsHitUnsure);
            Assert.AreEqual(100, target.HitPercent);
            Raid.MissCount = 0;
            body.Properties[0].IsKnown = true;
            Assert.IsTrue(_logic.TryGetTarget(out target));
            Assert.IsFalse(target.IsHitUnsure);
            Assert.Greater(target.HitPercent, before.HitPercent);
        }

        [Test]
        public void FoundItemsHavePropertiesAndSomeAreCursed()
        {
            RoguelikeRandom random = RoguelikeRandom.FromState(7);
            const int COUNT = 4000;
            foreach (string itemId in new[] { "Dagger", "StuddedArmor", FindShield() })
            {
                RoguelikeItemDef item = _definitions.Items[itemId];
                int found = 0;
                int cursed = 0;
                for (int i = 0; i < COUNT; i++)
                {
                    List<RoguelikePropertyState> properties = RoguelikeItemProperties.Roll(item, 40, _definitions, random);
                    if (properties == null)
                        continue;

                    found++;
                    List<RoguelikePropertyDef> definitions = properties.Select(property => _definitions.Properties[property.Id]).ToList();
                    Assert.IsTrue(properties.TrueForAll(property => !property.IsKnown));
                    CollectionAssert.AllItemsAreUnique(definitions.Select(property => property.Group));
                    Assert.IsTrue(definitions.TrueForAll(property => RoguelikeItemProperties.IsFor(property, item)));
                    if (!definitions.Exists(property => property.Kind == RoguelikePropertyKind.Curse))
                        continue;

                    cursed++;
                    Assert.IsTrue(definitions.Exists(property => property.Kind == RoguelikePropertyKind.Bad));
                }

                Assert.AreEqual(0.4f, (float)found / COUNT, 0.04f, itemId);
                Assert.AreEqual(0.1f, (float)cursed / found, 0.03f, itemId);
            }
        }

        [Test]
        public void CursedItemMayHaveOnlyDrawbacks()
        {
            RoguelikeRandom random = RoguelikeRandom.FromState(11);
            // The ring always gives strength, so a found one never lowers it.
            foreach (string itemId in new[] { "Dagger", "StuddedArmor", FindShield(), "MightRing" })
            {
                int cursed = 0;
                int[] bad = new int[3];
                for (int i = 0; i < 8000; i++)
                {
                    List<RoguelikePropertyState> properties = RoguelikeItemProperties.Roll(_definitions.Items[itemId], 100, _definitions, random);
                    List<RoguelikePropertyDef> definitions = properties.Select(property => _definitions.Properties[property.Id]).ToList();
                    if (!definitions.Exists(property => property.Kind == RoguelikePropertyKind.Curse))
                        continue;

                    cursed++;
                    CollectionAssert.AllItemsAreUnique(definitions.Select(property => property.Group));
                    if (definitions.TrueForAll(property => property.Kind == RoguelikePropertyKind.Curse || property.Kind == RoguelikePropertyKind.Bad))
                        bad[definitions.Count - 1]++;
                }

                Assert.AreEqual(0, bad[0], itemId);
                Assert.AreEqual(0.3f, (float)bad[1] / cursed, 0.07f, itemId);
                Assert.AreEqual(0.2f, (float)bad[2] / cursed, 0.07f, itemId);
            }
        }

        [Test]
        public void ItemWithOnlyDrawbacksIsDescribedWhenItIsLearned()
        {
            StartRaid();
            RoguelikeItemState cursed = Give("Dagger", false, "Curse", "Misfortune", "Fragility");
            Give("IdentifyScroll", true);
            Give("HolyWater", true);
            Assert.AreEqual(RoguelikeItemMark.Unknown, _describer.GetMark(cursed));
            Execute(RoguelikeHeroCommand.Identify, cursed);
            Assert.AreEqual(RoguelikeItemMark.Cursed, _describer.GetMark(cursed));
            foreach (string id in new[] { "Curse", "Misfortune", "Fragility" })
                StringAssert.Contains(_describer.GetPropertyName(id), _describer.Describe(cursed));

            Execute(RoguelikeHeroCommand.RemoveCurse, cursed);
            Assert.AreEqual(RoguelikeItemMark.None, _describer.GetMark(cursed));
            string text = _describer.Describe(cursed);
            StringAssert.DoesNotContain(_describer.GetPropertyName("Curse"), text);
            StringAssert.Contains(_describer.GetPropertyName("Misfortune"), text);
            StringAssert.Contains(_describer.GetPropertyName("Fragility"), text);
        }

        [Test]
        public void ThingsThatAreNotWornHaveNoProperties()
        {
            long state = 5;
            RoguelikeRandom random = RoguelikeRandom.FromState(state);
            foreach (RoguelikeItemDef item in _definitions.Items.Values.Where(item => item.SlotCount == 0))
                Assert.IsNull(RoguelikeItemProperties.Roll(item, 100, _definitions, random), item.Id);

            Assert.AreEqual(state, random.State);
        }

        [Test]
        public void EveryLevelDropsScrollsAndUnknownThings()
        {
            foreach (string levelId in _definitions.Raids[RoguelikeRaidDef.DEFAULT_ID].Levels)
            {
                RoguelikeLootDef loot = _definitions.Levels[levelId].Loot;
                Assert.Greater(loot.PropertyChance, 0, levelId);
                int scrollWeight = loot.Items.Single(item => item.Id == "IdentifyScroll").Weight;
                Assert.That(loot.Items.Single(item => item.Id == "HolyWater").Weight, Is.InRange(1, scrollWeight / 4), levelId);
            }

            RoguelikeRaidState raid = RoguelikeTestLevels.CreateRaid("Nobody", new List<RoguelikeEnemyState>(), HALL);
            RoguelikeRandom random = RoguelikeRandom.FromState(3);
            RoguelikeLootFactory factory = new RoguelikeLootFactory(_definitions);
            List<RoguelikeItemState> items = Enumerable.Range(0, 1000).SelectMany(_ => factory.RollChest(raid, 0, random)).ToList();
            Assert.IsTrue(items.Exists(item => RoguelikeItemProperties.HasUnknown(item, _definitions)));
            Assert.IsTrue(items.Exists(item => RoguelikeItemProperties.IsCursed(item, _definitions)));
        }

        [Test]
        public void StartingItemsAreOrdinary()
        {
            foreach (string classId in _definitions.Classes.Keys)
                Assert.IsTrue(new RoguelikeCharacterFactory(_definitions).Create(classId, "Human").Items.TrueForAll(item => item.Properties == null), classId);
        }

        [Test]
        public void RepairTakesACursedItemOffWhenItsSlotIsLost()
        {
            RoguelikeItemState cursed = Give("StuddedArmor", false, "Curse");
            Assert.IsTrue(_equipment.TryEquip(Hero.Id, cursed.Uid));
            Hero.Equipment.Remove("Body");
            Hero.Equipment["Tail"] = cursed.Uid;
            _stateManager.TakeOffLostItems(_rules);
            Assert.IsFalse(Hero.IsEquipped(cursed.Uid));
        }

        [Test]
        public void RepairInARaidLowersHealth()
        {
            StartRaid();
            RoguelikeItemState armor = Give("StuddedArmor", false, "GreatVitality");
            Execute(RoguelikeHeroCommand.Equip, armor);
            Raid.Hero.Health = _calculator.Calculate(Hero).MaxHealth;
            Hero.Equipment.Remove("Body");
            Hero.Equipment["Tail"] = armor.Uid;
            _stateManager.TakeOffLostItems(_rules);
            Assert.IsFalse(Hero.IsEquipped(armor.Uid));
            Assert.AreEqual(_calculator.Calculate(Hero).MaxHealth, Raid.Hero.Health);
        }

        [Test]
        public void RepairKeepsACursedItemThatNeedsMoreSlots()
        {
            Hero.Equipment.Clear();
            RoguelikeItemState shield = Give(FindShield(), true);
            RoguelikeItemState cursed = Give("GreatSword", true, "Curse");
            Hero.Equipment["LeftHand"] = shield.Uid;
            Hero.Equipment["RightHand"] = cursed.Uid;
            _stateManager.TakeOffLostItems(_rules);
            Assert.AreEqual(cursed.Uid, Hero.Equipment["LeftHand"]);
            Assert.AreEqual(cursed.Uid, Hero.Equipment["RightHand"]);
            Assert.IsNotNull(Hero.FindItem(shield.Uid));
        }

        [Test]
        public void DefinitionsAreRight()
        {
            List<string> issues = new List<string>();
            RoguelikePropertiesValidation.CheckCatalog(_definitions, issues);
            Assert.IsEmpty(issues, string.Join("\n", issues));
        }

        [Test]
        public void BrokenPropertiesAreReported()
        {
            RoguelikePropertyDef property = _definitions.Properties["Might"];
            property.Name = " ";
            property.Group = null;
            property.Weight = -1;
            property.Stats.Strength = -1;
            property.ItemTypes.Add(RoguelikeItemType.Potion);
            List<string> issues = new List<string>();
            RoguelikePropertiesValidation.CheckProperty(property, _definitions, issues);
            Assert.AreEqual(5, issues.Count, string.Join("\n", issues));

            property = _definitions.Properties["Curse"];
            property.ArmorClass = 1;
            issues.Clear();
            RoguelikePropertiesValidation.CheckProperty(property, _definitions, issues);
            Assert.AreEqual(1, issues.Count, string.Join("\n", issues));
        }

        [Test]
        public void PropertyThatShowsItselfAndLostScrollAreReported()
        {
            List<string> issues = new List<string>();
            _definitions.Properties["Might"].CooldownCut = 1;
            foreach (RoguelikeLevelDef level in _definitions.Levels.Values)
                level.Loot.Items.RemoveAll(item => item.Id == "IdentifyScroll" || item.Id == "HolyWater");

            RoguelikePropertiesValidation.CheckCatalog(_definitions, issues);
            Assert.AreEqual(3, issues.Count, string.Join("\n", issues));
        }

        [Test]
        public void BrokenSetsAreReported()
        {
            RoguelikeRulesDef rules = _definitions.Rules;
            rules.CurseRemovalPrice = -1;
            rules.MinLearnChance = 101;
            rules.PropertySets[0].Weight = -1;
            rules.PropertySets[1].Kinds.Clear();
            List<string> issues = new List<string>();
            RoguelikePropertiesValidation.CheckRules(_definitions, issues);
            Assert.AreEqual(4, issues.Count, string.Join("\n", issues));

            rules.PropertySets.Clear();
            issues.Clear();
            RoguelikePropertiesValidation.CheckRules(_definitions, issues);
            Assert.IsTrue(issues.Exists(issue => issue.Contains("PropertySets is empty")));
        }

        private string FindShield()
        {
            return _definitions.Items.Values
                .Where(item => item.Type == RoguelikeItemType.Shield && item.IsFor("Warrior", "Human"))
                .OrderBy(item => item.Id, System.StringComparer.Ordinal)
                .First().Id;
        }

        private RoguelikeItemState Give(string itemId, bool isKnown, params string[] propertyIds)
        {
            RoguelikeItemState item = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId };
            if (propertyIds.Length > 0)
                item.Properties = propertyIds.Select(id => new RoguelikePropertyState { Id = id, IsKnown = isKnown }).ToList();

            Hero.Items.Add(item);
            return item;
        }

        private void StartRaid()
        {
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(Hero.Id, new List<RoguelikeEnemyState>(), HALL)));
        }

        private RoguelikeTurn Execute(RoguelikeHeroCommand command, RoguelikeItemState item = null)
        {
            Assert.IsTrue(_logic.TryExecute(new RoguelikeHeroAction(command, itemUid: item?.Uid), out RoguelikeTurn turn));
            Assert.AreNotEqual(RoguelikeHeroMoveKind.Blocked, turn.Move.Kind);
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
            _stash = new RoguelikeStashLogic(_definitions, new RoguelikeBackpackLogic(_definitions, _calculator));
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
        }
    }
}
