using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Roguelike.Scripts.Implementation.State.Actions;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeCharacterTests
    {
        private RoguelikeDefinitionsManager _definitions;

        [OneTimeSetUp]
        public void LoadDefinitions()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
        }

        [Test]
        public void WarriorHoldsTheSwordRightAndTheShieldLeft()
        {
            RoguelikeCharacterState warrior = CreateWarrior();

            Assert.AreEqual("Sword", warrior.FindEquipped("RightHand").ItemId);
            Assert.AreEqual("WoodenShield", warrior.FindEquipped("LeftHand").ItemId);
            Assert.AreEqual("ChainMail", warrior.FindEquipped("Body").ItemId);
            Assert.AreEqual(3, warrior.Items.Select(item => item.Uid).Distinct().Count());
        }

        [Test]
        public void WarriorNumbersMatchThePlan()
        {
            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(CreateWarrior());

            Assert.AreEqual(32, stats.MaxHealth);
            Assert.AreEqual(12, stats.ArmorClass);
            Assert.AreEqual(14, stats.BackpackSize);
            Assert.AreEqual(0, stats.BackpackUsed);
            Assert.AreEqual(1, stats.Weapons.Count);
            Assert.AreEqual(2, stats.Weapons[0].AttackBonus);
            Assert.AreEqual(3, stats.Weapons[0].Damage.Min);
            Assert.AreEqual(5, stats.Weapons[0].Damage.Max);
        }

        [Test]
        public void HealthGrowsWithTheLevel()
        {
            RoguelikeCharacterState warrior = CreateWarrior();
            warrior.Level = 3;

            Assert.AreEqual(42, new RoguelikeCharacterCalculator(_definitions).Calculate(warrior).MaxHealth);
        }

        [Test]
        public void ItemMovedToAnotherHandLeavesTheOldOne()
        {
            RoguelikeProfile profile = CreateProfile();
            RoguelikeCharacterState warrior = profile.Characters[0];
            string sword = warrior.Equipment["RightHand"];
            string shield = warrior.Equipment["LeftHand"];

            new EquipRoguelikeItemStateAction(CreateRules(), warrior.Id, sword, new[] { "LeftHand" }).Execute(profile);

            Assert.AreEqual(sword, warrior.Equipment["LeftHand"]);
            Assert.IsFalse(warrior.Equipment.ContainsKey("RightHand"));
            Assert.IsFalse(warrior.IsEquipped(shield));
            Assert.AreEqual(3, warrior.Items.Count);
            Assert.AreEqual(1, new RoguelikeCharacterCalculator(_definitions).Calculate(warrior).BackpackUsed);
        }

        [Test]
        public void TwoHandedItemIsTakenOffAsAWhole()
        {
            RoguelikeProfile profile = CreateProfile();
            RoguelikeCharacterState warrior = profile.Characters[0];
            string sword = warrior.Equipment["RightHand"];
            string shield = warrior.Equipment["LeftHand"];

            new EquipRoguelikeItemStateAction(CreateRules(), warrior.Id, sword, new[] { "RightHand", "LeftHand" }).Execute(profile);
            Assert.AreEqual(1, new RoguelikeCharacterCalculator(_definitions).Calculate(warrior).Weapons.Count);

            new EquipRoguelikeItemStateAction(CreateRules(), warrior.Id, shield, new[] { "LeftHand" }).Execute(profile);
            Assert.IsFalse(warrior.IsEquipped(sword));
            Assert.AreEqual(shield, warrior.Equipment["LeftHand"]);
        }

        [Test]
        public void HeldItemsAreSeenOnTheSideOfTheSlot()
        {
            RoguelikeProfile profile = CreateProfile();
            RoguelikeCharacterState warrior = profile.Characters[0];
            string sword = warrior.Equipment["RightHand"];
            CollectionAssert.AreEqual(new[] { "Right Sword", "Left WoodenShield" }, FindHeld(warrior));

            new EquipRoguelikeItemStateAction(CreateRules(), warrior.Id, sword, new[] { "LeftHand" }).Execute(profile);
            CollectionAssert.AreEqual(new[] { "Left Sword" }, FindHeld(warrior));

            new EquipRoguelikeItemStateAction(CreateRules(), warrior.Id, sword, new[] { "RightHand", "LeftHand" }).Execute(profile);
            CollectionAssert.AreEqual(new[] { "Right Sword" }, FindHeld(warrior));
        }

        [Test]
        public void SlotsAreSelectedOnlyWhenTheyFit()
        {
            RoguelikeRaceDef race = _definitions.Races["Human"];
            RoguelikeItemDef twoHanded = new RoguelikeItemDef
            {
                SlotTypes = new List<RoguelikeSlotType> { RoguelikeSlotType.Hand },
                SlotCount = 2,
            };

            CollectionAssert.AreEqual(new[] { "LeftHand", "RightHand" }, RoguelikeEquipmentRules.SelectSlots(race, twoHanded, "LeftHand"));
            Assert.IsNull(RoguelikeEquipmentRules.SelectSlots(race, twoHanded, "Body"));
            twoHanded.SlotCount = 3;
            Assert.IsNull(RoguelikeEquipmentRules.SelectSlots(race, twoHanded, "LeftHand"));
        }

        [Test]
        public void ProfileKeepsCharacterAndRaidAfterJson()
        {
            RoguelikeProfile profile = CreateProfile();
            RoguelikeCharacterState warrior = profile.Characters[0];
            StartRoguelikeRaidStateAction start = new StartRoguelikeRaidStateAction(RoguelikeTestLevels.CreateRaid(warrior.Id, new List<RoguelikeEnemyState>()));
            Assert.IsTrue(start.Validate(profile).IsValid);
            start.Execute(profile);

            RoguelikeProfile loaded = JsonConvert.DeserializeObject<RoguelikeProfile>(JsonConvert.SerializeObject(profile));

            Assert.AreEqual(JsonConvert.SerializeObject(profile), JsonConvert.SerializeObject(loaded));
            Assert.AreEqual(warrior.Id, loaded.Raid.CharacterId);
            Assert.AreEqual(32, loaded.Raid.Hero.Health);
            Assert.AreEqual("Sword", loaded.FindCharacter(loaded.Raid.CharacterId).FindEquipped("RightHand").ItemId);
        }

        [Test]
        public void OldProfileGetsEmptyLists()
        {
            RoguelikeProfile loaded = JsonConvert.DeserializeObject<RoguelikeProfile>("{\"PlayerId\":\"1\",\"Raid\":null}");

            Assert.IsEmpty(loaded.Characters);
            Assert.IsEmpty(loaded.Stash.Items);
        }

        [Test]
        public void RaidNeedsAnExistingLivingCharacter()
        {
            RoguelikeProfile profile = CreateProfile();
            string id = profile.Characters[0].Id;
            RoguelikeRaidState deadRaid = RoguelikeTestLevels.CreateRaid(id, new List<RoguelikeEnemyState>());
            deadRaid.Hero.Health = 0;

            Assert.IsFalse(new StartRoguelikeRaidStateAction(RoguelikeTestLevels.CreateRaid("lost", new List<RoguelikeEnemyState>())).Validate(profile).IsValid);
            Assert.IsFalse(new StartRoguelikeRaidStateAction(deadRaid).Validate(profile).IsValid);
            Assert.IsTrue(new StartRoguelikeRaidStateAction(RoguelikeTestLevels.CreateRaid(id, new List<RoguelikeEnemyState>())).Validate(profile).IsValid);
        }

        [Test]
        public void CharacterInARaidIsNotRemoved()
        {
            RoguelikeProfile profile = CreateProfile();
            string id = profile.Characters[0].Id;
            profile.Raid = new RoguelikeRaidState { CharacterId = id };
            Assert.IsFalse(new RemoveRoguelikeCharacterStateAction(id).Validate(profile).IsValid);

            profile.Raid = null;
            Assert.IsTrue(new RemoveRoguelikeCharacterStateAction(id).Validate(profile).IsValid);
        }

        private IEnumerable<string> FindHeld(RoguelikeCharacterState character)
        {
            return RoguelikeHeldItems.Find(character, _definitions).Select(held => held.Side + " " + held.Item.Id);
        }

        private RoguelikeEquipmentRules CreateRules()
        {
            return new RoguelikeEquipmentRules(_definitions, new RoguelikeCharacterCalculator(_definitions));
        }

        private RoguelikeProfile CreateProfile()
        {
            RoguelikeProfile profile = new RoguelikeProfile();
            new AddRoguelikeCharacterStateAction(CreateWarrior()).Execute(profile);
            return profile;
        }

        private RoguelikeCharacterState CreateWarrior()
        {
            return new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human");
        }
    }
}
