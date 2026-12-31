using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Shots, skills, statuses and the ways different enemies fight.
    /// </summary>
    public sealed class RoguelikeSkillTests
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
        private RoguelikeEnemyState Enemy => Raid.Enemies[0];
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
        [TestCase(4, 2, true)]
        [TestCase(6, 2, true)]
        [TestCase(7, 2, false)]
        [TestCase(3, 1, true)]
        [TestCase(3, 3, true)]
        [TestCase(2, 1, false)]
        public void BowReachesThreeLines(int x, int y, bool isReached)
        {
            Start("Ranger", HALL, Sleeper(1, x, y));
            Assert.AreEqual(isReached, _logic.TryGetTarget(out _));
        }

        [Test]
        public void SwordReachesOnlyTheCellInFront()
        {
            Start("Warrior", HALL, Sleeper(1, 3, 2));
            Assert.IsFalse(_logic.TryGetTarget(out _));
            Enemy.Cell = new RoguelikeCellState { X = 2, Y = 2 };
            Assert.IsTrue(_logic.TryGetTarget(out _));
        }

        [Test]
        public void EnemyClosesTheOneBehindAndTheChosenOneIsHit()
        {
            Start("Ranger", HALL, Sleeper(1, 3, 2), Sleeper(2, 5, 2), Sleeper(3, 4, 1));
            CollectionAssert.AreEqual(new[] { 1, 3 }, _logic.FindTargets().Select(enemy => enemy.Id));

            Raid.MissCount = 2;
            Assert.AreEqual(3, Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, 3)).Events[0].EnemyId);
            Assert.AreEqual(10, Raid.FindEnemyAt(new Vector2Int(3, 2)).Health);
        }

        [Test]
        public void StepForwardIntoAnEnemyHitsItAndNotTheChosenOne()
        {
            Start("Ranger", HALL, Sleeper(1, 4, 1), Sleeper(2, 2, 2));
            Assert.AreEqual(2, Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.StepForward, 1)).Events[0].EnemyId);
        }

        [Test]
        public void ShotsSpendArrowsAndWithoutThemOnlyFistsAreLeft()
        {
            Start("Ranger", HALL, Sleeper(1, 4, 2));
            Hero.Items.Find(item => item.ItemId == "Arrow").Count = 1;
            RoguelikeTurn lastShot = Execute(RoguelikeHeroCommand.Attack);
            Assert.AreEqual(RoguelikeTurnEventKind.HeroShot, lastShot.Events[0].Kind);
            Assert.AreEqual(Hero.Items.Find(item => item.ItemId == "Bow").Uid, lastShot.WeaponUid);

            Assert.IsNull(Hero.Items.Find(item => item.ItemId == "Arrow"));
            Assert.IsFalse(_logic.TryGetTarget(out _));
            Assert.IsFalse(_logic.GetSkills()[0].CanUse);
            Raid.Enemies.Clear();
            Raid.Enemies.Add(Sleeper(1, 2, 2));
            Assert.IsNull(Execute(RoguelikeHeroCommand.Attack).WeaponUid);
        }

        [Test]
        public void PiercingShotHitsTheWholeLineForOneArrow()
        {
            Start("Ranger", HALL, Sleeper(1, 3, 2), Sleeper(2, 5, 2), Sleeper(3, 4, 1));
            Raid.MissCount = 2;
            int arrowCount = Hero.CountItems("Arrow");
            RoguelikeTurn turn = Skill("PiercingShot");

            CollectionAssert.AreEqual(new[] { 1, 2 }, Ids(turn, RoguelikeTurnEventKind.EnemyDamaged));
            Assert.AreEqual(arrowCount - 1, Hero.CountItems("Arrow"));
        }

        [Test]
        public void CooldownIsCountedInTurnsAndSurvivesARestart()
        {
            Start("Pyromancer", HALL, Sleeper(1, 3, 2));
            Enemy.Health = 1000;
            Skill("FireBolt");
            Assert.AreEqual(3, Raid.GetCooldown("FireBolt"));
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Skill("FireBolt").Move.Kind);

            Execute(RoguelikeHeroCommand.Wait);
            LoadGame();
            Assert.AreEqual(2, Raid.GetCooldown("FireBolt"));
            Execute(RoguelikeHeroCommand.Wait);
            Execute(RoguelikeHeroCommand.TurnLeft);
            Execute(RoguelikeHeroCommand.TurnRight);
            Assert.AreEqual(1, Raid.GetCooldown("FireBolt"));
            Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual(0, Raid.GetCooldown("FireBolt"));
        }

        [Test]
        public void FireWaveBurnsThreeCellsAndNeverMisses()
        {
            Start("Pyromancer", HALL, Sleeper(1, 2, 1), Sleeper(2, 2, 2), Sleeper(3, 2, 3), Sleeper(4, 3, 2));
            _definitions.Enemies["Slime"].ArmorClass = 1000;
            // A killed enemy does not burn, so nobody may die from the wave.
            Raid.Enemies.ForEach(enemy => enemy.Health = 1000);
            RoguelikeTurn turn = Skill("FireWave");
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, turn.Events
                .Where(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.StatusApplied && turnEvent.StatusId == "Burning")
                .Select(turnEvent => turnEvent.EnemyId));
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, Ids(turn, RoguelikeTurnEventKind.EnemyDamaged));
        }

        [Test]
        public void BurningHurtsThreeTimesFromTheNextTurnAndWeakensTheArmor()
        {
            Start("Pyromancer", HALL, Sleeper(1, 4, 2));
            Enemy.Health = 1000;
            _definitions.Skills["FireBolt"].IsSureHit = true;
            _logic.TryGetTarget(out RoguelikeTarget before);
            int health = Skill("FireBolt").Events.Last(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged).HealthLeft;
            Assert.AreEqual(health, Enemy.Health);
            // The enemy walks, but stays in reach of the staff.
            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget burning));
            Assert.AreEqual(Mathf.Min(before.HitPercent + 10, 95), burning.HitPercent);

            for (int i = 1; i <= 5; i++)
            {
                Execute(RoguelikeHeroCommand.Wait);
                Assert.AreEqual(health - 2 * Mathf.Min(i, 3), Enemy.Health);
            }

            CollectionAssert.IsEmpty(Enemy.Statuses);
        }

        [Test]
        public void SureHitOfASkillDoesNotTakeAwayTheOneAfterMisses()
        {
            Start("Pyromancer", HALL, Sleeper(1, 4, 2));
            Enemy.Health = 1000;
            _definitions.Skills["FireBolt"].IsSureHit = true;
            Raid.MissCount = 2;
            Skill("FireBolt");
            Assert.AreEqual(2, Raid.MissCount);

            Raid.Cooldowns.Clear();
            _definitions.Skills["FireBolt"].IsSureHit = false;
            Skill("FireBolt");
            Assert.AreEqual(0, Raid.MissCount);
        }

        [Test]
        public void EnemiesDoNotBurnAfterTheHeroHasBurntDown()
        {
            Start("Pyromancer", HALL, Sleeper(1, 6, 2));
            Enemy.Statuses.Add(new RoguelikeStatusState { StatusId = "Burning", TurnsLeft = 3 });
            Raid.Hero.Statuses.Add(new RoguelikeStatusState { StatusId = "Burning", TurnsLeft = 3 });
            Raid.Hero.Health = 1;
            CollectionAssert.AreEqual(
                new[] { RoguelikeTurnEventKind.HeroDamaged, RoguelikeTurnEventKind.HeroDied },
                Execute(RoguelikeHeroCommand.Wait).Events.Select(turnEvent => turnEvent.Kind));
        }

        [Test]
        public void FireCanKill()
        {
            Start("Pyromancer", HALL, Sleeper(1, 6, 2));
            Enemy.Health = 2;
            Enemy.Statuses.Add(new RoguelikeStatusState { StatusId = "Burning", TurnsLeft = 3 });
            CollectionAssert.AreEqual(
                new[] { RoguelikeTurnEventKind.EnemyDamaged, RoguelikeTurnEventKind.EnemyDied },
                Execute(RoguelikeHeroCommand.Wait).Events.Select(turnEvent => turnEvent.Kind));
            CollectionAssert.IsEmpty(Raid.Enemies);
        }

        [Test]
        public void StunTakesTwoActionsThenProtectsForFiveTurns()
        {
            Start("Warrior", HALL, Fighter(1, 2, 2, "Slime"));
            Enemy.Health = 1000;
            Raid.MissCount = 2;
            CollectionAssert.AreEqual(
                new[] { RoguelikeTurnEventKind.EnemyDamaged, RoguelikeTurnEventKind.StatusApplied, RoguelikeTurnEventKind.EnemySkipped },
                Skill("StunningBlow").Events.Select(turnEvent => turnEvent.Kind));
            Assert.AreEqual("Stun", Enemy.Statuses.Single().StatusId);
            Assert.AreEqual(RoguelikeTurnEventKind.EnemySkipped, Execute(RoguelikeHeroCommand.Wait).Events.Single().Kind);
            Assert.AreEqual("StunImmunity", Enemy.Statuses.Single().StatusId);

            Raid.Hero.Health = 1000;
            for (int i = 0; i < 5; i++)
            {
                Raid.Cooldowns.Clear();
                Raid.MissCount = 2;
                Assert.AreEqual(
                    "StunImmunity",
                    Skill("StunningBlow").Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.StatusBlocked).StatusId);
            }

            Raid.Cooldowns.Clear();
            Raid.MissCount = 2;
            Assert.IsTrue(Skill("StunningBlow").Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.StatusApplied));
        }

        [TestCase("BattleWand", "LongSword")]
        [TestCase("LongSword", "BattleWand")]
        [TestCase("Dagger", "LongSword")]
        public void SkillTakesTheFirstFittingWeaponOfAllHeldOnes(string rightHand, string leftHand)
        {
            Start("Warrior", HALL, Sleeper(1, 2, 2));
            Hold("RightHand", rightHand);
            Hold("LeftHand", leftHand);
            Hero.Items.Add(new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = "Shard", Count = 1 });
            string itemId = rightHand == "BattleWand" ? leftHand : rightHand;
            string uid = Hero.Items.Find(item => item.ItemId == itemId).Uid;
            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
            RoguelikeSkillStats skill = stats.FindSkill("StunningBlow");
            RoguelikeWeaponStats weapon = stats.FindWeapon(uid);
            Assert.IsTrue(skill.IsWeaponRight);
            Assert.AreEqual(weapon.AttackBonus, skill.AttackBonus);
            Assert.AreEqual(weapon.Damage, skill.Damage);

            Assert.AreEqual(uid, Skill("StunningBlow").WeaponUid);
        }

        [Test]
        public void SkillWithoutAFittingWeaponIsNotAvailable()
        {
            Start("Warrior", HALL, Sleeper(1, 2, 2));
            Hold("RightHand", "BattleStaff");
            Hero.Equipment["LeftHand"] = Hero.Equipment["RightHand"];
            Assert.AreEqual(RoguelikeBlockReason.WrongWeapon, _logic.GetSkills()[0].Reason);
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Skill("StunningBlow").Move.Kind);
        }

        [Test]
        public void StunnedHeroSkipsTheActionButMayTurn()
        {
            Start("Warrior", HALL);
            Raid.Hero.Statuses.Add(new RoguelikeStatusState { StatusId = "Stun", TurnsLeft = 1 });
            Assert.AreEqual(RoguelikeHeroMoveKind.Turn, Execute(RoguelikeHeroCommand.TurnLeft).Move.Kind);
            Execute(RoguelikeHeroCommand.TurnRight);
            Assert.AreEqual(RoguelikeHeroMoveKind.Wait, Execute(RoguelikeHeroCommand.StepForward).Move.Kind);
            Assert.AreEqual(RoguelikeHeroMoveKind.Step, Execute(RoguelikeHeroCommand.StepForward).Move.Kind);
        }

        [Test]
        public void BruteShowsTheStrikeAndItAlwaysHitsWhoStays()
        {
            Start("Warrior", HALL, Fighter(1, 2, 2, "Brute"));
            Raid.Hero.Health = 1000;
            Execute(RoguelikeHeroCommand.Wait);
            Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual(RoguelikeTurnEventKind.StrikePrepared, Execute(RoguelikeHeroCommand.Wait).Events.Single().Kind);
            LoadGame();

            RoguelikeTurnEvent strike = Execute(RoguelikeHeroCommand.Wait).Events.Single();
            Assert.AreEqual(RoguelikeTurnEventKind.HeroDamaged, strike.Kind);
            Assert.IsTrue(strike.IsCritical);
            Assert.That(strike.Damage, Is.InRange(4, 10));
            Assert.IsNull(Enemy.StrikeCell);
        }

        [Test]
        public void StepAsideAndStunSaveFromTheStrike()
        {
            Start("Warrior", HALL, Fighter(1, 2, 2, "Brute"));
            Enemy.StrikeCell = Raid.Hero.Cell;
            Assert.AreEqual(RoguelikeTurnEventKind.StrikeMissed, Execute(RoguelikeHeroCommand.StepLeft).Events.Single().Kind);

            Execute(RoguelikeHeroCommand.StepRight);
            Enemy.Cell = new RoguelikeCellState { X = 2, Y = 2 };
            Enemy.StrikeCell = Raid.Hero.Cell;
            Raid.MissCount = 2;
            Assert.IsTrue(Skill("StunningBlow").Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.StrikeCancelled));
            Assert.IsNull(Enemy.StrikeCell);
        }

        [Test]
        public void WolfActsTwiceEveryThirdTurn()
        {
            Start("Warrior", HALL, Fighter(1, 8, 2, "Wolf"));
            _definitions.Enemies["Wolf"].SightRange = 9;
            Assert.AreEqual(1, Execute(RoguelikeHeroCommand.Wait).Events.Count);
            Assert.AreEqual(1, Execute(RoguelikeHeroCommand.Wait).Events.Count);
            Assert.AreEqual(2, Execute(RoguelikeHeroCommand.Wait).Events.Count);
            Assert.AreEqual(new Vector2Int(4, 2), Enemy.Cell.ToVector());
        }

        [Test]
        public void ArcherShootsOnlyAlongItsLine()
        {
            Start("Warrior", HALL, Fighter(1, 5, 2, "Archer"));
            Assert.AreEqual(RoguelikeTurnEventKind.EnemyShot, Execute(RoguelikeHeroCommand.Wait).Events[0].Kind);
            Assert.AreEqual(RoguelikeTurnEventKind.EnemyMoved, Execute(RoguelikeHeroCommand.StepLeft).Events.Single().Kind);
        }

        [Test]
        public void ArcherComesToTheLineAndNotToTheHero()
        {
            Start("Warrior", HALL, Fighter(1, 5, 3, "Archer"));
            Raid.Hero.Health = 1000;
            Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual(new Vector2Int(5, 2), Enemy.Cell.ToVector());
            Assert.AreEqual(RoguelikeTurnEventKind.EnemyShot, Execute(RoguelikeHeroCommand.Wait).Events[0].Kind);
        }

        [Test]
        public void StunTakesOneActionOfTwo()
        {
            Start("Warrior", HALL, Fighter(1, 6, 2, "Wolf"));
            Enemy.ChaseTurns = 2;
            Enemy.Statuses.Add(new RoguelikeStatusState { StatusId = "Stun", TurnsLeft = 1 });
            CollectionAssert.AreEqual(
                new[] { RoguelikeTurnEventKind.EnemySkipped, RoguelikeTurnEventKind.EnemyMoved },
                Execute(RoguelikeHeroCommand.Wait).Events.Select(turnEvent => turnEvent.Kind));
        }

        [Test]
        public void EveryActionOfOneTurnIsSkippedApart()
        {
            Start("Warrior", HALL, Fighter(1, 6, 2, "Wolf"));
            Enemy.ChaseTurns = 2;
            Put(Enemy, "Stun");
            CollectionAssert.AreEqual(
                new[] { RoguelikeTurnEventKind.EnemySkipped, RoguelikeTurnEventKind.EnemySkipped },
                Execute(RoguelikeHeroCommand.Wait).Events.Select(turnEvent => turnEvent.Kind));
            Assert.AreEqual("StunImmunity", Enemy.Statuses.Single().StatusId);
        }

        [Test]
        public void HobbledEnemyStaysInItsCellForTwoTurnsAfterTheRoots()
        {
            Start("Warrior", HALL, Fighter(1, 6, 2, "Wolf"));
            Put(Enemy, "Entangled");
            // Two skipped actions, then two turns without steps. The third turn of the wolf brings an extra action.
            for (int i = 0; i < 4; i++)
            {
                Execute(RoguelikeHeroCommand.Wait);
                Assert.AreEqual(new Vector2Int(6, 2), Enemy.Cell.ToVector());
            }

            Assert.IsEmpty(Enemy.Statuses);
            Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual(new Vector2Int(5, 2), Enemy.Cell.ToVector());
        }

        [TestCase("Brute", 2)]
        [TestCase("Archer", 2)]
        [TestCase("Archer", 4)]
        public void HobbledEnemyAttacksWhomItReaches(string enemyId, int x)
        {
            Start("Warrior", HALL, Fighter(1, x, 2, enemyId));
            Raid.Hero.Health = 1000;
            Put(Enemy, "Hobbled");
            Assert.IsTrue(Execute(RoguelikeHeroCommand.Wait).Events.Exists(turnEvent =>
                turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged || turnEvent.Kind == RoguelikeTurnEventKind.EnemyMissed));
            Assert.AreEqual(new Vector2Int(x, 2), Enemy.Cell.ToVector());
        }

        [Test]
        public void HobbledEnemyDoesNotGiveUpTheSearch()
        {
            Start("Warrior", HALL, Fighter(1, 6, 2, "Slime"));
            _definitions.Enemies["Slime"].SightRange = 1;
            Enemy.LastSeen = Raid.Hero.Cell;
            Put(Enemy, "Hobbled");
            Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual(new Vector2Int(6, 2), Enemy.Cell.ToVector());
            Assert.AreEqual(0, Enemy.SearchCount + Enemy.QueueCount);
            Assert.AreEqual(RoguelikeEnemyMood.Chasing, Enemy.Mood);
        }

        // The hero shoots to the east from the given cell.
        [TestCase(5, 3)]
        [TestCase(2, 1)]
        [TestCase(1, 1)]
        public void RetreatShotMovesTheHeroBackUpToTwoCells(int from, int to)
        {
            Start("Ranger", HALL, Sleeper(1, 8, 2));
            Raid.Hero.Cell = new RoguelikeCellState { X = from, Y = 2 };
            Enemy.Cell = new RoguelikeCellState { X = from + 1, Y = 2 };
            Raid.MissCount = 2;
            int arrowCount = Hero.CountItems("Arrow");
            RoguelikeTurn turn = Skill("RetreatShot");

            Assert.AreEqual(new Vector2Int(to, 2), Raid.Hero.Cell.ToVector());
            Assert.AreEqual(RoguelikeDirection.East, Raid.Hero.Facing);
            Assert.AreEqual(Hero.Items.Find(item => item.ItemId == "Bow").Uid, turn.WeaponUid);
            Assert.IsTrue(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged && turnEvent.EnemyId == 1));
            Assert.AreEqual(arrowCount - 1, Hero.CountItems("Arrow"));
            Assert.AreEqual(8, Raid.GetCooldown("RetreatShot"));
        }

        [Test]
        public void RetreatShotReachesTheEdgeOfTheRangeFromTheOldCell()
        {
            Start("Ranger", HALL, Sleeper(1, 8, 2));
            Raid.Hero.Cell = new RoguelikeCellState { X = 3, Y = 2 };
            Assert.IsTrue(Skill("RetreatShot").Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroShot));
            Assert.AreEqual(new Vector2Int(1, 2), Raid.Hero.Cell.ToVector());
        }

        [Test]
        public void RetreatShotMovesTheHeroEvenAfterAMiss()
        {
            Start("Ranger", HALL, Sleeper(1, 7, 2));
            _definitions.Enemies[Enemy.EnemyId].ArmorClass = 1000;
            Raid.Hero.Cell = new RoguelikeCellState { X = 4, Y = 2 };
            // Even a hopeless attack has a small chance, so a few seeds are enough to see a miss.
            for (int i = 0; i < 20; i++)
            {
                Raid.Cooldowns.Clear();
                Raid.MissCount = 0;
                Raid.Hero.Health = 20;
                Enemy.Cell = new RoguelikeCellState { X = 7, Y = 2 };
                Raid.Hero.Cell = new RoguelikeCellState { X = 4, Y = 2 };
                RoguelikeTurn turn = Skill("RetreatShot");
                Assert.AreEqual(new Vector2Int(2, 2), Raid.Hero.Cell.ToVector());
                if (turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroMissed))
                    return;
            }

            Assert.Fail("Every shot has hit.");
        }

        [Test]
        public void EnemyBehindShortensTheJumpBack()
        {
            Start("Ranger", HALL, Sleeper(1, 7, 2), Sleeper(2, 3, 2));
            Raid.Hero.Cell = new RoguelikeCellState { X = 5, Y = 2 };
            Skill("RetreatShot");
            Assert.AreEqual(new Vector2Int(4, 2), Raid.Hero.Cell.ToVector());
        }

        [Test]
        public void HobbledHeroShootsWithoutTheJumpBack()
        {
            Start("Ranger", HALL, Sleeper(1, 7, 2));
            Raid.Hero.Cell = new RoguelikeCellState { X = 5, Y = 2 };
            Put(Raid.Hero, "Hobbled");
            RoguelikeTurn turn = Skill("RetreatShot");
            Assert.IsTrue(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroShot));
            Assert.AreEqual(new Vector2Int(5, 2), Raid.Hero.Cell.ToVector());
        }

        [Test]
        public void HobbledHeroTurnsAndAttacksButDoesNotStepOrLeap()
        {
            Start("Pyromancer", HALL, Sleeper(1, 3, 2));
            Hero.Skills.Add("Leap");
            Put(Raid.Hero, "Hobbled");
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Execute(RoguelikeHeroCommand.StepLeft).Move.Kind);
            Assert.AreEqual(0, Raid.TurnCount);
            Assert.AreEqual(RoguelikeBlockReason.CannotMove, _logic.GetSkills().Find(skill => skill.Id == "Leap").Reason);
            Assert.AreEqual(RoguelikeHeroMoveKind.Turn, Execute(RoguelikeHeroCommand.TurnLeft).Move.Kind);
            Execute(RoguelikeHeroCommand.TurnRight);
            Assert.AreEqual(RoguelikeHeroMoveKind.Attack, Execute(RoguelikeHeroCommand.Attack).Move.Kind);
        }

        [TestCase("Stun", "Frozen")]
        [TestCase("Stun", "Entangled")]
        [TestCase("Frozen", "Stun")]
        [TestCase("Frozen", "Entangled")]
        [TestCase("Entangled", "Stun")]
        [TestCase("Entangled", "Frozen")]
        public void StatusesThatSkipActionsAreNotPutTogether(string first, string second)
        {
            Start("Warrior", HALL, Fighter(1, 6, 2, "Slime"));
            RoguelikeStatusLogic logic = new RoguelikeStatusLogic(_definitions);
            Assert.IsTrue(logic.TryApply(Enemy, first));
            Assert.IsFalse(logic.TryApply(Enemy, second));
            Assert.AreEqual(first, logic.FindBlocker(Enemy, second));

            // The same one again only brings the longer time back.
            Enemy.Statuses[0].TurnsLeft = 1;
            Assert.IsTrue(logic.TryApply(Enemy, first));
            Assert.AreEqual(2, Enemy.Statuses.Single().TurnsLeft);

            logic.TrySkipAction(Enemy);
            logic.TrySkipAction(Enemy);
            Assert.IsTrue(logic.TryApply(Enemy, second));
        }

        [TestCase("Frozen", "Weakened")]
        [TestCase("Entangled", "Hobbled")]
        public void RenewedNextStatusLastsAllItsTurns(string statusId, string nextId)
        {
            Start("Warrior", HALL, Fighter(1, 6, 2, "Slime"));
            Raid.Hero.Health = 1000;
            Put(Enemy, statusId);
            Enemy.Statuses.Add(new RoguelikeStatusState { StatusId = nextId, TurnsLeft = 2 });
            Execute(RoguelikeHeroCommand.Wait);
            Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual(_definitions.Statuses[nextId].Turns, Enemy.Statuses.Single(status => status.StatusId == nextId).TurnsLeft);
        }

        [Test]
        public void DescriptionOfASkillTellsItsStatusAndWhatComesNext()
        {
            RoguelikeItemDescriber describer = new RoguelikeItemDescriber(_definitions, RoguelikeTestLevels.CreateLocalization(_definitions));
            string text = describer.DescribeSkill(_definitions.Skills["Entangle"], 15);
            StringAssert.Contains("опутан, пропустит действий: 2.", text);
            StringAssert.Contains("стреножен, ходов: 2.", text);
        }

        [Test]
        public void MissingBanOfTwoSkippingStatusesIsReported()
        {
            List<string> issues = new List<string>();
            _definitions.Statuses["Frozen"].BlockedBy.Remove("Stun");
            _definitions.Statuses["Stun"].BlocksMovement = true;
            RoguelikeSkillsValidation.CheckCatalog(_definitions, issues);
            Assert.AreEqual(2, issues.Count, string.Join("\n", issues));
            Assert.IsTrue(issues.Exists(issue => issue.Contains("'Frozen'") && issue.Contains("'Stun'")));
        }

        [Test]
        public void HitTellsASearchingEnemyWhereTheHeroIs()
        {
            Start("Ranger", HALL, Fighter(1, 6, 2, "Slime"));
            Enemy.Health = 1000;
            Enemy.SearchCount = 1;
            Raid.MissCount = 2;
            Execute(RoguelikeHeroCommand.Attack);
            Assert.AreEqual(new Vector2Int(5, 2), Enemy.Cell.ToVector());
        }

        [Test]
        public void SkillWithALongerReachShowsItsTarget()
        {
            Start("Pyromancer", HALL, Sleeper(1, 5, 2));
            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget target));
            Assert.IsFalse(target.CanAttack);
            // The target stays while the skill gets ready.
            Raid.Cooldowns["FireBolt"] = 2;
            Assert.IsTrue(_logic.TryGetTarget(out _));
        }

        [Test]
        public void RememberedAttackIsLostWithItsTarget()
        {
            Start("Ranger", HALL, Sleeper(1, 3, 2), Sleeper(2, 5, 1));
            RoguelikeHeroAction attack = new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, 1);
            Assert.IsFalse(_logic.IsTargetLost(attack));
            Raid.Enemies.RemoveAt(0);
            Assert.IsTrue(_logic.IsTargetLost(attack));
            Assert.IsFalse(_logic.IsTargetLost(RoguelikeHeroCommand.Attack));
        }

        [Test]
        public void FireWaveDoesNotGoThroughACorner()
        {
            Start("Pyromancer", new[] { "#####", "##..#", "#<#.#", "#...#", "#####" }, Sleeper(1, 2, 1), Sleeper(2, 2, 3));
            CollectionAssert.AreEqual(new[] { 2 }, Ids(Skill("FireWave"), RoguelikeTurnEventKind.EnemyDamaged));
        }

        [Test]
        public void TurnsGoOnWhileTheDiskIsFull()
        {
            Start("Pyromancer", HALL);
            _saves.IsBroken = true;
            LogAssert.ignoreFailingMessages = true;
            for (int i = 1; i <= 25; i++)
            {
                Execute(i % 2 == 0 ? RoguelikeHeroCommand.Wait : RoguelikeHeroCommand.TurnLeft);
                Assert.AreEqual(i / 2, Raid.TurnCount);
            }

            _saves.IsBroken = false;
            Execute(RoguelikeHeroCommand.Wait);
            LoadGame();
            Assert.AreEqual(13, Raid.TurnCount);
        }

        [Test]
        public void RestOnTheDescentIsNotInterrupted()
        {
            Start("Pyromancer", new[] { "#####", "#<>.#", "#####" });
            Assert.IsTrue(Execute(RoguelikeHeroCommand.StepForward).StopsWalking);
            Assert.IsFalse(Execute(RoguelikeHeroCommand.Wait).StopsWalking);
        }

        [Test]
        public void DescentIsATurnForCooldowns()
        {
            Start("Pyromancer", HALL);
            Raid.Cooldowns["FireBolt"] = 3;
            Descend();
            Assert.AreEqual(2, Raid.GetCooldown("FireBolt"));
        }

        // Half of the health of the warrior is 16.
        [TestCase(9, 10, 11)]
        [TestCase(8, 10, 10)]
        [TestCase(9, 16, 16)]
        [TestCase(9, 20, 20)]
        public void DescentIsATurnForHealingPerks(int turnCount, int health, int expected)
        {
            Start("Warrior", HALL);
            Hero.Perks.Add("Regeneration");
            Raid.TurnCount = turnCount;
            Raid.Hero.Health = health;
            Descend();
            Assert.AreEqual(expected, Raid.Hero.Health);
        }

        [Test]
        public void ArcherDoesNotShootThroughOthers()
        {
            Start("Warrior", new[] { "########", "#<.....#", "########" }, Sleeper(1, 3, 1), Fighter(2, 5, 1, "Archer"));
            Assert.IsFalse(Execute(RoguelikeHeroCommand.Wait).Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyShot));
        }

        [Test]
        public void ArcherStepsBackButNotTwiceInARow()
        {
            Start("Warrior", HALL, Fighter(1, 2, 2, "Archer"));
            Execute(RoguelikeHeroCommand.Wait);
            Assert.AreEqual(new Vector2Int(3, 2), Enemy.Cell.ToVector());
            Assert.AreEqual(RoguelikeTurnEventKind.EnemyShot, Execute(RoguelikeHeroCommand.StepForward).Events[0].Kind);
            Assert.AreEqual(new Vector2Int(3, 2), Enemy.Cell.ToVector());
        }

        [TestCase("Warrior", 12, 32)]
        [TestCase("Ranger", 9, 20)]
        [TestCase("Pyromancer", 7, 16)]
        public void ClassesStartWithTheNumbersOfTheDesign(string classId, int armorClass, int health)
        {
            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions)
                .Calculate(new RoguelikeCharacterFactory(_definitions).Create(classId, "Human"));
            Assert.AreEqual(armorClass, stats.ArmorClass);
            Assert.AreEqual(health, stats.MaxHealth);
            Assert.AreEqual(2, stats.Weapons[0].AttackBonus);
        }

        private void Start(string classId, string[] rows, params RoguelikeEnemyState[] enemies)
        {
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create(classId, "Human"));
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(Hero.Id, enemies.ToList(), rows)));
        }

        private void Descend()
        {
            Assert.IsTrue(_stateManager.EnterLevel(
                RoguelikeTestLevels.CreateRaid(Hero.Id, new List<RoguelikeEnemyState>(), HALL),
                new RoguelikeCharacterCalculator(_definitions).Calculate(Hero),
                null));
        }

        private void Hold(string slotId, string itemId)
        {
            RoguelikeItemState item = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = 1 };
            Hero.Items.RemoveAll(old => old.Uid == Hero.Equipment.GetValueOrDefault(slotId));
            Hero.Items.Add(item);
            Hero.Equipment[slotId] = item.Uid;
        }

        private static RoguelikeEnemyState Sleeper(int id, int x, int y)
        {
            return RoguelikeTestLevels.CreateEnemy(id, x, y);
        }

        private static RoguelikeEnemyState Fighter(int id, int x, int y, string enemyId)
        {
            return RoguelikeTestLevels.CreateEnemy(id, x, y, RoguelikeEnemyMood.Chasing, enemyId);
        }

        private void Put(RoguelikeCreatureState creature, string statusId)
        {
            Assert.IsTrue(new RoguelikeStatusLogic(_definitions).TryApply(creature, statusId));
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

        private static IEnumerable<int> Ids(RoguelikeTurn turn, RoguelikeTurnEventKind kind)
        {
            return turn.Events.Where(turnEvent => turnEvent.Kind == kind).Select(turnEvent => turnEvent.EnemyId);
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
