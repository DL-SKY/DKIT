using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Skills on the hero, skills with a blast, healing skills, bonuses to attack rolls and gifts of races.
    /// </summary>
    public sealed class RoguelikeNewContentTests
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
        public void SelfSkillNeedsNoTargetAndLastsAllItsTurns()
        {
            Start("Bard");
            RoguelikeTurn turn = Use("Inspire");
            Assert.IsTrue(turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroStatusApplied && turnEvent.StatusId == "Inspired"));
            Assert.AreEqual(1, Raid.TurnCount);
            Assert.AreEqual(0, Raid.MissCount);
            Assert.AreEqual(10, Raid.GetCooldown("Inspire"));

            int turns = 0;
            while (Raid.Hero.Statuses.Count > 0)
            {
                turns++;
                Execute(RoguelikeHeroCommand.Wait);
            }

            Assert.AreEqual(_definitions.Statuses["Inspired"].Turns, turns);
        }

        [Test]
        public void RenewedStatusLastsAllItsTurnsAgain()
        {
            Start("Druid");
            Use("Barkskin");
            Execute(RoguelikeHeroCommand.Wait);
            Execute(RoguelikeHeroCommand.Wait);
            Raid.Cooldowns.Clear();
            Use("Barkskin");
            Assert.AreEqual(_definitions.Statuses["Barkskin"].Turns, Raid.Hero.Statuses.Single().TurnsLeft);
        }

        [Test]
        public void SkillOfAWornItemHealsAndHasItsOwnCooldown()
        {
            Start("Cleric");
            RoguelikeItemState armor = Hero.FindEquipped("Body");
            armor.ItemId = "HolyVestment";
            Raid.Hero.Health = 2;
            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 0, "Heal", armor.Uid));
            Assert.Greater(Raid.Hero.Health, 2);
            Assert.AreEqual(0, Raid.GetCooldown("Heal"));
            Assert.AreEqual(25, Raid.GetItemCooldown(armor.Uid));
        }

        [Test]
        public void PerkThatLowersHealthCutsWhatIsAboveTheNewMaximum()
        {
            Start("Hexer");
            int health = _definitions.Classes["Hexer"].MaxHealth;
            Raid.Hero.Health = health;
            Hero.Rewards.Add(new RoguelikeRewardState { Level = 2, Kind = RoguelikeRewardKind.PerkChoice, Options = new List<string> { "DarkPact" } });
            Assert.IsTrue(_logic.TryChooseReward("DarkPact"));
            Assert.AreEqual(health - 4, Raid.Hero.Health);
        }

        [Test]
        public void HealingStopsAtItsLimitAndIsNotWasted()
        {
            _definitions.Classes["Cleric"].MaxHealth = 26;
            _definitions.Skills["Heal"].HealLimit = 50;
            Start("Cleric");
            Raid.Hero.Health = 13;
            Assert.AreEqual(RoguelikeBlockReason.Healthy, Skill("Heal").Reason);
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 0, "Heal")).Move.Kind);

            Raid.Hero.Health = 11;
            Use("Heal");
            // A half of 26.
            Assert.AreEqual(13, Raid.Hero.Health);
        }

        [Test]
        public void DrainHealsOnlyAfterAHit()
        {
            Start("Hexer", CreateTarget(1, 3, 2));
            Raid.Hero.Health = 5;
            Raid.MissCount = _definitions.Rules.MissesBeforeSureHit;
            Assert.IsTrue(Use("LifeDrain", 1).Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroHealed));

            _definitions.Enemies["Slime"].ArmorClass = 1000;
            _definitions.Enemies["Slime"].Damage = "1";
            for (int i = 0; i < 40; i++)
            {
                Raid.Cooldowns.Clear();
                Raid.Hero.Health = 5;
                Raid.MissCount = 0;
                RoguelikeTurn turn = Use("LifeDrain", 1);
                Assert.AreEqual(
                    turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged),
                    turn.Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroHealed));
            }
        }

        [Test]
        public void BurstHitsTheChosenEnemyAndItsNeighbours()
        {
            Start("Druid", CreateTarget(1, 2, 1), CreateTarget(2, 4, 2), CreateTarget(3, 4, 1), CreateTarget(4, 5, 2), CreateTarget(5, 5, 3));
            Hero.Skills.Add("Entangle");
            RoguelikeTurn turn = Use("Entangle", 2);
            CollectionAssert.AreEquivalent(
                new[] { 2, 3, 4 },
                turn.Events.Where(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged).Select(turnEvent => turnEvent.EnemyId));
        }

        [Test]
        public void BurstDoesNotReplaceAChosenEnemyThatIsFar()
        {
            Start("Alchemist", CreateTarget(1, 4, 2), CreateTarget(2, 5, 2));
            // It is beside a target, but it cannot be the target.
            Assert.AreEqual(RoguelikeBlockReason.TargetFar, _logic.GetSkills(2).Find(skill => skill.Id == "FireBomb").Reason);
            Assert.IsTrue(_logic.IsTargetLost(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 2, "FireBomb")));
            Assert.IsFalse(_logic.IsTargetLost(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 1, "FireBomb")));
        }

        [Test]
        public void BombsSpendGunpowderAndItIsNotPickedUp()
        {
            Start("Alchemist", CreateTarget(1, 4, 2));
            // The perk helps arrows, but not what burns.
            _definitions.Perks["Thrift"].AmmoLeftChance = 100;
            Hero.Perks.Add("Thrift");
            int count = Hero.CountItems("Gunpowder");
            Execute(RoguelikeHeroCommand.Attack);
            Assert.AreEqual(count - 1, Hero.CountItems("Gunpowder"));

            Use("FireBomb");
            Assert.AreEqual(count - 1 - _definitions.Skills["FireBomb"].AmmoPerShot, Hero.CountItems("Gunpowder"));
            Assert.IsEmpty(Raid.FloorItems);
        }

        [Test]
        public void BombSkillAsksForAllItsGunpowder()
        {
            Start("Alchemist", CreateTarget(1, 4, 2));
            RoguelikeItemState powder = Hero.Items.Find(item => item.ItemId == "Gunpowder");
            powder.Count = _definitions.Skills["FireBomb"].AmmoPerShot;
            Assert.AreEqual(RoguelikeBlockReason.None, Skill("FireBomb").Reason);

            powder.Count = 1;
            Assert.AreEqual(RoguelikeBlockReason.NoAmmo, Skill("FireBomb").Reason);
            Assert.AreEqual(RoguelikeBlockReason.None, _logic.GetActivations().Single().Reason);

            Hero.Items.Remove(powder);
            Assert.AreEqual(RoguelikeBlockReason.NoAmmo, Skill("FireBomb").Reason);
            Assert.AreEqual(RoguelikeBlockReason.NoAmmo, _logic.GetActivations().Single().Reason);

            RoguelikeEquipmentRules.TakeOff(Hero, Hero.Items.Find(item => item.ItemId == "Bombs").Uid);
            Assert.AreEqual(RoguelikeBlockReason.WrongWeapon, Skill("FireBomb").Reason);
        }

        [Test]
        public void WandIsForEveryClassAndSpendsShardsWithMagic()
        {
            Start("Warrior", CreateTarget(1, 4, 2));
            RoguelikeEquipmentRules.TakeOff(Hero, Hero.Equipment["LeftHand"]);
            RoguelikeItemState wand = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = "Wand", Count = 1 };
            Hero.Items.Add(wand);
            Hero.Equipment["LeftHand"] = wand.Uid;
            Assert.AreEqual(RoguelikeBlockReason.NoAmmo, FindWand().Reason);

            RoguelikeItemState shards = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = "Shard", Count = 2 };
            Hero.Items.Add(shards);
            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
            Assert.AreEqual(stats.Stats.Magic, stats.FindWeapon(wand.Uid).AttackBonus);
            Assert.IsTrue(FindWand().CanUse);

            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, 1, itemUid: wand.Uid));
            Assert.AreEqual(1, shards.Count);
            Assert.IsEmpty(Raid.FloorItems);

            RoguelikeActivationInfo FindWand()
            {
                return _logic.GetActivations(1).Find(info => info.ItemUid == wand.Uid);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StaffWornInOneHandTakesBothOrGoesToTheBackpack(bool hasDagger)
        {
            Start("Pyromancer");
            string staff = Hero.Equipment["RightHand"];
            Assert.AreEqual(staff, Hero.Equipment["LeftHand"]);
            Hero.Equipment.Remove("LeftHand");
            if (hasDagger)
            {
                RoguelikeItemState dagger = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = "Dagger", Count = 1 };
                Hero.Items.Add(dagger);
                Hero.Equipment["LeftHand"] = dagger.Uid;
            }

            _stateManager.TakeOffLostItems(new RoguelikeEquipmentRules(_definitions, new RoguelikeCharacterCalculator(_definitions)));
            Assert.IsNotNull(Hero.FindItem(staff));
            Assert.AreEqual(!hasDagger, Hero.IsEquipped(staff));
            Assert.IsTrue(Hero.Equipment.ContainsKey("LeftHand"));
            Assert.AreEqual(hasDagger ? 0 : 2, Hero.Equipment.Values.Count(uid => uid == staff));
        }

        [Test]
        public void OldProfileGetsTheNewIdOfTheClassAndKeepsTheWornStaff()
        {
            RoguelikeCharacterFactory factory = new RoguelikeCharacterFactory(_definitions);
            RoguelikeProfile old = new RoguelikeProfile { PlayerId = "old", Candidates = new List<RoguelikeCharacterState>() };
            old.Characters.Add(factory.Create("Pyromancer", "Human"));
            old.Characters.Add(factory.Create("Warrior", "Human"));
            old.Candidates.Add(factory.Create("Pyromancer", "Human"));
            old.Reports.Add(new RoguelikeRaidReport { ClassId = "Pyromancer" });
            int wornCount = old.Characters[0].Equipment.Count;
            RoguelikeMemorySaveManager saves = new RoguelikeMemorySaveManager
            {
                Json = JsonConvert.SerializeObject(old).Replace("\"Pyromancer\"", "\"Mage\""),
            };
            StringAssert.Contains("\"Mage\"", saves.Json);

            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(saves);
            _stateManager.Load();
            _stateManager.TakeOffLostItems(new RoguelikeEquipmentRules(_definitions, new RoguelikeCharacterCalculator(_definitions)));

            Assert.AreEqual("Pyromancer", Hero.ClassId);
            Assert.AreEqual(wornCount, Hero.Equipment.Count);
            Assert.AreEqual("Warrior", _stateManager.State.Characters[1].ClassId);
            Assert.AreEqual("Pyromancer", _stateManager.State.Candidates.Single().ClassId);
            Assert.AreEqual("Pyromancer", _stateManager.State.Reports.Single().ClassId);
            StringAssert.DoesNotContain("\"Mage\"", saves.Json);
        }

        [TestCase("Pyromancer", 5, "Leap", "Teleport")]
        [TestCase("Cleric", 5, "Judgement", "Judgement,Teleport")]
        [TestCase("Runeblade", 5, "FrostWave", "FrostWave,Teleport")]
        [TestCase("Cleric", 4, null, "")]
        [TestCase("Warrior", 5, "Whirlwind", "Whirlwind")]
        public void OldProfileGetsTheSkillsOfItsLevels(string classId, int level, string oldSkill, string expected)
        {
            Start(classId);
            Hero.Level = level;
            Hero.Skills = oldSkill == null ? new List<string>() : new List<string> { oldSkill };
            if (oldSkill != null)
                Raid.Cooldowns[oldSkill] = 7;

            _stateManager.CompleteSkills(_definitions);
            _stateManager.CompleteSkills(_definitions);
            Assert.AreEqual(expected, string.Join(",", Hero.Skills));
            if (oldSkill != null)
                Assert.AreEqual(7, Raid.GetCooldown(oldSkill == "Leap" ? "Teleport" : oldSkill));
        }

        [TestCase("Pyromancer", true)]
        [TestCase("Cleric", true)]
        [TestCase("Runeblade", true)]
        [TestCase("Bard", false)]
        [TestCase("Druid", false)]
        [TestCase("Hexer", false)]
        public void TeleportComesWithTheFifthLevel(string classId, bool isGiven)
        {
            List<RoguelikeClassLevelDef> levels = _definitions.Classes[classId].Levels;
            Assert.AreEqual(isGiven, levels[3].GetSkills().Contains("Teleport"));
            Assert.AreEqual(isGiven ? 1 : 0, levels.SelectMany(item => item.GetSkills()).Count(id => id == "Teleport"));
        }

        [Test]
        public void ProfileWithoutReportsIsLoaded()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(new RoguelikeMemorySaveManager { Json = "{\"PlayerId\":\"old\",\"Reports\":null}" });
            _stateManager.Load();
            Assert.IsTrue(_stateManager.IsReady);
        }

        [Test]
        public void AttackBonusOfAStatusChangesTheChance()
        {
            Start("Warrior", CreateTarget(1, 2, 2));
            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget before));
            Raid.Hero.Statuses.Add(new RoguelikeStatusState { StatusId = "Inspired", TurnsLeft = 5 });
            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget after));
            Assert.Greater(after.HitPercent, before.HitPercent);
        }

        [Test]
        public void WeakenedEnemyMissesMore()
        {
            Assert.Less(CountEnemyHits("Weakened"), CountEnemyHits(null));
        }

        [Test]
        public void PotionWithAStatusIsNotDrunkTwice()
        {
            Start("Warrior");
            RoguelikeItemState potion = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = "BarkPotion", Count = 2 };
            Hero.Items.Add(potion);
            Assert.IsTrue(_logic.CanDrink(potion.Uid));
            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseItem, itemUid: potion.Uid));
            Assert.AreEqual("Barkskin", Raid.Hero.Statuses.Single().StatusId);
            Assert.AreEqual(1, potion.Count);
            Assert.IsFalse(_logic.CanDrink(potion.Uid));
        }

        [Test]
        public void RaceGivesItsPerkAndSkill()
        {
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeCharacterFactory factory = new RoguelikeCharacterFactory(_definitions);
            RoguelikeCharacterStats human = calculator.Calculate(factory.Create("Warrior", "Human"));
            RoguelikeCharacterState character = factory.Create("Warrior", "Dragonborn");
            RoguelikeCharacterStats dragon = calculator.Calculate(character);
            Assert.AreEqual(human.MaxHealth + 3, dragon.MaxHealth);
            Assert.IsNotNull(dragon.FindSkill("DragonBreath"));
            Assert.AreEqual("DragonBlood", dragon.Perks.Single().Id);
            // It belongs to the race, so nothing is saved.
            CollectionAssert.IsEmpty(character.Perks);
            CollectionAssert.IsEmpty(character.Skills);

            RoguelikeCharacterStats tengu = calculator.Calculate(factory.Create("Warrior", "Tengu"));
            Assert.AreEqual(human.CritChance + 5, tengu.CritChance);
            Assert.AreEqual(human.MaxHealth - 2, tengu.MaxHealth);
        }

        [Test]
        public void TenguLosesHealthForEachLevel()
        {
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeCharacterFactory factory = new RoguelikeCharacterFactory(_definitions);
            RoguelikeCharacterState human = factory.Create("Warrior", "Human");
            RoguelikeCharacterState tengu = factory.Create("Warrior", "Tengu");
            human.Level = 3;
            tengu.Level = 3;

            Assert.AreEqual(calculator.Calculate(human).MaxHealth - 6, calculator.Calculate(tengu).MaxHealth);
        }

        [Test]
        public void EveryClassOfEveryRaceIsReadyForARaid()
        {
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeCharacterFactory factory = new RoguelikeCharacterFactory(_definitions);
            foreach (string classId in _definitions.Classes.Keys)
            {
                foreach (string raceId in _definitions.Races.Keys)
                {
                    RoguelikeCharacterStats stats = calculator.Calculate(factory.Create(classId, raceId));
                    Assert.Greater(stats.MaxHealth, 10, classId + " " + raceId);
                    Assert.IsNotNull(stats.Weapons[0].ItemUid, classId + " " + raceId);
                    Assert.IsTrue(stats.Skills.TrueForAll(skill => skill.IsWeaponRight), classId + " " + raceId);
                    Assert.LessOrEqual(stats.BackpackUsed, stats.BackpackSize, classId + " " + raceId);
                }
            }
        }

        [Test]
        public void DwarfIsArmoredButSlow()
        {
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeCharacterFactory factory = new RoguelikeCharacterFactory(_definitions);
            RoguelikeCharacterStats human = calculator.Calculate(factory.Create("Warrior", "Human"));
            RoguelikeCharacterStats dwarf = calculator.Calculate(factory.Create("Warrior", "Dwarf"));
            // The perk gives 2, one is lost with the dexterity.
            Assert.AreEqual(human.ArmorClass + 1, dwarf.ArmorClass);
            Assert.AreEqual(human.MaxHealth + 2, dwarf.MaxHealth);
            Assert.AreEqual(human.Stats.Dexterity - 1, dwarf.Stats.Dexterity);
        }

        [Test]
        public void MistakesInNewFieldsAreReported()
        {
            _definitions.Skills["Inspire"].SelfStatus = "Lost";
            _definitions.Skills["Heal"].HealLimit = 0;
            _definitions.Skills["Barkskin"].Status = "Poison";
            _definitions.Skills["RuneShield"].SelfStatus = null;
            _definitions.Skills["HolyLight"].AmmoPerShot = 1;
            _definitions.Skills["RuneStrike"].AmmoPerShot = 1;
            List<string> issues = new List<string>();
            RoguelikeSkillsValidation.CheckCatalog(_definitions, issues);
            Assert.AreEqual(7, issues.Count, string.Join("\n", issues));

            _definitions.Items["AimPotion"].Potion.Status = "Lost";
            _definitions.Items["Bombs"].AmmoLeftChance = 10;
            _definitions.Races["Elf"].Perks.Add("Lost");
            _definitions.Races["Orc"].Skills.Add("Lost");
            issues.Clear();
            RoguelikeCharactersValidation.CheckCatalog(_definitions, issues);
            Assert.AreEqual(4, issues.Count, string.Join("\n", issues));

            _definitions.Perks["KeenEye"].CritChance = 101;
            issues.Clear();
            RoguelikeProgressValidation.CheckCatalog(_definitions, issues);
            StringAssert.Contains("CritChance", issues.Single());
        }

        private int CountEnemyHits(string statusId)
        {
            SetUp();
            Start("Warrior", CreateTarget(1, 2, 2, RoguelikeEnemyMood.Chasing));
            int count = 0;
            for (int i = 0; i < 200; i++)
            {
                Raid.Hero.Health = 1000;
                Raid.Enemies[0].Statuses.Clear();
                if (statusId != null)
                    Raid.Enemies[0].Statuses.Add(new RoguelikeStatusState { StatusId = statusId, TurnsLeft = 5 });

                if (Execute(RoguelikeHeroCommand.Wait).Events.Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged))
                    count++;
            }

            return count;
        }

        // It lives long enough to be hit many times.
        private static RoguelikeEnemyState CreateTarget(int id, int x, int y, RoguelikeEnemyMood mood = RoguelikeEnemyMood.Asleep)
        {
            RoguelikeEnemyState enemy = RoguelikeTestLevels.CreateEnemy(id, x, y, mood);
            enemy.Health = 1000;
            return enemy;
        }

        private void Start(string classId, params RoguelikeEnemyState[] enemies)
        {
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create(classId, "Human"));
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(Hero.Id, enemies.ToList(), HALL)));
        }

        private RoguelikeSkillInfo Skill(string id)
        {
            return _logic.GetSkills().Find(skill => skill.Id == id);
        }

        private RoguelikeTurn Use(string skillId, int targetId = 0)
        {
            RoguelikeTurn turn = Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, targetId, skillId));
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
