using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeBattleTests
    {
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeHeroLogic _logic;

        private RoguelikeRaidState Raid => _stateManager.State.Raid;
        private RoguelikeEnemyState Slime => Raid.Enemies[0];

        // The hero is at (1, 2) and looks to the east, the slime is in front.
        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _saves = new RoguelikeMemorySaveManager();
            LoadGame();
            RoguelikeCharacterState warrior = new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human");
            _stateManager.AddCharacter(warrior);
            _stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(
                warrior.Id, new List<RoguelikeEnemyState> { RoguelikeTestLevels.CreateEnemy(1, 2, 2) }));
        }

        [TestCase(2, 7, 80)]
        [TestCase(1, 12, 50)]
        [TestCase(0, 100, 5)]
        [TestCase(50, 1, 95)]
        public void ShownHitChanceIsReal(int attackBonus, int armorClass, int expected)
        {
            RoguelikeDamage.TryParse("1", out RoguelikeDamage damage, out _);
            RoguelikeRandom random = new RoguelikeRandom(7);
            const int COUNT = 20000;
            int hits = Enumerable.Range(0, COUNT).Count(_ => RoguelikeAttack.Roll(random, attackBonus, armorClass, damage, 0, false).IsHit);

            Assert.AreEqual(expected, RoguelikeAttack.GetHitPercent(attackBonus, armorClass));
            Assert.AreEqual(expected, hits * 100f / COUNT, 1.5f);
        }

        [TestCase(-2, 1)]
        [TestCase(0, 1)]
        [TestCase(1, 6)]
        [TestCase(3, 16)]
        [TestCase(4, 20)]
        public void CritChanceGrowsWithLuckToTheLimit(int luck, int expected)
        {
            Assert.AreEqual(expected, _definitions.Rules.GetCritChance(luck));
        }

        [Test]
        public void CritDoublesTheWholeDamage()
        {
            RoguelikeDamage.TryParse("2+d3", out RoguelikeDamage damage, out _);
            RoguelikeRandom random = new RoguelikeRandom(7);
            for (int i = 0; i < 100; i++)
            {
                RoguelikeAttack attack = RoguelikeAttack.Roll(random, 0, 1, damage, 100, true);
                Assert.IsTrue(attack.IsCritical);
                Assert.That(attack.Damage, Is.EqualTo(6).Or.EqualTo(8).Or.EqualTo(10));
            }
        }

        [Test]
        public void StepForwardIntoAnEnemyIsAnAttack()
        {
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.StepForward);

            Assert.AreEqual(RoguelikeHeroMoveKind.Attack, turn.Move.Kind);
            Assert.AreEqual(new Vector2Int(1, 2), Raid.Hero.Cell.ToVector());
            Assert.AreEqual(1, Raid.TurnCount);
        }

        [Test]
        public void EnemyBlocksASideStepAndAnAttackOfNobodyCostsNothing()
        {
            Execute(RoguelikeHeroCommand.TurnLeft);

            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Execute(RoguelikeHeroCommand.StepRight).Move.Kind);
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Execute(RoguelikeHeroCommand.Attack).Move.Kind);
            Assert.AreEqual(0, Raid.TurnCount);
        }

        [Test]
        public void ThirdAttackAfterTwoMissesIsSure()
        {
            Raid.MissCount = 2;
            _definitions.Enemies["Slime"].ArmorClass = 1000;

            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget target));
            Assert.AreEqual(100, target.HitPercent);
            Assert.AreEqual(RoguelikeTurnEventKind.EnemyDamaged, Execute(RoguelikeHeroCommand.Attack).Events[0].Kind);
            Assert.AreEqual(0, Raid.MissCount);
        }

        [Test]
        public void WoundedSlimeWakesUpAndSpendsTheTurnOnIt()
        {
            Raid.MissCount = 2;
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.Attack);

            CollectionAssert.AreEqual(
                new[] { RoguelikeTurnEventKind.EnemyDamaged, RoguelikeTurnEventKind.EnemyWokeUp },
                turn.Events.Select(turnEvent => turnEvent.Kind));
            Assert.AreEqual(RoguelikeEnemyMood.Chasing, Slime.Mood);
            Assert.AreEqual(32, Raid.Hero.Health);
        }

        [Test]
        public void SleepingSlimeWakesUpOnlyNextToTheHero()
        {
            _definitions.Enemies["Slime"].WakeChance = 100;
            Slime.Cell = new RoguelikeCellState { X = 3, Y = 2 };
            Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual(RoguelikeEnemyMood.Asleep, Slime.Mood);

            Slime.Cell = new RoguelikeCellState { X = 2, Y = 2 };
            Assert.AreEqual(RoguelikeTurnEventKind.EnemyWokeUp, Execute(RoguelikeHeroCommand.Wait).Events.Single().Kind);
            Assert.That(Execute(RoguelikeHeroCommand.Wait).Events.Single().Kind,
                Is.EqualTo(RoguelikeTurnEventKind.HeroDamaged).Or.EqualTo(RoguelikeTurnEventKind.EnemyMissed));
        }

        [Test]
        public void TurnOfTheHeadGivesNoTurnToEnemies()
        {
            Slime.Mood = RoguelikeEnemyMood.OnGuard;
            CollectionAssert.IsEmpty(Execute(RoguelikeHeroCommand.TurnRight).Events);
        }

        [Test]
        public void DeadSlimeLeavesTheCell()
        {
            Raid.MissCount = 2;
            Slime.Health = 1;
            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.Attack);

            Assert.AreEqual(RoguelikeTurnEventKind.EnemyDied, turn.Events.Last().Kind);
            CollectionAssert.IsEmpty(Raid.Enemies);
            Assert.AreEqual(RoguelikeHeroMoveKind.Step, Execute(RoguelikeHeroCommand.StepForward).Move.Kind);
        }

        [Test]
        public void DeathEndsTheRaidAndTakesTheCharacterAtOnce()
        {
            Slime.Mood = RoguelikeEnemyMood.OnGuard;
            Raid.Hero.Health = 1;
            RoguelikeTurn turn = null;
            for (int i = 0; i < 200 && Raid != null; i++)
                turn = Execute(RoguelikeHeroCommand.Wait);

            Assert.AreEqual(RoguelikeTurnEventKind.HeroDied, turn.Events.Last().Kind);
            RoguelikeProfile saved = JsonConvert.DeserializeObject<RoguelikeProfile>(_saves.Json);
            Assert.IsNull(saved.Raid);
            CollectionAssert.IsEmpty(saved.Characters);
            Assert.IsFalse(_logic.TryExecute(RoguelikeHeroCommand.Wait, out _));
        }

        [Test]
        public void RestartDoesNotChangeTheNextRolls()
        {
            Slime.Mood = RoguelikeEnemyMood.OnGuard;
            Execute(RoguelikeHeroCommand.Attack);
            string middle = _saves.Json;
            string expected = PlayTurns();

            _saves.Json = middle;
            LoadGame();
            Assert.AreEqual(expected, PlayTurns());
        }

        [Test]
        public void EnemiesTakeDifferentPlacesAndRepeatForTheSameSeed()
        {
            RoguelikeLevel level = new RoguelikeLevelGenerator(_definitions, new RoguelikeLevelChecker())
                .Generate(new RoguelikeLevelRequest(5, _definitions.Levels["Level_01"])).Level;
            RoguelikeEnemyFactory factory = new RoguelikeEnemyFactory(_definitions);
            List<RoguelikeEnemyState> enemies = factory.Create(level, "Level_01", new RoguelikeRandom(1));

            int openEnemies = enemies.Count(enemy => !level.IsSecretRoomCell(enemy.Cell.ToVector()));
            Assert.AreEqual(_definitions.Levels["Level_01"].EnemyCount, openEnemies);
            Assert.GreaterOrEqual(enemies.Count, openEnemies);
            CollectionAssert.AllItemsAreUnique(enemies.Select(enemy => enemy.Cell.ToVector()));
            CollectionAssert.AllItemsAreUnique(enemies.Select(enemy => enemy.Id));
            Assert.IsTrue(enemies.All(enemy => level.GetSymbol(enemy.Cell.ToVector()) == RoguelikeRoomSymbols.ENEMY));
            Assert.AreEqual(
                JsonConvert.SerializeObject(enemies),
                JsonConvert.SerializeObject(factory.Create(level, "Level_01", new RoguelikeRandom(1))));
        }

        [Test]
        public void EnemyDoesNotAppearInTheCellOfTheHero()
        {
            RoguelikeLevel level = RoguelikeTestLevels.Create("####", "#<e#", "####");
            RoguelikeEnemyFactory factory = new RoguelikeEnemyFactory(_definitions);

            Assert.AreEqual(1, factory.Create(level, "Level_01", new RoguelikeRandom(1)).Count);
            CollectionAssert.IsEmpty(factory.Create(level, "Level_01", new RoguelikeRandom(1), new Vector2Int(2, 1)));
        }

        [Test]
        public void CharacterWithoutAWeaponFightsWithBareHands()
        {
            RoguelikeCharacterState warrior = new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human");
            warrior.Equipment.Remove("RightHand");

            RoguelikeWeaponStats weapon = new RoguelikeCharacterCalculator(_definitions).Calculate(warrior).Weapons.Single();
            Assert.IsNull(weapon.ItemUid);
            Assert.AreEqual(1, weapon.Damage.Max);
        }

        [Test]
        public void BrokenEnemyAndLevelAreReported()
        {
            RoguelikeEnemyDef slime = _definitions.Enemies["Slime"];
            slime.Level = 0;
            slime.MaxHealth = 0;
            slime.Damage = "d5";
            slime.StartMood = RoguelikeEnemyMood.None;
            slime.WakeChance = 101;
            slime.Sprite = "Nope";
            slime.SignHeight = 0;
            List<string> issues = new List<string>();
            RoguelikeEnemiesValidation.CheckEnemy(slime, _definitions, issues);
            Assert.AreEqual(7, issues.Count, string.Join("\n", issues));

            RoguelikeLevelDef level = _definitions.Levels["Level_01"];
            level.Enemies = new List<RoguelikeLevelEnemyDef> { new RoguelikeLevelEnemyDef { Id = "Nope", Weight = 1 } };
            issues.Clear();
            RoguelikeEnemiesValidation.CheckLevel(level, _definitions, issues);
            StringAssert.Contains("'Nope' does not exist", issues.Single());
        }

        [Test]
        public void DeeperFloorsHaveStrongerEnemiesAndEveryEnemyLivesSomewhere()
        {
            double last = 0;
            HashSet<string> found = new HashSet<string>();
            foreach (string levelId in _definitions.Raids[RoguelikeRaidDef.DEFAULT_ID].Levels)
            {
                List<RoguelikeLevelEnemyDef> enemies = _definitions.Levels[levelId].Enemies;
                double average = (double)enemies.Sum(enemy => _definitions.Enemies[enemy.Id].Level * enemy.Weight) / enemies.Sum(enemy => enemy.Weight);
                Assert.Greater(average, last, levelId);
                last = average;
                found.UnionWith(enemies.Select(enemy => enemy.Id));
            }

            HashSet<string> questBosses = new HashSet<string>(
                _definitions.Quests.Values
                    .Where(quest => quest.Kind == RoguelikeQuestKind.KillEnemy)
                    .Select(quest => quest.TargetId));
            CollectionAssert.AreEquivalent(_definitions.Enemies.Keys.Where(id => !questBosses.Contains(id)), found);
        }

        private RoguelikeTurn Execute(RoguelikeHeroCommand command)
        {
            Assert.IsTrue(_logic.TryExecute(command, out RoguelikeTurn turn));
            return turn;
        }

        private string PlayTurns()
        {
            for (int i = 0; i < 5; i++)
                _logic.TryExecute(RoguelikeHeroCommand.Wait, out _);

            return _saves.Json;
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
