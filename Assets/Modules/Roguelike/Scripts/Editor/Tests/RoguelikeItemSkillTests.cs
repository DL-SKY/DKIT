using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Worn items that use a skill by their button.
    /// </summary>
    public sealed class RoguelikeItemSkillTests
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
        private RoguelikeStateManager _stateManager;
        private RoguelikeHeroLogic _logic;

        private RoguelikeRaidState Raid => _stateManager.State.Raid;
        private RoguelikeCharacterState Hero => _stateManager.State.Characters[0];

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(new RoguelikeMemorySaveManager());
            _stateManager.Load();
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
        }

        [Test]
        public void ItemUsesTheWholeSkillAndWaitsItsOwnTurns()
        {
            Start("Warrior", CreateTarget(4));
            string mantle = Wear("FireMantle");
            // So the only roll that matters is the damage.
            Raid.MissCount = _definitions.Rules.MissesBeforeSureHit;

            RoguelikeTurn turn = Use(mantle, 1);
            Assert.IsTrue(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroShot && turnEvent.Shot == _definitions.Skills["FireBolt"].Shot));
            Assert.IsTrue(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.StatusApplied && turnEvent.StatusId == "Burning"));
            Assert.AreEqual(1, Raid.TurnCount);
            CollectionAssert.IsEmpty(Raid.Cooldowns);

            for (int left = 10; left > 0; left--)
            {
                RoguelikeActivationInfo info = Button(mantle);
                Assert.AreEqual(left, info.TurnsLeft);
                Assert.AreEqual(RoguelikeBlockReason.Cooldown, info.Reason);
                Execute(RoguelikeHeroCommand.Wait);
            }

            Assert.AreEqual(0, Button(mantle).TurnsLeft);
            Assert.AreNotEqual(RoguelikeBlockReason.Cooldown, Button(mantle).Reason);
            CollectionAssert.IsEmpty(Raid.ItemCooldowns);
        }

        [Test]
        public void ButtonThatIsNotReadyDoesNotSpendTheTurn()
        {
            Start("Warrior", CreateTarget(4));
            string mantle = Wear("FireMantle");
            Raid.ItemCooldowns[mantle] = 5;

            Assert.IsTrue(_logic.TryCreateActivation(mantle, 1, out RoguelikeHeroAction action));
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Execute(action).Move.Kind);
            Assert.AreEqual(0, Raid.TurnCount);
            Assert.AreEqual(5, Raid.GetItemCooldown(mantle));
        }

        [Test]
        public void SameSkillOfTheHeroAndOfTheItemAreNotConnected()
        {
            Start("Pyromancer", CreateTarget(4));
            string mantle = Wear("FireMantle");
            Use(mantle, 1);
            Assert.IsTrue(_logic.GetSkills(1).Find(skill => skill.Id == "FireBolt").CanUse);

            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 1, "FireBolt"));
            Assert.AreEqual(3, Raid.GetCooldown("FireBolt"));
            Assert.AreEqual(9, Raid.GetItemCooldown(mantle));

            Raid.ItemCooldowns.Clear();
            Assert.AreEqual(RoguelikeBlockReason.Cooldown, _logic.GetSkills(1).Find(skill => skill.Id == "FireBolt").Reason);
            Assert.IsTrue(Button(mantle, 1).CanUse);
        }

        [Test]
        public void ItemMayUseTheHeldWeaponAndItsArrows()
        {
            Start("Ranger", CreateTarget(4));
            _definitions.Items["FireMantle"].Activation.Skill = "Volley";
            string mantle = Wear("FireMantle");
            Hero.Skills.Clear();
            string ammo = _definitions.Items["Bow"].Weapon.Ammo;
            int before = Hero.Items.Where(item => item.ItemId == ammo).Sum(item => item.Count);

            RoguelikeTurn turn = Use(mantle, 1);
            Assert.AreEqual(Hero.Equipment["RightHand"], turn.WeaponUid);
            Assert.AreEqual(before - _definitions.Skills["Volley"].Shots, Hero.Items.Where(item => item.ItemId == ammo).Sum(item => item.Count));

            Raid.ItemCooldowns.Clear();
            Hero.Equipment.Remove("RightHand");
            Hero.Equipment.Remove("LeftHand");
            Assert.AreEqual(RoguelikeBlockReason.WrongWeapon, Button(mantle, 1).Reason);
        }

        [Test]
        public void TwoWornItemsWithTheSameSkillAreNotConnected()
        {
            Start("Warrior", CreateTarget(4));
            _definitions.Items["WoodenShield"].Activation = _definitions.Items["FireMantle"].Activation;
            string mantle = Wear("FireMantle");
            string shield = Hero.Equipment["LeftHand"] = Create("WoodenShield");
            Use(shield, 1);
            Assert.IsTrue(Button(mantle, 1).CanUse);
            Assert.AreEqual(10, Button(shield, 1).TurnsLeft);

            Use(mantle, 1);
            Assert.AreEqual(10, Button(mantle, 1).TurnsLeft);
            Assert.AreEqual(9, Button(shield, 1).TurnsLeft);
        }

        [Test]
        public void SecondOfTwoEqualItemsIsReadyAtOnce()
        {
            Start("Warrior", CreateTarget(4));
            string first = Wear("FireMantle");
            Use(first, 1);
            string second = Create("FireMantle");
            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Equip, itemUid: second));

            Assert.IsTrue(Button(second, 1).CanUse);
            Assert.AreEqual(9, Raid.GetItemCooldown(first));
            Assert.IsFalse(_logic.TryCreateActivation(first, 1, out _));
        }

        [Test]
        public void TurnsGoOnWhenTheItemIsTakenOffThrownAndPutOnAgain()
        {
            Start("Warrior");
            string armor = Wear("LeaperArmor");
            Use(armor);
            Assert.AreEqual(20, Raid.GetItemCooldown(armor));

            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.TakeOff, itemUid: armor));
            Assert.IsFalse(_logic.GetActivations().Exists(info => info.ItemUid == armor));
            Assert.IsTrue(_logic.TryThrow(armor));
            Vector2Int cell = Raid.FloorItems.Single().Cell.ToVector();
            Assert.AreEqual(19, Raid.GetItemCooldown(armor));

            // Walks to the thing: it lies beside the hero.
            RoguelikeDirection way = new[] { RoguelikeDirection.North, RoguelikeDirection.East, RoguelikeDirection.South, RoguelikeDirection.West }
                .Single(direction => Raid.Hero.Cell.ToVector() + direction.ToOffset() == cell);
            Raid.Hero.Facing = way;
            Execute(RoguelikeHeroCommand.StepForward);
            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Equip, itemUid: armor));
            Assert.AreEqual(17, Button(armor).TurnsLeft);
            Assert.AreEqual(RoguelikeBlockReason.Cooldown, Button(armor).Reason);
        }

        [Test]
        public void TurnsGoToTheNextLevelAndSurviveARestart()
        {
            RoguelikeMemorySaveManager saves = new RoguelikeMemorySaveManager();
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(saves);
            _stateManager.Load();
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
            Start("Warrior", CreateTarget(4));
            string mantle = Wear("FireMantle");
            Use(mantle, 1);

            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
            RoguelikeRaidState next = RoguelikeTestLevels.CreateRaid(Hero.Id, new List<RoguelikeEnemyState>(), HALL);
            next.Depth = 2;
            Assert.IsTrue(_stateManager.EnterLevel(next, stats, null));
            Assert.AreEqual(9, Raid.GetItemCooldown(mantle));

            RoguelikeProfile loaded = JsonConvert.DeserializeObject<RoguelikeProfile>(saves.Json);
            Assert.AreEqual(9, loaded.Raid.GetItemCooldown(mantle));
        }

        [Test]
        public void RaidOlderThanItemSkillsIsLoaded()
        {
            JObject old = JObject.FromObject(new RoguelikeRaidState());
            Assert.IsTrue(old.Remove(nameof(RoguelikeRaidState.ItemCooldowns)));
            RoguelikeRaidState raid = old.ToObject<RoguelikeRaidState>();
            Assert.AreEqual(0, raid.GetItemCooldown("any"));
            RoguelikeTurnLogic.TickCooldowns(raid);
        }

        [Test]
        public void PotionsAndPerksDoNotMakeTheTurnsOfAnItemShorter()
        {
            Start("Warrior", CreateTarget(4));
            Hero.Perks.Add("Mastery");
            string mantle = Wear("FireMantle");
            string potion = Create("RareCooldownPotion");
            Use(mantle, 1);
            Assert.AreEqual(10, Raid.GetItemCooldown(mantle));
            Assert.IsFalse(_logic.CanDrink(potion));

            Raid.Cooldowns["StunningBlow"] = 5;
            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseItem, itemUid: potion));
            CollectionAssert.IsEmpty(Raid.Cooldowns);
            Assert.AreEqual(9, Raid.GetItemCooldown(mantle));
        }

        [Test]
        public void EnemyInReachOnlyOfTheItemIsATarget()
        {
            Start("Warrior", CreateTarget(4));
            Assert.IsFalse(_logic.TryGetTarget(out _));

            string mantle = Wear("FireMantle");
            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget target, 1));
            Assert.AreEqual(1, target.Id);
            Assert.IsFalse(target.CanAttack);
            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
            int magic = stats.Stats.Magic;
            Assert.AreEqual(magic, stats.FindSkill("FireBolt", mantle).AttackBonus);
            Assert.AreEqual(RoguelikeAttack.GetHitPercent(magic, _definitions.Enemies["Slime"].ArmorClass), target.HitPercent);
            Assert.AreEqual(1, _logic.FindChoices().Single().Id);

            // The enemy stays chosen while the item is not ready.
            Raid.ItemCooldowns[mantle] = 3;
            Assert.IsTrue(_logic.TryGetTarget(out _, 1));

            Assert.IsTrue(_logic.TryCreateActivation(mantle, 1, out RoguelikeHeroAction action));
            Assert.IsFalse(_logic.IsTargetLost(action));
            Raid.Enemies.Clear();
            Assert.IsTrue(_logic.IsTargetLost(action));
        }

        [Test]
        public void ArmorOfTheLeaperMovesTheHeroAndNeedsAPlace()
        {
            Start("Warrior");
            string armor = Wear("LeaperArmor");
            Raid.Hero.Facing = RoguelikeDirection.West;
            Assert.AreEqual(RoguelikeBlockReason.NoWay, Button(armor).Reason);

            Raid.Hero.Facing = RoguelikeDirection.East;
            Vector2Int cell = Raid.Hero.Cell.ToVector();
            Use(armor);
            Assert.AreEqual(cell + Vector2Int.right * 3, Raid.Hero.Cell.ToVector());
        }

        [Test]
        public void LostSkillLeavesTheItemWithoutAButton()
        {
            Start("Warrior");
            string mantle = Wear("FireMantle");
            _definitions.Items["FireMantle"].Activation.Skill = "Lost";
            Assert.IsFalse(_logic.GetActivations().Exists(info => info.ItemUid == mantle));
            Assert.IsFalse(_logic.TryCreateActivation(mantle, 0, out _));
        }

        [Test]
        public void DescriptionTellsAboutTheSkill()
        {
            RoguelikeItemDescriber describer = new RoguelikeItemDescriber(_definitions, RoguelikeTestLevels.CreateLocalization(_definitions));
            string text = describer.Describe("FireMantle");
            foreach (string part in new[] { "+2", "Огненная стрела", "поджигает", "d6", "4", "10" })
                StringAssert.Contains(part, text);

            StringAssert.Contains("7", describer.GetReason(RoguelikeBlockReason.Cooldown, 7));
        }

        [TestCase("FireMantle", "FireBolt", 0, "needs Cooldown of at least 1")]
        [TestCase("FireMantle", "Lost", 5, "skill 'Lost' of Activation does not exist")]
        [TestCase("FireMantle", null, 5, "skill '' of Activation does not exist")]
        [TestCase("Sword", "FireBolt", 5, "only a worn item without the Weapon and Potion blocks")]
        [TestCase("HealingPotion", "FireBolt", 5, "only a worn item without the Weapon and Potion blocks")]
        [TestCase("Arrow", "FireBolt", 5, "only a worn item without the Weapon and Potion blocks")]
        public void BrokenActivationIsReported(string itemId, string skillId, int cooldown, string part)
        {
            CollectionAssert.IsEmpty(FindIssues());
            _definitions.Items[itemId].Activation = new RoguelikeActivationDef
            {
                Kind = RoguelikeActivationKind.Skill, Skill = skillId, Cooldown = cooldown,
            };
            Assert.IsTrue(FindIssues().Exists(issue => issue.Contains("'" + itemId + "'") && issue.Contains(part)));
        }

        [Test]
        public void ExtraFieldsOfOtherKindsAreReported()
        {
            _definitions.Items["WoodenShield"].Activation.Cooldown = 3;
            _definitions.Items["Sword"].Activation.Skill = "FireBolt";
            _definitions.Items["FireMantle"].Activation.ArmorClass = 1;
            List<string> issues = FindIssues();
            Assert.AreEqual(2, issues.Count(issue => issue.Contains("only Activation Skill may have Skill and Cooldown")));
            Assert.IsTrue(issues.Exists(issue => issue.Contains("'FireMantle'") && issue.Contains("other kinds must not have it")));
        }

        private List<string> FindIssues()
        {
            List<string> issues = new List<string>();
            RoguelikeCharactersValidation.CheckCatalog(_definitions, issues);
            return issues;
        }

        // It lives long enough to be hit many times.
        private static RoguelikeEnemyState CreateTarget(int x)
        {
            RoguelikeEnemyState enemy = RoguelikeTestLevels.CreateEnemy(1, x, 2);
            enemy.Health = 1000;
            return enemy;
        }

        private void Start(string classId, params RoguelikeEnemyState[] enemies)
        {
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create(classId, "Human"));
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(Hero.Id, enemies.ToList(), HALL)));
            // Nobody dies in the long tests.
            Raid.Hero.Health = 1000;
        }

        private string Create(string itemId)
        {
            RoguelikeItemState item = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId };
            Hero.Items.Add(item);
            return item.Uid;
        }

        // Instead of what is on the body.
        private string Wear(string itemId)
        {
            Hero.Items.Remove(Hero.FindEquipped("Body"));
            return Hero.Equipment["Body"] = Create(itemId);
        }

        private RoguelikeActivationInfo Button(string uid, int targetId = 0)
        {
            return _logic.GetActivations(targetId).Single(info => info.ItemUid == uid);
        }

        private RoguelikeTurn Use(string uid, int targetId = 0)
        {
            Assert.IsTrue(_logic.TryCreateActivation(uid, targetId, out RoguelikeHeroAction action));
            RoguelikeTurn turn = Execute(action);
            Assert.AreEqual(RoguelikeHeroMoveKind.UseSkill, turn.Move.Kind);
            return turn;
        }

        private RoguelikeTurn Execute(RoguelikeHeroAction action)
        {
            Assert.IsTrue(_logic.TryExecute(action, out RoguelikeTurn turn));
            return turn;
        }
    }
}
