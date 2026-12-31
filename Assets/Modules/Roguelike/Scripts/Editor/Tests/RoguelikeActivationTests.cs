using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Buttons of worn items: weapons, a shield.
    /// </summary>
    public sealed class RoguelikeActivationTests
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
        public void WornItemsWithActivationHaveButtonsInTheOrderOfSlots()
        {
            Start("Warrior");
            Clear();
            Wear("LeatherArmor", "Body");
            Wear("WoodenShield", "LeftHand");
            Wear("Sword", "RightHand");
            Hero.Items.Add(Create("HealingPotion", 3));
            Hero.Items.Add(Create("Dagger"));

            List<RoguelikeActivationInfo> buttons = _logic.GetActivations();
            CollectionAssert.AreEqual(new[] { "Sword", "WoodenShield" }, buttons.Select(info => info.ItemId));
            Assert.AreEqual(RoguelikeBlockReason.NoTarget, buttons[0].Reason);
            Assert.IsNull(buttons[0].Count);
            Assert.IsTrue(buttons[1].CanUse);
        }

        [Test]
        public void TwoHandedWeaponHasOneButtonThatCountsArrows()
        {
            Start("Warrior");
            Clear();
            RoguelikeItemState bow = Create("Bow");
            Hero.Items.Add(bow);
            new RoguelikeEquipmentRules(_definitions, new RoguelikeCharacterCalculator(_definitions)).Put(Hero, bow.Uid, new List<string> { "RightHand", "LeftHand" });
            Assert.AreEqual(RoguelikeBlockReason.NoAmmo, _logic.GetActivations().Single().Reason);

            string arrows = _definitions.Items["Bow"].Weapon.Ammo;
            Hero.Items.Add(Create(arrows, 7));
            Hero.Items.Add(Create(arrows, 2));
            Assert.AreEqual(9, _logic.GetActivations().Single().Count);
            Assert.AreEqual(RoguelikeBlockReason.NoTarget, _logic.GetActivations().Single().Reason);
        }

        [Test]
        public void WeaponSpendsAsMuchAmmoPerShotAsItsDefinitionSays()
        {
            Start("Ranger", RoguelikeTestLevels.CreateEnemy(1, 4, 2));
            Clear();
            Raid.Enemies[0].Health = 1000;
            _definitions.Items["Arrow"].AmmoLeftChance = 100;
            RoguelikeWeaponDef weapon = _definitions.Items["Bow"].Weapon;
            weapon.AmmoPerShot = 3;
            string bow = Wear("Bow", "RightHand");
            Hero.Equipment["LeftHand"] = bow;
            // One shot takes from both stacks.
            Hero.Items.Add(Create(weapon.Ammo, 2));
            Hero.Items.Add(Create(weapon.Ammo, 3));

            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, 1, itemUid: bow));
            Assert.AreEqual(2, Hero.CountItems(weapon.Ammo));
            Assert.AreEqual(3, Raid.FloorItems.Single().Item.Count);
            Assert.AreEqual(RoguelikeBlockReason.NoAmmo, _logic.GetActivations().Single().Reason);
        }

        [Test]
        public void SkillStopsWhenAmmoIsNotEnoughForTheNextShot()
        {
            Start("Ranger", RoguelikeTestLevels.CreateEnemy(1, 4, 2));
            Clear();
            Raid.Enemies[0].Health = 1000;
            _definitions.Items["Arrow"].AmmoLeftChance = 0;
            RoguelikeWeaponDef weapon = _definitions.Items["Bow"].Weapon;
            weapon.AmmoPerShot = 2;
            Hero.Equipment["LeftHand"] = Wear("Bow", "RightHand");
            Hero.Skills.Add("Volley");
            Hero.Items.Add(Create(weapon.Ammo, 5));

            // Three shots need six arrows.
            RoguelikeTurn turn = Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 1, "Volley"));
            Assert.AreEqual(2, turn.Events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroShot));
            Assert.AreEqual(1, Hero.CountItems(weapon.Ammo));
        }

        [Test]
        public void DescriptionOfAWeaponTellsItsAmmoAndHowMuchAShotSpends()
        {
            RoguelikeLocalization localization = RoguelikeTestLevels.CreateLocalization(_definitions);
            RoguelikeItemDescriber describer = new RoguelikeItemDescriber(_definitions, localization);
            _definitions.Items["Bow"].Weapon.AmmoPerShot = 4;
            string expected = localization.Get(RoguelikeTextKeys.ITEM_AMMO, describer.GetName("Arrow"), 4);
            StringAssert.Contains("4", expected);
            StringAssert.Contains(expected, describer.Describe("Bow"));
        }

        [Test]
        public void EachWeaponAttacksWithItsOwnButton()
        {
            Start("Warrior", RoguelikeTestLevels.CreateEnemy(1, 2, 2));
            Clear();
            Wear("Sword", "RightHand");
            string dagger = Wear("Dagger", "LeftHand");

            Assert.IsTrue(_logic.TryCreateActivation(dagger, 1, out RoguelikeHeroAction action));
            Assert.AreEqual(RoguelikeHeroCommand.Attack, action.Command);
            Assert.AreEqual(dagger, Execute(action).WeaponUid);
            Assert.AreEqual(1, Raid.TurnCount);
        }

        [Test]
        public void EnemyInReachOfTheSecondWeaponIsATarget()
        {
            Start("Warrior", RoguelikeTestLevels.CreateEnemy(1, 4, 2));
            Clear();
            Wear("Sword", "RightHand");
            string wand = Wear("Wand", "LeftHand");
            Hero.Items.Add(Create("Shard"));

            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget target));
            Assert.AreEqual(1, target.Id);
            Assert.IsFalse(target.CanAttack);
            Assert.IsTrue(_logic.GetActivations().Find(info => info.ItemUid == wand).CanUse);
        }

        [Test]
        public void AttackWithAWeaponThatIsNotHeldIsBlocked()
        {
            Start("Warrior", RoguelikeTestLevels.CreateEnemy(1, 2, 2));
            Clear();
            Wear("Sword", "RightHand");
            RoguelikeItemState dagger = Create("Dagger");
            Hero.Items.Add(dagger);

            Assert.IsFalse(_logic.TryCreateActivation(dagger.Uid, 1, out _));
            _logic.TryExecute(new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, 1, itemUid: dagger.Uid), out _);
            Assert.AreEqual(0, Raid.TurnCount);
        }

        [Test]
        public void GuardSpendsTheTurnAndLastsOnlyOneAnswer()
        {
            Start("Warrior");
            Clear();
            string shield = Wear("WoodenShield", "LeftHand");
            Assert.IsTrue(_logic.TryCreateActivation(shield, 0, out RoguelikeHeroAction action));

            RoguelikeTurn turn = Execute(action);
            Assert.AreEqual(4, turn.Events.Single(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroGuarded).Damage);
            Assert.AreEqual(1, Raid.TurnCount);
            Assert.IsFalse(Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Wait)).Events
                .Exists(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroGuarded));
        }

        [Test]
        public void GuardMakesEnemiesMissMoreOften()
        {
            Assert.Less(CountHits(true), CountHits(false));
        }

        [Test]
        public void ChosenEnemyOutOfReachBlocksTheButtonInsteadOfAnotherTarget()
        {
            Start("Warrior", RoguelikeTestLevels.CreateEnemy(1, 2, 2), RoguelikeTestLevels.CreateEnemy(2, 4, 1));
            Clear();
            string sword = Wear("Sword", "RightHand");

            Assert.AreEqual(RoguelikeBlockReason.TargetFar, _logic.GetActivations(2).Single().Reason);
            Assert.IsTrue(_logic.TryCreateActivation(sword, 2, out RoguelikeHeroAction action));
            _logic.TryExecute(action, out _);
            Assert.AreEqual(0, Raid.TurnCount);
            // A dead enemy is not a choice any more.
            Assert.IsTrue(_logic.GetActivations(77).Single().CanUse);
        }

        [TestCase(new int[0], 1, 0)]
        [TestCase(new[] { 5 }, 1, 5)]
        [TestCase(new[] { 5 }, 5, 5)]
        [TestCase(new[] { 5, 7 }, 1, 5)]
        [TestCase(new[] { 5, 7 }, 5, 7)]
        [TestCase(new[] { 5, 7 }, 7, 5)]
        public void TapsAtTheSamePlaceGoThroughAllEnemiesThere(int[] touched, int currentId, int expected)
        {
            Assert.AreEqual(expected, RoguelikeTargeting.ChooseTouched(touched, currentId));
        }

        [Test]
        public void ChosenEnemyStaysATargetWhileTheSkillIsNotReady()
        {
            Start("Pyromancer", RoguelikeTestLevels.CreateEnemy(1, 5, 2));
            Assert.IsTrue(_logic.TryGetTarget(out RoguelikeTarget target, 1));
            Raid.Cooldowns["FireBolt"] = 3;

            Assert.IsTrue(_logic.TryGetTarget(out target, 1));
            Assert.AreEqual(1, target.Id);
            Assert.IsFalse(target.CanAttack);
            Assert.AreEqual(RoguelikeBlockReason.Cooldown, _logic.GetSkills(1).Find(skill => skill.Id == "FireBolt").Reason);
        }

        [Test]
        public void EnemyIsDescribedWithTheChanceOnlyInReach()
        {
            RoguelikeEnemyDescriber describer = new RoguelikeEnemyDescriber(_definitions, RoguelikeTestLevels.CreateLocalization(_definitions));
            RoguelikeEnemyState brute = RoguelikeTestLevels.CreateEnemy(1, 2, 2, RoguelikeEnemyMood.Asleep, "Brute");
            string near = describer.Describe(brute, 80);
            foreach (string part in new[] { "Уровень 3.", "10/18", "Спит", "1+d4", "2+2d4", "80%" })
                StringAssert.Contains(part, near);

            StringAssert.Contains("не достать", describer.Describe(brute, null));
        }

        [Test]
        public void ItemFromARemovedSlotReturnsToAnOverfullBackpack()
        {
            Start("Warrior");
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            while (calculator.Calculate(Hero).BackpackUsed < calculator.Calculate(Hero).BackpackSize)
                Hero.Items.Add(Create("Dagger"));

            int used = calculator.Calculate(Hero).BackpackUsed;
            Dictionary<string, string> worn = new Dictionary<string, string>(Hero.Equipment);
            string potion = Wear("HealingPotion", "Belt1", 3);
            RoguelikeCharacterState candidate = new RoguelikeCharacterFactory(_definitions).Create("Pyromancer", "Human");
            candidate.Items.Add(Create("CooldownPotion"));
            candidate.Equipment["Belt2"] = candidate.Items.Last().Uid;
            _stateManager.State.Candidates = new List<RoguelikeCharacterState> { candidate };

            _stateManager.TakeOffLostItems(new RoguelikeEquipmentRules(_definitions, calculator));
            Assert.IsFalse(candidate.IsEquipped(candidate.Items.Last().Uid));
            Assert.AreEqual(used + 1, calculator.Calculate(Hero).BackpackUsed);
            Assert.AreEqual(3, Hero.FindItem(potion).Count);
            CollectionAssert.AreEquivalent(worn, Hero.Equipment);

            Raid.Hero.Health = 5;
            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseItem, itemUid: potion));
            Assert.AreEqual(2, Hero.FindItem(potion).Count);
        }

        [TestCase(false, "LeftHand")]
        [TestCase(true, "RightHand")]
        public void SecondWeaponTakesTheFreeHandAndDoesNotReplaceTheShield(bool hasShield, string slotId)
        {
            Start("Warrior");
            Clear();
            Wear("Sword", "RightHand");
            if (hasShield)
                Wear("WoodenShield", "LeftHand");

            RoguelikeItemState dagger = Create("Dagger");
            Hero.Items.Add(dagger);
            Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.Equip, itemUid: dagger.Uid));

            Assert.AreEqual(dagger.Uid, Hero.Equipment[slotId]);
            Assert.AreEqual(2, _logic.GetActivations().Count);
        }

        [Test]
        public void BrokenActivationsAndSkillPicturesAreReported()
        {
            _definitions.Items["Sword"].Activation = null;
            _definitions.Items["WoodenShield"].Activation.ArmorClass = 0;
            _definitions.Items["HealingPotion"].Activation.Kind = RoguelikeActivationKind.Attack;
            _definitions.Items["LeatherArmor"].Activation = new RoguelikeActivationDef();
            _definitions.Items["Bow"].Weapon.AmmoPerShot = 0;
            _definitions.Items["Dagger"].Weapon.AmmoPerShot = 1;
            _definitions.Skills["Leap"].Sprite = "Nothing";
            _definitions.Skills["Leap"].Description = " ";

            List<string> issues = new List<string>();
            RoguelikeCharactersValidation.CheckCatalog(_definitions, issues);
            RoguelikeSkillsValidation.CheckCatalog(_definitions, issues);
            foreach (string part in new[]
            {
                "'Sword': a weapon, a shield, a potion and a scroll need Activation",
                "'WoodenShield': Activation Guard needs ArmorClass",
                "'HealingPotion': Activation Attack needs the Weapon block",
                "'HealingPotion': Activation Drink needs the Potion block",
                "'LeatherArmor': Activation has a missing",
                "'Bow': AmmoPerShot must be at least 1",
                "'Dagger': AmmoPerShot must be 0",
                "Sprite 'Nothing'",
                "Description is empty",
            })
                Assert.IsTrue(issues.Exists(issue => issue.Contains(part)), part);
        }

        private int CountHits(bool isGuarding)
        {
            SetUp();
            Start("Warrior", RoguelikeTestLevels.CreateEnemy(1, 2, 2));
            Clear();
            string shield = Wear("WoodenShield", "LeftHand");
            Raid.Enemies[0].Mood = RoguelikeEnemyMood.Chasing;
            RoguelikeHeroAction action = isGuarding
                ? new RoguelikeHeroAction(RoguelikeHeroCommand.Guard, itemUid: shield)
                : new RoguelikeHeroAction(RoguelikeHeroCommand.Wait);
            int hits = 0;
            for (int i = 0; i < 200; i++)
            {
                Raid.Hero.Health = 32;
                hits += Execute(action).Events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged);
            }

            Assert.Greater(hits, 0);
            return hits;
        }

        private void Start(string classId, params RoguelikeEnemyState[] enemies)
        {
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create(classId, "Human"));
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(Hero.Id, enemies.ToList(), HALL)));
        }

        private void Clear()
        {
            Hero.Items.Clear();
            Hero.Equipment.Clear();
        }

        private string Wear(string itemId, string slotId, int count = 1)
        {
            RoguelikeItemState item = Create(itemId, count);
            Hero.Items.Add(item);
            Hero.Equipment[slotId] = item.Uid;
            return item.Uid;
        }

        private static RoguelikeItemState Create(string itemId, int count = 1)
        {
            return new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = count };
        }

        private RoguelikeTurn Execute(RoguelikeHeroAction action)
        {
            Assert.IsTrue(_logic.TryExecute(action, out RoguelikeTurn turn));
            return turn;
        }
    }
}
