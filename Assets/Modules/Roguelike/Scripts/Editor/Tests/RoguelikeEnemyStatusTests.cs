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
        [TestCase("Cultist", "Cursed")]
        [TestCase("Wraith", "Weakened")]
        [TestCase("Drake", "Burning")]
        public void CommonHitPutsTheStatusAndAMissDoesNot(string enemyId, string statusId)
        {
            _definitions.Enemies[enemyId].HitStatusChance = 100;
            StartRaid(enemyId);
            int hitCount = 0;
            for (int i = 0; i < 40; i++)
            {
                Raid.Hero.Health = 30;
                Raid.Hero.Statuses.Clear();
                PlaceEnemy();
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
            StringAssert.Contains("«паучий яд», шанс 40%", describer.Describe(RoguelikeTestLevels.CreateEnemy(1, 1, 1, enemyId: "Spider"), null));
            StringAssert.Contains("Сильный удар накладывает «кровотечение»", describer.Describe(RoguelikeTestLevels.CreateEnemy(1, 1, 1, enemyId: "Minotaur"), null));
            StringAssert.DoesNotContain("наклад", describer.Describe(RoguelikeTestLevels.CreateEnemy(1, 1, 1, enemyId: "Orc"), null));
            StringAssert.Contains("меньше 50%, урон 2+d6", describer.Describe(RoguelikeTestLevels.CreateEnemy(1, 1, 1, enemyId: "Orc"), null));
            StringAssert.Contains("пока на нём: горит, разъеден кислотой", describer.Describe(RoguelikeTestLevels.CreateEnemy(1, 1, 1, enemyId: "Troll"), null));
            StringAssert.Contains("50% урона", describer.Describe(RoguelikeTestLevels.CreateEnemy(1, 1, 1, enemyId: "Gargoyle"), null));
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

        [Test]
        public void BruteTakesOneActionAndTheHeroIsToldAboutIt()
        {
            _definitions.Enemies["Brute"].StrongEvery = 1;
            StartRaid("Brute");
            Wait();
            Assert.IsTrue(_logic.CanLeaveCell());
            Wait();
            Assert.AreEqual("Dazed", Raid.Hero.Statuses.Single().StatusId);
            Assert.IsFalse(_logic.CanLeaveCell());
            int health = Raid.Enemies[0].Health;
            Assert.IsTrue(_logic.TryExecute(RoguelikeHeroCommand.Attack, out RoguelikeTurn turn));
            Assert.AreEqual(RoguelikeTurnEventKind.HeroSkipped, turn.Events[0].Kind);
            Assert.AreEqual(health, Raid.Enemies[0].Health);
            Assert.AreEqual("StunImmunity", Raid.Hero.Statuses.Single().StatusId);
            // The next strike is already prepared, but the hero can leave in time and is protected.
            Assert.IsTrue(_logic.CanLeaveCell());
            Wait();
            Assert.AreEqual("StunImmunity", Raid.Hero.Statuses.Single().StatusId);
        }

        [Test]
        public void GolemHoldsTheHeroForTwoTurns()
        {
            _definitions.Enemies["Golem"].StrongEvery = 1;
            _definitions.Enemies["Golem"].StrongDamage = "1";
            StartRaid("Golem");
            Wait();
            Wait();
            Raid.Enemies.Clear();
            Raid.Hero.Facing = RoguelikeDirection.East;
            for (int i = 0; i < 2; i++)
            {
                Assert.IsFalse(_logic.CanLeaveCell());
                Assert.IsTrue(_logic.TryExecute(RoguelikeHeroCommand.StepForward, out RoguelikeTurn turn));
                Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, turn.Move.Kind);
                Wait();
            }

            Assert.IsTrue(_logic.CanLeaveCell());
        }

        [Test]
        public void TrollHealsUnlessItBurns()
        {
            StartRaid("Troll");
            Raid.Enemies[0].Health = 18;
            Assert.AreEqual(1, Wait().Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyHealed).Damage);
            Raid.Hero.Health = 30;
            Wait();
            Raid.Hero.Health = 30;
            Assert.IsFalse(Wait().Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyHealed));
            Assert.AreEqual(20, Raid.Enemies[0].Health);

            Raid.Enemies[0].Statuses.Add(new RoguelikeStatusState { StatusId = "Burning", TurnsLeft = 1 });
            Raid.Hero.Health = 30;
            Wait();
            Assert.AreEqual(18, Raid.Enemies[0].Health);
            Raid.Hero.Health = 30;
            Wait();
            Assert.AreEqual(19, Raid.Enemies[0].Health);
        }

        [TestCase(6, false, 1)]
        [TestCase(5, true, 9)]
        public void WoundedOrcHitsHarder(int health, bool isEnraged, int damage)
        {
            RoguelikeEnemyDef orc = _definitions.Enemies["Orc"];
            orc.Damage = "1";
            orc.RageDamage = "9";
            orc.AttackBonus = 100;
            StartRaid("Orc");
            Raid.Enemies[0].Health = health;
            Assert.AreEqual(isEnraged, RoguelikeEnemyFightLogic.IsEnraged(Raid.Enemies[0], orc));
            // The roll of 1 is always a miss.
            RoguelikeTurnEvent hit = null;
            for (int i = 0; i < 10 && hit == null; i++)
                hit = Wait().Events.Find(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged);

            Assert.AreEqual(damage, hit.Damage);
        }

        [TestCase(RoguelikeEnemyMood.Asleep, 11)]
        [TestCase(RoguelikeEnemyMood.OnGuard, 9)]
        public void SleepingGargoyleTakesHalfOfTheDamage(RoguelikeEnemyMood mood, int healthLeft)
        {
            _definitions.Items["Sword"].Weapon.Damage = "5";
            _definitions.Rules.MinCritChance = 0;
            StartRaid("Gargoyle");
            Raid.Enemies[0].Mood = mood;
            Raid.Enemies[0].Health = 14;
            Raid.Hero.Facing = RoguelikeDirection.East;
            Raid.MissCount = 5;
            Assert.IsTrue(_logic.TryExecute(RoguelikeHeroCommand.Attack, out _));
            Assert.AreEqual(healthLeft, Raid.Enemies[0].Health);
        }

        // An enemy that keeps the distance steps away.
        private void PlaceEnemy()
        {
            Raid.Enemies[0].Cell = RoguelikeCellState.From(new Vector2Int(3, 1));
            if (_definitions.Enemies[Raid.Enemies[0].EnemyId].AttackRange == 1)
                Raid.Enemies[0].Cell = RoguelikeCellState.From(new Vector2Int(2, 1));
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
