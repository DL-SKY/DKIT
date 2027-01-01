using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Implementation.Roguelike;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Experience from potions in a raid and at home. The experience for enemies is in <see cref="RoguelikeLootTests"/>.
    /// </summary>
    public sealed class RoguelikeExperienceTests
    {
        private const string SMALL = "SmallExperiencePotion";
        private const string MEDIUM = "MediumExperiencePotion";
        private const string LARGE = "LargeExperiencePotion";

        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeHeroLogic _logic;
        private RoguelikeHomeProgress _home;

        private RoguelikeProfile Profile => _stateManager.State;
        private RoguelikeCharacterState Hero => Profile.Characters[0];

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _saves = new RoguelikeMemorySaveManager();
            LoadGame();
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human"));
        }

        [TestCase(SMALL, 10)]
        [TestCase(MEDIUM, 25)]
        [TestCase(LARGE, 60)]
        public void PotionGivesItsExperienceForATurnInARaid(string itemId, int amount)
        {
            StartRaid();
            string uid = Give(itemId, 2);
            RoguelikeTurn turn = Drink(uid);

            Assert.AreEqual(amount, turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.ExperienceGained).Damage);
            Assert.AreEqual(amount, Hero.Experience);
            Assert.AreEqual(1, Hero.FindItem(uid).Count);
            Assert.AreEqual(1, Profile.Raid.TurnCount);
            LoadGame();
            Assert.AreEqual(amount, Hero.Experience);
        }

        [Test]
        public void EnemyGivesTheSameExperienceWithoutTheEventOfAPotion()
        {
            StartRaid(RoguelikeTestLevels.CreateEnemy(1, 2, 2));
            Hero.Experience = 12;
            Profile.Raid.Enemies[0].Health = 1;
            Profile.Raid.MissCount = 2;
            _logic.TryExecute(RoguelikeHeroCommand.Attack, out RoguelikeTurn turn);

            Assert.AreEqual(12 + _definitions.Enemies["Slime"].Experience, Hero.Experience);
            Assert.IsFalse(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.ExperienceGained));
            Assert.AreEqual(2, turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.LevelUp).Damage);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SeveralLevelsAtOnceWaitForTheirChoicesAfterARestart(bool isHome)
        {
            if (!isHome)
                StartRaid();

            string uid = Give(LARGE);
            if (isHome)
                Assert.IsTrue(_home.TryDrink(Hero.Id, uid));
            else
                Assert.AreEqual(3, Drink(uid).Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.LevelUp).Damage);

            Assert.AreEqual(3, Hero.Level);
            Assert.IsNull(Hero.FindItem(uid));
            CollectionAssert.AreEqual(new[] { 2, 3 }, Hero.Rewards.Select(reward => reward.Level));
            List<string> options = Hero.Rewards[0].Options.ToList();
            Assert.AreEqual(3, options.Distinct().Count());

            LoadGame();
            CollectionAssert.AreEqual(options, Hero.Rewards[0].Options);
            Assert.IsTrue(Choose(isHome, options[0]));
            LoadGame();
            CollectionAssert.AreEqual(new[] { options[0] }, Hero.Perks);
            Assert.AreEqual(RoguelikeRewardKind.StatChoice, Hero.Rewards.Single().Kind);
            Assert.IsTrue(Choose(isHome, "Luck"));
            Assert.AreEqual(1, Hero.StatBonuses[RoguelikeStat.Luck]);
            Assert.IsEmpty(Hero.Rewards);
        }

        [Test]
        public void LevelFromAPotionAddsHealthInARaid()
        {
            StartRaid();
            Hero.Experience = 14;
            Profile.Raid.Hero.Health = 10;
            Drink(Give(SMALL));
            Assert.AreEqual(2, Hero.Level);
            Assert.AreEqual(15, Profile.Raid.Hero.Health);
        }

        [Test]
        public void ExtraExperienceIsKeptAndThePotionIsNotWastedAtTheLastLevel()
        {
            Hero.Level = 4;
            Hero.Experience = 110;
            string uid = Give(LARGE, 2);
            Assert.IsTrue(_home.TryDrink(Hero.Id, uid));
            Assert.AreEqual(5, Hero.Level);
            Assert.AreEqual(170, Hero.Experience);

            Assert.IsFalse(_home.CanDrink(Hero.Id, uid));
            LogAssert.Expect(LogType.Warning, new Regex("gives no experience"));
            Assert.IsFalse(_home.TryDrink(Hero.Id, uid));
            StartRaid();
            Assert.IsFalse(_logic.CanDrink(uid));
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Drink(uid).Move.Kind);
            Assert.AreEqual(1, Hero.FindItem(uid).Count);
            Assert.AreEqual(170, Hero.Experience);
        }

        [Test]
        public void HomePotionIsOnlyForExperienceAndNotForTheHeroOfTheRaid()
        {
            Assert.IsFalse(_home.CanDrink(Hero.Id, Give("HealingPotion")));
            Assert.IsFalse(_home.CanDrink(Hero.Id, "Nothing"));
            string uid = Give(SMALL);
            StartRaid();
            LogAssert.Expect(LogType.Warning, new Regex("is not at home"));
            Assert.IsFalse(_home.TryDrink(Hero.Id, uid));
            Assert.AreEqual(0, Hero.Experience);
        }

        [Test]
        public void ChoiceAtHomeDoesNotTouchTheRaidOfAnotherCharacter()
        {
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human"));
            StartRaid();
            RoguelikeCharacterState other = Profile.Characters[1];
            other.Experience = 14;
            RoguelikeItemState potion = Create(SMALL, 1);
            other.Items.Add(potion);
            int health = Profile.Raid.Hero.Health;
            long random = Profile.Raid.RandomState;

            Assert.IsTrue(_home.TryDrink(other.Id, potion.Uid));
            Assert.IsTrue(_home.TryChooseReward(other.Id, other.Rewards[0].Options[0]));
            Assert.AreEqual(2, other.Level);
            Assert.AreEqual(health, Profile.Raid.Hero.Health);
            Assert.AreEqual(random, Profile.Raid.RandomState);
        }

        [Test]
        public void OutfitDrinksOnePotionAndShowsTheResult()
        {
            string uid = Give(SMALL, 2);
            string healing = Give("HealingPotion");
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeEquipmentRules rules = new RoguelikeEquipmentRules(_definitions, calculator);
            RoguelikeItemDescriber describer = new RoguelikeItemDescriber(_definitions, RoguelikeTestLevels.CreateLocalization(_definitions));
            RoguelikeOutfitViewModel outfit = new RoguelikeOutfitViewModel(
                null, null, _stateManager, new RoguelikeEquipmentLogic(rules, _stateManager), rules,
                new RoguelikeStashLogic(_definitions, new RoguelikeBackpackLogic(_definitions, calculator)),
                _home, new RoguelikeHomeItems(_stateManager, _definitions), calculator, _definitions, describer, RoguelikeTestLevels.CreateLocalization(_definitions));
            outfit.Init(Hero.Id);
            outfit.Select(healing);
            Assert.IsNull(outfit.ActionTitle);

            outfit.Select(uid);
            Assert.IsTrue(outfit.CanAct);
            StringAssert.Contains("10", outfit.SelectedText);
            outfit.Act();
            outfit.Act();
            Assert.AreEqual(10, Hero.Experience);
            Assert.AreEqual(1, Hero.FindItem(uid).Count);
            StringAssert.Contains("+10", outfit.SelectedText);
            StringAssert.Contains("10/15", outfit.SelectedText);

            Hero.Level = 5;
            outfit.Select(uid);
            Assert.IsFalse(outfit.CanAct);
            StringAssert.Contains("последний уровень", outfit.SelectedText);
        }

        [Test]
        public void OnlyTheSmallPotionIsInTheLootAndItIsRare()
        {
            foreach (RoguelikeLevelDef level in _definitions.Levels.Values)
            {
                RoguelikeLootItemDef small = level.Loot.Items.Single(item => item.Id == SMALL);
                Assert.IsTrue(small.IsRare, level.Id);
                Assert.Less(small.Weight * 50, level.Loot.Items.Sum(item => item.Weight), level.Id);
                Assert.IsFalse(level.Loot.Items.Exists(item => item.Id == MEDIUM || item.Id == LARGE), level.Id);
            }
        }

        [Test]
        public void WrongExperienceOfAPotionIsReported()
        {
            _definitions.Items[SMALL].Potion.Experience = 0;
            _definitions.Items[LARGE].Potion.Experience = -1;
            List<string> issues = new List<string>();
            RoguelikeCharactersValidation.CheckCatalog(_definitions, issues);
            Assert.IsTrue(issues.Exists(issue => issue.Contains(SMALL) && issue.Contains("the potion does nothing")));
            Assert.IsTrue(issues.Exists(issue => issue.Contains(LARGE) && issue.Contains("Experience must not be negative")));
        }

        private bool Choose(bool isHome, string option)
        {
            return isHome ? _home.TryChooseReward(Hero.Id, option) : _logic.TryChooseReward(option);
        }

        private RoguelikeTurn Drink(string uid)
        {
            Assert.IsTrue(_logic.TryExecute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseItem, itemUid: uid), out RoguelikeTurn turn));
            return turn;
        }

        private string Give(string itemId, int count = 1)
        {
            RoguelikeItemState item = Create(itemId, count);
            Hero.Items.Add(item);
            return item.Uid;
        }

        private static RoguelikeItemState Create(string itemId, int count)
        {
            return new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = count };
        }

        private void StartRaid(params RoguelikeEnemyState[] enemies)
        {
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(Hero.Id, enemies.ToList())));
        }

        private void LoadGame()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(_saves);
            _stateManager.Load();
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
            _home = RoguelikeTestLevels.CreateHomeProgress(_definitions, _stateManager);
        }
    }
}
