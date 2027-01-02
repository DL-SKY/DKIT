using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Things on the floor, chests, potions, experience and perks.
    /// </summary>
    public sealed class RoguelikeLootTests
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

        private RoguelikeRaidState Raid => _stateManager.State.Raid;
        private RoguelikeCharacterState Hero => _stateManager.State.Characters[0];

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _saves = new RoguelikeMemorySaveManager();
            LoadGame();
        }

        // The hero stands at (1, 2) and looks to the east.
        [Test]
        public void StepOntoAThingTakesItAndItIsSaved()
        {
            Start("Warrior");
            PutOnFloor(2, 2, "HealingPotion", 2);
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.StepForward);

            Assert.AreEqual("HealingPotion", turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.ItemTaken).ItemId);
            LoadGame();
            Assert.IsEmpty(Raid.FloorItems);
            Assert.AreEqual(2, Find("HealingPotion").Count);
        }

        [Test]
        public void FullBackpackLeavesTheThingInTheCell()
        {
            Start("Warrior");
            FillBackpack();
            PutOnFloor(2, 2, "Bow");
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.StepForward);

            Assert.IsTrue(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.ItemLeft));
            Assert.AreEqual(1, Raid.FloorItems.Count);
            // Standing on it is not a new attempt to talk about it.
            Assert.IsEmpty(Execute(RoguelikeHeroCommand.Wait).Events);
        }

        [Test]
        public void StacksAreFilledAndTheRestStays()
        {
            Start("Warrior");
            Hero.Items.Add(Create("HealingPotion", 4));
            FillBackpack();
            PutOnFloor(2, 2, "HealingPotion", 3);
            Execute(RoguelikeHeroCommand.StepForward);

            Assert.AreEqual(5, Find("HealingPotion").Count);
            Assert.AreEqual(2, Raid.FloorItems[0].Item.Count);
        }

        [Test]
        public void GoldNeedsNoPlace()
        {
            Start("Warrior");
            FillBackpack();
            PutOnFloor(2, 2, "Gold", 12);
            Execute(RoguelikeHeroCommand.StepForward);

            Assert.AreEqual(12, Raid.Gold);
            Assert.IsEmpty(Raid.FloorItems);
        }

        [Test]
        public void ThrownThingsGoToTheNearestCellsAndNotUnderTheFeet()
        {
            Start("Warrior");
            Raid.Hero.Cell = new RoguelikeCellState { X = 4, Y = 2 };
            for (int i = 0; i < 5; i++)
            {
                RoguelikeItemState bow = Create("Bow");
                Hero.Items.Add(bow);
                Assert.IsTrue(_logic.TryThrow(bow.Uid));
            }

            List<int> distances = Raid.FloorItems
                .Select(item => Mathf.Abs(item.Cell.X - 4) + Mathf.Abs(item.Cell.Y - 2))
                .ToList();
            CollectionAssert.AreEqual(new[] { 1, 1, 1, 1, 2 }, distances);
            Assert.AreEqual(5, Raid.FloorItems.Select(item => item.Cell.ToVector()).Distinct().Count());
            Assert.AreEqual(0, Raid.TurnCount);
        }

        [TestCase(RoguelikeDirection.North, 4, 1, 5, 2, 4, 3, 3, 2)]
        [TestCase(RoguelikeDirection.East, 5, 2, 4, 3, 3, 2, 4, 1)]
        [TestCase(RoguelikeDirection.South, 4, 3, 3, 2, 4, 1, 5, 2)]
        [TestCase(RoguelikeDirection.West, 3, 2, 4, 1, 5, 2, 4, 3)]
        public void ThrownThingsStartInFrontAndGoClockwise(
            RoguelikeDirection facing, int x0, int y0, int x1, int y1, int x2, int y2, int x3, int y3)
        {
            Start("Warrior");
            Raid.Hero.Cell = new RoguelikeCellState { X = 4, Y = 2 };
            Raid.Hero.Facing = facing;
            Vector2Int[] expected =
            {
                new Vector2Int(x0, y0),
                new Vector2Int(x1, y1),
                new Vector2Int(x2, y2),
                new Vector2Int(x3, y3),
            };

            for (int i = 0; i < expected.Length; i++)
            {
                RoguelikeItemState bow = Create("Bow");
                Hero.Items.Add(bow);
                Assert.IsTrue(_logic.TryThrow(bow.Uid));
                Assert.AreEqual(expected[i], Raid.FloorItems[i].Cell.ToVector());
            }
        }

        [Test]
        public void ThrownThingDoesNotCloseWaysAndChests()
        {
            Start("Warrior", new[] { "#####", "#<c>#", "##.##", "#####" });
            Raid.Chests.Add(new RoguelikeChestState { Cell = new RoguelikeCellState { X = 2, Y = 1 } });
            RoguelikeItemState first = Create("Bow");
            RoguelikeItemState second = Create("Bow");
            Hero.Items.Add(first);
            Hero.Items.Add(second);

            Assert.IsTrue(_logic.TryThrow(first.Uid));
            Assert.AreEqual(new Vector2Int(2, 2), Raid.FloorItems[0].Cell.ToVector());
            // There is no more place: nothing is lost.
            Assert.IsFalse(_logic.TryThrow(second.Uid));
            Assert.IsNotNull(Hero.FindItem(second.Uid));
        }

        [Test]
        public void WornThingIsNotThrown()
        {
            Start("Warrior");
            LogAssert.ignoreFailingMessages = true;
            Assert.IsFalse(_logic.TryThrow(Find("Sword").Uid));
            LogAssert.ignoreFailingMessages = false;
            Assert.IsNotNull(Find("Sword"));
        }

        [Test]
        public void AfterAThrowTheThingUnderTheFeetIsTaken()
        {
            Start("Warrior");
            FillBackpack();
            PutOnFloor(2, 2, "LongBow");
            Execute(RoguelikeHeroCommand.StepForward);
            Assert.IsNull(Find("LongBow"));

            Assert.IsTrue(_logic.TryThrow(Hero.Items.Last().Uid));
            Assert.IsNotNull(Find("LongBow"));
            Assert.AreEqual(1, Raid.FloorItems.Count);
        }

        [Test]
        public void ChestOpensOnceAndWhatDoesNotFitFalls()
        {
            Start("Warrior");
            FillBackpack();
            Raid.Chests.Add(new RoguelikeChestState { Cell = new RoguelikeCellState { X = 2, Y = 2 } });
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.StepForward);

            Assert.IsNotNull(turn.ChestItems);
            Assert.Greater(Raid.Gold, 0);
            List<RoguelikeChestItem> things = turn.ChestItems.Where(item => item.ItemId != "Gold").ToList();
            Assert.AreEqual(2, things.Count);
            Assert.IsTrue(things.TrueForAll(item => item.TakenCount == 0 && !item.IsLeftInChest));
            Assert.IsNotEmpty(Raid.FloorItems);

            Execute(RoguelikeHeroCommand.StepForward);
            Assert.IsNull(Execute(RoguelikeHeroCommand.StepBack).ChestItems);
        }

        [Test]
        public void HealingPotionHealsAndIsNotWasted()
        {
            Start("Warrior");
            Hero.Items.Add(Create("HealingPotion", 2));
            Assert.IsFalse(_logic.CanDrink(Find("HealingPotion").Uid));

            Raid.Hero.Health = 5;
            Execute(Use("HealingPotion"));
            Assert.That(Raid.Hero.Health, Is.InRange(11, 17));
            Assert.AreEqual(1, Find("HealingPotion").Count);
            Assert.AreEqual(1, Raid.TurnCount);

            Raid.Hero.Health = 31;
            Execute(Use("HealingPotion"));
            Assert.AreEqual(32, Raid.Hero.Health);
            Assert.IsNull(Find("HealingPotion"));
        }

        [TestCase("CooldownPotion", 4)]
        [TestCase("RareCooldownPotion", 0)]
        public void CooldownPotionsMakeSkillsReadySooner(string itemId, int left)
        {
            Start("Warrior");
            Hero.Items.Add(Create(itemId));
            Raid.Cooldowns["StunningBlow"] = 10;
            Execute(Use(itemId));
            // The half and the turn of the drink itself.
            Assert.AreEqual(left, Raid.GetCooldown("StunningBlow"));
        }

        [Test]
        public void ChangeOfArmorTakesATurnAndWorksInIt()
        {
            Start("Warrior");
            RoguelikeItemState plate = Create("PlateArmor");
            Hero.Items.Add(plate);
            RoguelikeTurn turn = Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Equip, itemUid: plate.Uid));

            Assert.AreEqual(RoguelikeHeroMoveKind.Equip, turn.Move.Kind);
            Assert.AreEqual(plate.Uid, Hero.Equipment["Body"]);
            Assert.AreEqual(1, Raid.TurnCount);
            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.TakeOff, itemUid: plate.Uid));
            Assert.IsFalse(Hero.IsEquipped(plate.Uid));
        }

        [Test]
        public void TwoHandedSwordNeedsAPlaceForTheShield()
        {
            Start("Warrior");
            RoguelikeItemState great = Create("GreatSword");
            Hero.Items.Add(great);
            FillBackpack();
            Assert.IsFalse(_logic.CanEquip(great.Uid));
            Assert.AreEqual(
                RoguelikeHeroMoveKind.Blocked,
                Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Equip, itemUid: great.Uid)).Move.Kind);

            Hero.Items.Remove(Hero.Items.Last());
            Assert.IsTrue(_logic.CanEquip(great.Uid));
        }

        [TestCase("Warrior", true, false)]
        [TestCase("Cleric", true, true)]
        [TestCase("Runeblade", true, true)]
        [TestCase("Pyromancer", false, true)]
        [TestCase("Ranger", false, false)]
        public void ShieldsAndStaffsAreOnlyForTheirClasses(string classId, bool wearsShields, bool wearsStaffs)
        {
            Start(classId);
            foreach (string itemId in new[] { "WoodenShield", "IronShield" })
                Assert.AreEqual(wearsShields, CanEquipNew(itemId), itemId);

            Assert.AreEqual(classId == "Warrior", CanEquipNew("GreatSword"));

            foreach (string itemId in new[] { "Staff", "BattleStaff" })
                Assert.AreEqual(wearsStaffs, CanEquipNew(itemId), itemId);

            Assert.IsTrue(CanEquipNew("Dagger"));
        }

        [Test]
        public void PotionForOthersIsNotDrunk()
        {
            Start("Warrior");
            RoguelikeItemState potion = Create("HealingPotion");
            Hero.Items.Add(potion);
            Raid.Hero.Health = 1;
            Assert.IsTrue(_logic.CanDrink(potion.Uid));

            _definitions.Items["HealingPotion"].Classes = new List<string> { "Pyromancer" };
            Assert.IsFalse(_logic.CanDrink(potion.Uid));
            Assert.AreEqual(
                RoguelikeHeroMoveKind.Blocked,
                Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseItem, itemUid: potion.Uid)).Move.Kind);
        }

        private bool CanEquipNew(string itemId)
        {
            RoguelikeItemState item = Create(itemId);
            Hero.Items.Add(item);
            bool canEquip = _logic.CanEquip(item.Uid);
            Hero.Items.Remove(item);
            return canEquip;
        }

        [Test]
        public void DeadEnemyGivesExperienceAndLoot()
        {
            Start("Warrior", HALL, RoguelikeTestLevels.CreateEnemy(1, 2, 2));
            _definitions.Enemies["Slime"].DropChance = 100;
            _definitions.Enemies["Slime"].Gold = "3";
            Raid.Enemies[0].Health = 1;
            Raid.MissCount = 2;
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.Attack);

            Assert.AreEqual(5, turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDied).Damage);
            Assert.AreEqual(5, Hero.Experience);
            Assert.AreEqual(2, Raid.FloorItems.Count);
        }

        [Test]
        public void NewLevelGivesHealthAndAChoiceThatSurvivesARestart()
        {
            Start("Warrior");
            Hero.Experience = 15;
            Raid.Hero.Health = 10;
            Assert.IsTrue(Execute(RoguelikeHeroCommand.Wait).Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.LevelUp));
            Assert.AreEqual(2, Hero.Level);
            Assert.AreEqual(15, Raid.Hero.Health);

            List<string> options = _logic.FindReward().Options;
            Assert.AreEqual(3, options.Distinct().Count());
            LoadGame();
            CollectionAssert.AreEqual(options, _logic.FindReward().Options);
            Assert.IsTrue(_logic.TryChooseReward(options[1]));
            CollectionAssert.AreEqual(new[] { options[1] }, Hero.Perks);
            Assert.IsNull(_logic.FindReward());
        }

        [Test]
        public void LastLevelGivesTheSkillAndOldChoicesComeOneByOne()
        {
            Start("Warrior");
            Hero.Experience = 500;
            Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual(5, Hero.Level);
            CollectionAssert.AreEqual(new[] { "Whirlwind" }, Hero.Skills);
            Assert.AreEqual(2, _logic.GetSkills().Count);
            Assert.IsNull(_logic.GetNextExperience());

            string perk = _logic.FindReward().Options[0];
            _logic.TryChooseReward(perk);
            Assert.AreEqual(RoguelikeRewardKind.StatChoice, _logic.FindReward().Kind);
            _logic.TryChooseReward("Strength");
            Assert.AreEqual(1, Hero.StatBonuses[RoguelikeStat.Strength]);
            CollectionAssert.DoesNotContain(_logic.FindReward().Options, perk);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CertainPerkIsNotGivenTwice(bool hasPerk)
        {
            Start("Warrior");
            RoguelikeClassLevelDef level = _definitions.Classes["Warrior"].Levels[0];
            level.Reward = RoguelikeRewardKind.Perk;
            level.RewardId = "Toughness";
            if (hasPerk)
                Hero.Perks.Add("Toughness");

            Hero.Experience = level.Experience;
            Execute(RoguelikeHeroCommand.Wait);
            CollectionAssert.AreEqual(new[] { "Toughness" }, Hero.Perks);
            Assert.AreEqual(hasPerk, _logic.FindReward() != null);
            if (hasPerk)
                CollectionAssert.DoesNotContain(_logic.FindReward().Options, "Toughness");
        }

        [Test]
        public void CertainPerkLeavesTheChoiceThatIsWaiting()
        {
            Start("Warrior");
            RoguelikeClassLevelDef level = _definitions.Classes["Warrior"].Levels[0];
            level.Reward = RoguelikeRewardKind.Perk;
            level.RewardId = "Toughness";
            Hero.Rewards.Add(new RoguelikeRewardState { Level = 1, Kind = RoguelikeRewardKind.PerkChoice, Options = new List<string> { "Toughness" } });
            Hero.Experience = level.Experience;
            Execute(RoguelikeHeroCommand.Wait);

            CollectionAssert.AreEqual(new[] { "Toughness" }, Hero.Perks);
            CollectionAssert.IsNotEmpty(_logic.FindReward().Options);
            CollectionAssert.DoesNotContain(_logic.FindReward().Options, "Toughness");
        }

        [Test]
        public void ChoiceWaitsForTheEndOfAChase()
        {
            Start("Warrior", HALL, RoguelikeTestLevels.CreateEnemy(1, 6, 2, RoguelikeEnemyMood.Chasing));
            Hero.Rewards.Add(new RoguelikeRewardState { Level = 2, Kind = RoguelikeRewardKind.StatChoice, Options = new List<string> { "Luck" } });
            Assert.IsFalse(_logic.CanChooseReward());
            Raid.Enemies.Clear();
            Assert.IsTrue(_logic.CanChooseReward());
        }

        [Test]
        public void PerksChangeTheNumbers()
        {
            Start("Warrior");
            RoguelikeCharacterStats before = Calculate();
            Hero.Perks.AddRange(new[] { "Toughness", "ThickSkin", "Fortune", "BigBackpack", "Mastery" });
            RoguelikeCharacterStats after = Calculate();

            Assert.AreEqual(before.MaxHealth + 5, after.MaxHealth);
            Assert.AreEqual(before.ArmorClass + 1, after.ArmorClass);
            Assert.AreEqual(before.Stats.Luck + 1, after.Stats.Luck);
            Assert.AreEqual(before.BackpackSize + 3, after.BackpackSize);
            Assert.AreEqual(before.Skills[0].Cooldown - 1, after.Skills[0].Cooldown);
        }

        [Test]
        public void RegenerationWorksOnlyToAHalf()
        {
            Start("Warrior");
            Hero.Perks.Add("Regeneration");
            Raid.Hero.Health = 15;
            for (int i = 0; i < 30; i++)
                Execute(RoguelikeHeroCommand.Wait);

            Assert.AreEqual(16, Raid.Hero.Health);
        }

        [TestCase(12, 1, 11)]
        [TestCase(12, 9, 6)]
        [TestCase(4, 1, 3)]
        [TestCase(3, 5, 2)]
        [TestCase(1, 1, 1)]
        public void CooldownHasALimit(int cooldown, int cut, int expected)
        {
            Assert.AreEqual(expected, _definitions.Rules.GetCooldown(cooldown, cut));
        }

        [Test]
        public void VolleyShootsThreeArrowsAndGoesToTheNextEnemy()
        {
            Start("Ranger", HALL, RoguelikeTestLevels.CreateEnemy(1, 3, 2), RoguelikeTestLevels.CreateEnemy(2, 5, 2));
            Hero.Skills.Add("Volley");
            Raid.Enemies[0].Health = 1;
            _definitions.Enemies["Slime"].ArmorClass = -100;
            int arrowCount = Hero.CountItems("Arrow");
            RoguelikeTurn turn = Skill("Volley");

            Assert.AreEqual(3, turn.Events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroShot));
            Assert.AreEqual(arrowCount - 3, Hero.CountItems("Arrow"));
            Assert.IsTrue(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged && turnEvent.EnemyId == 2));
        }

        [Test]
        public void WhirlwindHitsEveryEnemyAround()
        {
            string[] room = { "#####", "#...#", "#.<.#", "#...#", "#...#", "#####" };
            RoguelikeEnemyState[] enemies =
            {
                RoguelikeTestLevels.CreateEnemy(1, 1, 1),
                RoguelikeTestLevels.CreateEnemy(2, 2, 1),
                RoguelikeTestLevels.CreateEnemy(3, 3, 1),
                RoguelikeTestLevels.CreateEnemy(4, 1, 2),
                RoguelikeTestLevels.CreateEnemy(5, 3, 2),
                RoguelikeTestLevels.CreateEnemy(6, 1, 3),
                RoguelikeTestLevels.CreateEnemy(7, 2, 3),
                RoguelikeTestLevels.CreateEnemy(8, 3, 3),
                RoguelikeTestLevels.CreateEnemy(9, 2, 4),
            };
            Start("Warrior", room, enemies);
            Hero.Skills.Add("Whirlwind");
            // A roll of 1 misses any armor, so the hit is made sure.
            Raid.MissCount = _definitions.Rules.MissesBeforeSureHit;
            CollectionAssert.AreEquivalent(
                new[] { 1, 2, 3, 4, 5, 6, 7, 8 },
                Skill("Whirlwind").Events.Where(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged).Select(turnEvent => turnEvent.EnemyId));
        }

        [Test]
        public void WhirlwindDoesNotGoThroughACorner()
        {
            // Two walls close the upper diagonal, one wall leaves the lower one open.
            string[] room = { "#####", "##..#", "#<#.#", "#...#", "#####" };
            Start("Warrior", room, RoguelikeTestLevels.CreateEnemy(1, 2, 1), RoguelikeTestLevels.CreateEnemy(2, 2, 3));
            Hero.Skills.Add("Whirlwind");
            // A roll of 1 misses any armor, so the hit is made sure.
            Raid.MissCount = _definitions.Rules.MissesBeforeSureHit;
            CollectionAssert.AreEqual(
                new[] { 2 },
                Skill("Whirlwind").Events.Where(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged).Select(turnEvent => turnEvent.EnemyId));
        }

        [Test]
        public void LeapGoesThroughEnemiesAndTakesWhatLiesThere()
        {
            Start("Pyromancer", HALL, RoguelikeTestLevels.CreateEnemy(1, 2, 2));
            Hero.Skills.Add("Leap");
            PutOnFloor(4, 2, "HealingPotion");
            RoguelikeTurn turn = Skill("Leap");

            Assert.AreEqual(new Vector2Int(4, 2), Raid.Hero.Cell.ToVector());
            Assert.IsNotNull(Find("HealingPotion"));
            Assert.IsFalse(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroShot));
            Assert.AreEqual(15, Raid.GetCooldown("Leap"));
        }

        [Test]
        public void SomeArrowsStayOnTheFloor()
        {
            Start("Ranger", HALL, RoguelikeTestLevels.CreateEnemy(1, 4, 2));
            _definitions.Items["Arrow"].AmmoLeftChance = 100;
            Raid.Enemies[0].Health = 1000;
            Execute(RoguelikeHeroCommand.Attack);
            Assert.AreEqual("Arrow", Raid.FloorItems.Single().Item.ItemId);
            Assert.AreEqual(new Vector2Int(4, 2), Raid.FloorItems.Single().Cell.ToVector());
        }

        [Test]
        public void ThriftAddsToTheChanceOfAnArrowToStay()
        {
            Start("Ranger", HALL, RoguelikeTestLevels.CreateEnemy(1, 4, 2));
            int bonus = _definitions.Perks["Thrift"].AmmoLeftChance;
            Assert.AreEqual(0, Calculate().AmmoLeftBonus);
            Hero.Perks.Add("Thrift");
            Assert.AreEqual(bonus, Calculate().AmmoLeftBonus);

            // The shot takes the chance with the perk: with the rules alone some arrows would be lost.
            _definitions.Items["Arrow"].AmmoLeftChance = 100 - bonus;
            Raid.Enemies[0].Health = 1000;
            Raid.Hero.Health = 1000;
            for (int i = 0; i < 20; i++)
                Execute(RoguelikeHeroCommand.Attack);

            Assert.AreEqual(20, Raid.FloorItems.Sum(floorItem => floorItem.Item.Count));
        }

        [Test]
        public void ThriftIsOnlyForARanger()
        {
            CollectionAssert.AreEqual(new[] { "Ranger" }, _definitions.Perks["Thrift"].Classes);
        }

        [Test]
        public void LuckMakesRareThingsMoreFrequent()
        {
            Assert.Greater(CountRare(10), CountRare(0) * 3 / 2);
        }

        [Test]
        public void EveryLevelHasAPotionInTheOpenAndNoMoreThingsThanAllowed()
        {
            RoguelikeRaidLevelFactory factory = RoguelikeTestLevels.CreateLevelFactory(_definitions);
            for (int depth = 1; depth <= 5; depth++)
            {
                for (int seed = 1; seed <= 20; seed++)
                {
                    RoguelikeRaidState raid = factory.Create(RoguelikeRaidDef.DEFAULT_ID, depth, seed, RoguelikeRandom.FromState((uint)seed));
                    if (raid == null)
                        continue;

                    string name = $"depth {depth}, seed {seed}";
                    RoguelikeLootDef loot = _definitions.Levels[raid.Level.LevelId].Loot;
                    List<RoguelikeFloorItemState> things = raid.FloorItems.Where(item => item.Item.ItemId != "Gold").ToList();
                    Assert.IsTrue(things.Exists(item => item.Item.ItemId == "HealingPotion"), name);
                    RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(raid.Level);
                    int openChests = raid.Chests.Count(chest => !level.IsSecretRoomCell(chest.Cell.ToVector()));
                    Assert.LessOrEqual(things.Count + openChests * loot.ChestItemCount, loot.MaxItems, name);
                    IEnumerable<RoguelikeCellState> cells = raid.FloorItems.Select(item => item.Cell).Concat(raid.Chests.Select(chest => chest.Cell));
                    Assert.AreEqual(raid.FloorItems.Count + raid.Chests.Count, cells.Select(cell => cell.ToVector()).Distinct().Count(), name);
                }
            }
        }

        [Test]
        public void BrokenLootPerksAndLevelsAreReported()
        {
            Assert.IsEmpty(RoguelikeDefinitionsValidation.Test());
            _definitions.Levels["Level_01"].Loot.SureItems.Add("Nothing");
            _definitions.Levels["Level_01"].Loot.Gold = "abc";
            _definitions.Perks["Toughness"].MaxHealth = 0;
            _definitions.Perks["Fortune"].Sprite = "Nope";
            _definitions.Classes["Warrior"].Levels[1].Experience = 1;
            _definitions.Classes["Pyromancer"].Levels[3].RewardId = "Nothing";
            _definitions.Classes["Cleric"].Levels[3].ExtraSkills[0] = "Lost";
            _definitions.Classes["Runeblade"].Levels[3].ExtraSkills[0] = "FrostWave";
            _definitions.Skills["Teleport"].Retreat = 1;
            _definitions.Items["HealingPotion"].Potion = null;

            List<string> issues = new List<string>();
            RoguelikeLootValidation.CheckCatalog(_definitions, issues);
            RoguelikeProgressValidation.CheckCatalog(_definitions, issues);
            RoguelikeCharactersValidation.CheckCatalog(_definitions, issues);
            RoguelikeSkillsValidation.CheckCatalog(_definitions, issues);
            foreach (string part in new[] { "extra skill 'Lost' does not exist", "extra skill 'FrostWave' is given twice", "Retreat must not be", "sure item 'Nothing'", "Gold 'abc'", "the perk does nothing", "Sprite 'Nope'", "level 3: Experience", "Skill 'Nothing'", "Potion block" })
                Assert.IsTrue(issues.Exists(issue => issue.Contains(part)), part);
        }

        [TestCase(RoguelikeStat.Strength)]
        [TestCase(RoguelikeStat.Dexterity)]
        [TestCase(RoguelikeStat.Magic)]
        [TestCase(RoguelikeStat.Luck)]
        public void StatHasPicture(RoguelikeStat stat)
        {
            Assert.IsNotNull(Resources.Load<Sprite>(new RoguelikeItemDescriber(_definitions, null).GetStatSprite(stat)));
        }

        private int CountRare(int luck)
        {
            RoguelikeLootFactory factory = new RoguelikeLootFactory(_definitions);
            Dictionary<string, bool> isRare = _definitions.Levels["Level_01"].Loot.Items.ToDictionary(item => item.Id, item => item.IsRare);
            RoguelikeRaidState raid = RoguelikeTestLevels.CreateRaid("Nobody", new List<RoguelikeEnemyState>(), HALL);
            RoguelikeRandom random = RoguelikeRandom.FromState(1);
            int count = 0;
            for (int i = 0; i < 3000; i++)
                count += factory.RollChest(raid, luck, random).Count(item => isRare.TryGetValue(item.ItemId, out bool isRareItem) && isRareItem);

            return count;
        }

        private void Start(string classId, string[] rows = null, params RoguelikeEnemyState[] enemies)
        {
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create(classId, "Human"));
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(Hero.Id, enemies.ToList(), rows ?? HALL)));
        }

        private RoguelikeCharacterStats Calculate()
        {
            return new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
        }

        private void FillBackpack()
        {
            while (Calculate().BackpackUsed < Calculate().BackpackSize)
                Hero.Items.Add(Create("Dagger"));
        }

        private void PutOnFloor(int x, int y, string itemId, int count = 1)
        {
            Raid.FloorItems.Add(new RoguelikeFloorItemState { Cell = new RoguelikeCellState { X = x, Y = y }, Item = Create(itemId, count) });
        }

        private static RoguelikeItemState Create(string itemId, int count = 1)
        {
            return new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = count };
        }

        private RoguelikeItemState Find(string itemId)
        {
            return Hero.Items.Find(item => item.ItemId == itemId);
        }

        private RoguelikeHeroAction Use(string itemId)
        {
            return new RoguelikeHeroAction(RoguelikeHeroCommand.UseItem, itemUid: Find(itemId).Uid);
        }

        private RoguelikeTurn Skill(string skillId)
        {
            return Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 0, skillId));
        }

        private RoguelikeTurn Execute(RoguelikeHeroAction action)
        {
            Assert.IsTrue(_logic.TryExecute(action, out RoguelikeTurn turn));
            return turn;
        }

        private void LoadGame()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(_saves);
            _stateManager.Load();
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
        }
    }
}
