using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// A paired weapon also strikes with every other worn paired weapon.
    /// </summary>
    public sealed class RoguelikePairedWeaponTests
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
        private RoguelikeEnemyState Enemy => Raid.Enemies[0];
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
        public void TwoPairedDaggersStrikeTwice()
        {
            StartWarrior();
            WearPair("Dagger", "Dagger");
            ReadySureHits();

            Assert.AreEqual(2, CountHeroStrikes(AttackFirst()));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DaggerAndRapierStrikeWithBoth(bool startsWithDagger)
        {
            StartWarrior();
            if (startsWithDagger)
                WearPair("Dagger", "Rapier");
            else
                WearPair("Rapier", "Dagger");

            ReadySureHits();
            Assert.AreEqual(2, CountHeroStrikes(AttackFirst()));
        }

        [Test]
        public void PairedDaggerDoesNotTakeAnOrdinarySword()
        {
            StartWarrior();
            string sword = WearPair("Sword", "Dagger");
            ReadySureHits();

            Assert.AreEqual(1, CountHeroStrikes(Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, 1, itemUid: sword))));
            Enemy.Health = 1000;
            Raid.MissCount = _definitions.Rules.MissesBeforeSureHit;
            string dagger = Hero.Equipment["LeftHand"];
            Assert.AreEqual(1, CountHeroStrikes(Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, 1, itemUid: dagger))));
        }

        [Test]
        public void OnePairedWeaponWithoutAnotherStrikesOnce()
        {
            StartWarrior();
            Clear();
            Wear("Dagger", "RightHand");
            ReadySureHits();

            Assert.AreEqual(1, CountHeroStrikes(AttackFirst()));
        }

        [Test]
        public void SecondStrikeTakesThePenaltyFromRules()
        {
            StartWarrior();
            WearPair("Dagger", "Dagger");
            Enemy.Health = 1000;
            CollectionAssert.AreEqual(new[] { 0, 4, 6, 8 }, _definitions.Rules.PairedHitPenalties);
            Assert.AreEqual(0, _definitions.Rules.GetPairedHitPenalty(0));
            Assert.AreEqual(4, _definitions.Rules.GetPairedHitPenalty(1));
            Assert.AreEqual(6, _definitions.Rules.GetPairedHitPenalty(2));
            Assert.AreEqual(8, _definitions.Rules.GetPairedHitPenalty(3));
            Assert.AreEqual(8, _definitions.Rules.GetPairedHitPenalty(4));

            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
            int statusBonus = new RoguelikeStatusLogic(_definitions).GetAttackBonus(Raid.Hero);
            int armorClass = _definitions.Enemies[Enemy.EnemyId].ArmorClass;
            int firstBonus = stats.Weapons[0].AttackBonus + statusBonus;
            int secondBonus = stats.Weapons[1].AttackBonus + statusBonus;
            int penalty = _definitions.Rules.GetPairedHitPenalty(1);
            Raid.RandomState = FindStateWhereTheSecondHitChanges(stats, firstBonus, secondBonus, penalty, armorClass);

            bool[] withPenalty = ReplayPairedHits(Raid.RandomState, stats, firstBonus, secondBonus - penalty, armorClass);
            bool[] withoutPenalty = ReplayPairedHits(Raid.RandomState, stats, firstBonus, secondBonus, armorClass);
            Assert.AreNotEqual(withPenalty[1], withoutPenalty[1]);
            CollectionAssert.AreEqual(withPenalty, StrikeHits(AttackFirst()));
        }

        [Test]
        public void DeadTargetTakesNoSecondStrike()
        {
            StartWarrior();
            WearPair("Dagger", "Dagger");
            ReadySureHits();
            Enemy.Health = 1;

            RoguelikeTurn turn = AttackFirst();
            Assert.AreEqual(1, turn.Events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged));
            CollectionAssert.IsEmpty(Raid.Enemies);
        }

        [Test]
        public void SecondWeaponThatDoesNotReachDoesNotStrike()
        {
            StartWarrior();
            WearPair("Dagger", "Rapier");
            _definitions.Items["Dagger"].Weapon.Range = 2;
            Enemy.Cell = new RoguelikeCellState { X = 3, Y = 2 };
            ReadySureHits();

            Assert.AreEqual(1, CountHeroStrikes(AttackFirst()));
        }

        [Test]
        public void TwoPairedShotsSpendTwoPiecesOfAmmo()
        {
            StartWarrior();
            Clear();
            _definitions.Items["Wand"].Weapon.Paired = true;
            Wear("Wand", "RightHand");
            Wear("Wand", "LeftHand");
            Hero.Items.Add(Create("Shard", 2));
            Enemy.Cell = new RoguelikeCellState { X = 3, Y = 2 };
            ReadySureHits();

            RoguelikeTurn turn = AttackFirst();
            Assert.AreEqual(2, turn.Events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroShot));
            Assert.AreEqual(0, Hero.CountItems("Shard"));
        }

        [Test]
        public void SecondPairedShotIsSkippedWhenAmmoRunsOut()
        {
            StartWarrior();
            Clear();
            _definitions.Items["Wand"].Weapon.Paired = true;
            Wear("Wand", "RightHand");
            Wear("Wand", "LeftHand");
            Hero.Items.Add(Create("Shard", 1));
            Enemy.Cell = new RoguelikeCellState { X = 3, Y = 2 };
            ReadySureHits();

            RoguelikeTurn turn = AttackFirst();
            Assert.AreEqual(1, turn.Events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroShot));
            Assert.AreEqual(0, Hero.CountItems("Shard"));
        }

        [Test]
        public void MissOfTheWholeActionCountsOnceAndAnyHitResetsIt()
        {
            StartWarrior();
            WearPair("Dagger", "Dagger");
            Enemy.Health = 1000;
            _definitions.Enemies["Slime"].ArmorClass = 1000;
            Raid.MissCount = 0;

            RoguelikeTurn missed = AttackFirst();
            Assert.AreEqual(2, missed.Events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroMissed));
            Assert.AreEqual(1, Raid.MissCount);

            Raid.MissCount = 2;
            Assert.AreEqual(2, CountHeroStrikes(AttackFirst()));
            Assert.AreEqual(0, Raid.MissCount);
        }

        [Test]
        public void HitOfEitherPairedStrikeResetsTheMissCount()
        {
            StartWarrior();
            WearPair("Dagger", "Dagger");
            Enemy.Health = 1000;
            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
            int statusBonus = new RoguelikeStatusLogic(_definitions).GetAttackBonus(Raid.Hero);
            int armorClass = _definitions.Enemies[Enemy.EnemyId].ArmorClass;
            int firstBonus = stats.Weapons[0].AttackBonus + statusBonus;
            int secondBonus = stats.Weapons[1].AttackBonus + statusBonus - _definitions.Rules.GetPairedHitPenalty(1);
            Raid.RandomState = FindStateWhereOnlyTheSecondHits(stats, firstBonus, secondBonus, armorClass);
            Raid.MissCount = 1;

            CollectionAssert.AreEqual(new[] { false, true }, StrikeHits(AttackFirst()));
            Assert.AreEqual(0, Raid.MissCount);
        }

        [Test]
        public void FlurryAndPoisonBladeDoNotStartThePair()
        {
            Start("Rogue");
            Clear();
            Wear("Rapier", "RightHand");
            Wear("Dagger", "LeftHand");
            Hero.Skills.Add("Flurry");
            ReadySureHits();

            Assert.AreEqual(3, CountHeroStrikes(Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 1, "Flurry"))));
            Enemy.Health = 1000;
            Raid.MissCount = 2;
            Assert.AreEqual(1, CountHeroStrikes(Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 1, "PoisonBlade"))));
        }

        [Test]
        public void StepForwardWithTheFirstPairedWeaponStartsTheChain()
        {
            StartWarrior();
            WearPair("Dagger", "Rapier");
            ReadySureHits();

            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.StepForward);
            Assert.AreEqual(RoguelikeHeroMoveKind.Attack, turn.Move.Kind);
            Assert.AreEqual(Hero.Equipment["RightHand"], turn.WeaponUid);
            Assert.AreEqual(2, CountHeroStrikes(turn));
        }

        [Test]
        public void StepForwardWithAnOrdinaryFirstWeaponDoesNotStartThePair()
        {
            StartWarrior();
            WearPair("Sword", "Dagger");
            ReadySureHits();

            RoguelikeTurn turn = Execute(RoguelikeHeroCommand.StepForward);
            Assert.AreEqual(RoguelikeHeroMoveKind.Attack, turn.Move.Kind);
            Assert.AreEqual(Hero.Equipment["RightHand"], turn.WeaponUid);
            Assert.AreEqual(1, CountHeroStrikes(turn));
        }

        [Test]
        public void LeftPairedWeaponStartsTheChain()
        {
            StartWarrior();
            WearPair("Dagger", "Rapier");
            ReadySureHits();
            _definitions.Rules.MinCritChance = 0;
            _definitions.Rules.MaxCritChance = 0;
            _definitions.Items["Rapier"].Weapon.Damage = "20";
            _definitions.Items["Dagger"].Weapon.Damage = "1";

            string left = Hero.Equipment["LeftHand"];
            RoguelikeTurn turn = Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, 1, itemUid: left));
            Assert.AreEqual(left, turn.WeaponUid);
            CollectionAssert.AreEqual(
                new[] { 20, 1 },
                turn.Events
                    .Where(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged)
                    .Select(turnEvent => turnEvent.Damage));
        }

        [Test]
        public void TargetPlateShowsOnlyTheFirstAttackChance()
        {
            StartWarrior();
            WearPair("Dagger", "Dagger");
            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget target));

            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
            int expected = RoguelikeAttack.GetHitPercent(
                stats.Weapons[0].AttackBonus, _definitions.Enemies["Slime"].ArmorClass);
            Assert.AreEqual(expected, target.HitPercent);
            Assert.AreNotEqual(
                RoguelikeAttack.GetHitPercent(
                    stats.Weapons[0].AttackBonus - _definitions.Rules.GetPairedHitPenalty(1),
                    _definitions.Enemies["Slime"].ArmorClass),
                target.HitPercent);
        }

        [Test]
        public void DefinitionsAcceptPairedOnlyOnAWeapon()
        {
            Assert.IsTrue(_definitions.Items["Dagger"].Weapon.Paired);
            Assert.IsTrue(_definitions.Items["Rapier"].Weapon.Paired);
            Assert.IsFalse(_definitions.Items["Sword"].Weapon.Paired);
            Assert.IsFalse(_definitions.Rules.Unarmed.Paired);
            CollectionAssert.IsEmpty(RoguelikeDefinitionsValidation.Test());

            RoguelikeLocalization localization = RoguelikeTestLevels.CreateLocalization(_definitions);
            RoguelikeItemDescriber describer = new RoguelikeItemDescriber(_definitions, localization);
            StringAssert.Contains(localization.Get(RoguelikeTextKeys.ITEM_PAIRED), describer.Describe("Dagger"));
            StringAssert.DoesNotContain(localization.Get(RoguelikeTextKeys.ITEM_PAIRED), describer.Describe("Sword"));

            _definitions.Rules.Unarmed.Paired = true;
            List<string> issues = new List<string>();
            RoguelikeDefinitionsValidation.CheckRules(_definitions.Rules, issues);
            StringAssert.Contains("Unarmed must not be paired", issues.Single());
        }

        [Test]
        public void OrdinaryWeaponStillStrikesOnce()
        {
            StartWarrior();
            ReadySureHits();

            Assert.AreEqual(1, CountHeroStrikes(Execute(RoguelikeHeroCommand.Attack)));
        }

        private void StartWarrior()
        {
            Start("Warrior");
        }

        private void Start(string classId)
        {
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create(classId, "Human"));
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(
                Hero.Id, new List<RoguelikeEnemyState> { RoguelikeTestLevels.CreateEnemy(1, 2, 2) }, HALL)));
        }

        private void ReadySureHits()
        {
            Enemy.Health = 1000;
            Raid.MissCount = _definitions.Rules.MissesBeforeSureHit;
        }

        private string WearPair(string rightId, string leftId)
        {
            Clear();
            string right = Wear(rightId, "RightHand");
            Wear(leftId, "LeftHand");
            return right;
        }

        private void Clear()
        {
            Hero.Items.Clear();
            Hero.Equipment.Clear();
        }

        private string Wear(string itemId, string slotId)
        {
            RoguelikeItemState item = Create(itemId);
            Hero.Items.Add(item);
            Hero.Equipment[slotId] = item.Uid;
            return item.Uid;
        }

        private static RoguelikeItemState Create(string itemId, int count = 1)
        {
            return new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = count };
        }

        private RoguelikeTurn AttackFirst()
        {
            return Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, 1, itemUid: Hero.Equipment["RightHand"]));
        }

        private RoguelikeTurn Execute(RoguelikeHeroAction action)
        {
            Assert.IsTrue(_logic.TryExecute(action, out RoguelikeTurn turn));
            return turn;
        }

        private static int CountHeroStrikes(RoguelikeTurn turn)
        {
            return StrikeHits(turn).Count;
        }

        private static List<bool> StrikeHits(RoguelikeTurn turn)
        {
            return turn.Events
                .Where(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroMissed
                    || turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged)
                .Select(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDamaged)
                .ToList();
        }

        private long FindStateWhereTheSecondHitChanges(
            RoguelikeCharacterStats stats, int firstBonus, int secondBonus, int penalty, int armorClass)
        {
            for (int i = 0; i < 400; i++)
            {
                long state = Raid.RandomState + i;
                bool[] withPenalty = ReplayPairedHits(state, stats, firstBonus, secondBonus - penalty, armorClass);
                bool[] withoutPenalty = ReplayPairedHits(state, stats, firstBonus, secondBonus, armorClass);
                if (withPenalty.Length == 2 && withPenalty[1] != withoutPenalty[1])
                    return state;
            }

            Assert.Fail("No random state makes the paired penalty change the second hit.");
            return Raid.RandomState;
        }

        private long FindStateWhereOnlyTheSecondHits(
            RoguelikeCharacterStats stats, int firstBonus, int secondBonus, int armorClass)
        {
            for (int i = 0; i < 400; i++)
            {
                long state = Raid.RandomState + i;
                bool[] hits = ReplayPairedHits(state, stats, firstBonus, secondBonus, armorClass);
                if (hits.Length == 2 && !hits[0] && hits[1])
                    return state;
            }

            Assert.Fail("No random state makes the first paired strike miss and the second hit.");
            return Raid.RandomState;
        }

        private static bool[] ReplayPairedHits(
            long state, RoguelikeCharacterStats stats, int firstBonus, int secondBonus, int armorClass)
        {
            RoguelikeRandom random = RoguelikeRandom.FromState(state);
            bool firstHit = RoguelikeAttack.Roll(
                random, firstBonus, armorClass, stats.Weapons[0].Damage, stats.CritChance, false).IsHit;
            bool secondHit = RoguelikeAttack.Roll(
                random, secondBonus, armorClass, stats.Weapons[1].Damage, stats.CritChance, false).IsHit;
            return new[] { firstHit, secondHit };
        }
    }
}
