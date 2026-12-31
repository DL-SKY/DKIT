using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Statuses that enemies put on the hero.
    /// </summary>
    public sealed class RoguelikeEnemyStatusTests
    {
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeStateManager _stateManager;
        private RoguelikeHeroLogic _logic;

        private RoguelikeRaidState Raid => _stateManager.State.Raid;

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
        }

        [TestCase("Spider", "Venom")]
        [TestCase("Ghoul", "Bleeding")]
        public void CommonHitPutsTheStatusAndAMissDoesNot(string enemyId, string statusId)
        {
            _definitions.Enemies[enemyId].HitStatusChance = 100;
            StartRaid(enemyId);
            int hitCount = 0;
            for (int i = 0; i < 40; i++)
            {
                Raid.Hero.Health = 30;
                Raid.Hero.Statuses.Clear();
                List<RoguelikeTurnEvent> events = Wait().Events;
                bool isHit = events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged && turnEvent.StatusId == null);
                hitCount += isHit ? 1 : 0;
                Assert.AreEqual(isHit, events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroStatusApplied && turnEvent.StatusId == statusId));
                Assert.AreEqual(isHit, Raid.Hero.Statuses.Exists(status => status.StatusId == statusId));
            }

            Assert.That(hitCount, Is.InRange(1, 39));
        }

        [Test]
        public void ChanceIsNotEveryHit()
        {
            StartRaid("Spider");
            int hitCount = 0;
            int statusCount = 0;
            for (int i = 0; i < 400; i++)
            {
                Raid.Hero.Health = 30;
                Raid.Hero.Statuses.Clear();
                List<RoguelikeTurnEvent> events = Wait().Events;
                hitCount += events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged && turnEvent.StatusId == null);
                statusCount += events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroStatusApplied);
            }

            Assert.AreEqual(_definitions.Enemies["Spider"].HitStatusChance, 100f * statusCount / hitCount, 10f);
        }

        [Test]
        public void VenomHurtsAsLongAsTheDefinitionSays()
        {
            StartRaid("Spider");
            Raid.Enemies.Clear();
            RoguelikeStatusDef venom = _definitions.Statuses["Venom"];
            Raid.Hero.Statuses.Add(new RoguelikeStatusState { StatusId = venom.Id, TurnsLeft = venom.Turns, IsNew = true });
            int health = Raid.Hero.Health;
            for (int i = 0; i < venom.Turns + 3; i++)
                Wait();

            Assert.AreEqual(health - venom.Turns, Raid.Hero.Health);
            CollectionAssert.IsEmpty(Raid.Hero.Statuses);
        }

        [Test]
        public void HitsInEveryTurnDoNotStopTheBleeding()
        {
            _definitions.Enemies["Ghoul"].HitStatusChance = 100;
            _definitions.Enemies["Ghoul"].AttackBonus = 100;
            StartRaid("Ghoul");
            Wait();
            for (int i = 0; i < 5; i++)
            {
                Raid.Hero.Health = 30;
                Assert.IsTrue(Wait().Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged && turnEvent.StatusId == "Bleeding"));
            }

            Assert.AreEqual(1, Raid.Hero.Statuses.Count);
        }

        [Test]
        public void MinotaurCausesBleedingOnlyWithTheStrongStrike()
        {
            StartRaid("Minotaur");
            int strikeCount = 0;
            for (int i = 0; i < 40; i++)
            {
                Raid.Hero.Health = 30;
                Raid.Hero.Statuses.Clear();
                List<RoguelikeTurnEvent> events = Wait().Events;
                bool isStrike = events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged && turnEvent.IsCritical);
                strikeCount += isStrike ? 1 : 0;
                Assert.AreEqual(isStrike, Raid.Hero.Statuses.Exists(status => status.StatusId == "Bleeding"));
            }

            Assert.Greater(strikeCount, 0);
        }

        [Test]
        public void DeathFromAStatusNamesItAsTheKiller()
        {
            StartRaid("Spider");
            Raid.Enemies.Clear();
            Raid.Hero.Health = 1;
            Raid.Hero.Statuses.Add(new RoguelikeStatusState { StatusId = "Venom", TurnsLeft = 3 });
            Wait();
            Assert.IsNull(Raid);
            Assert.AreEqual("Venom", _stateManager.State.Reports.Last().KilledBy);
        }

        [Test]
        public void EnemyWindowTellsAboutTheStatus()
        {
            RoguelikeEnemyDescriber describer = new RoguelikeEnemyDescriber(_definitions, RoguelikeTestLevels.CreateLocalization(_definitions));
            StringAssert.Contains("паучий яд, шанс 40%", describer.Describe(RoguelikeTestLevels.CreateEnemy(1, 1, 1, enemyId: "Spider"), null));
            StringAssert.Contains("Сильный удар вызывает: кровотечение", describer.Describe(RoguelikeTestLevels.CreateEnemy(1, 1, 1, enemyId: "Minotaur"), null));
            StringAssert.DoesNotContain("вызывает", describer.Describe(RoguelikeTestLevels.CreateEnemy(1, 1, 1, enemyId: "Brute"), null));
        }

        [Test]
        public void WrongStatusesAreReported()
        {
            RoguelikeEnemyDef slime = _definitions.Enemies["Slime"];
            slime.HitStatus = "Nothing";
            slime.StrongStatus = "Bleeding";
            List<string> issues = new List<string>();
            RoguelikeEnemiesValidation.CheckEnemy(slime, _definitions, issues);
            Assert.AreEqual(3, issues.Count, string.Join("\n", issues));
        }

        // The hero is at (1, 1), the enemy is next to it and already hunts.
        private void StartRaid(string enemyId)
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(new RoguelikeMemorySaveManager());
            _stateManager.Load();
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
            RoguelikeCharacterState warrior = new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human");
            _stateManager.AddCharacter(warrior);
            RoguelikeRaidState raid = RoguelikeTestLevels.CreateRaid(
                warrior.Id,
                new List<RoguelikeEnemyState> { RoguelikeTestLevels.CreateEnemy(1, 2, 1, RoguelikeEnemyMood.Chasing, enemyId) },
                "########",
                "#<.....#",
                "########");
            raid.Hero.Cell = RoguelikeCellState.From(new Vector2Int(1, 1));
            Assert.IsTrue(_stateManager.StartRaid(raid));
        }

        private RoguelikeTurn Wait()
        {
            Assert.IsTrue(_logic.TryExecute(RoguelikeHeroCommand.Wait, out RoguelikeTurn turn));
            return turn;
        }
    }
}
