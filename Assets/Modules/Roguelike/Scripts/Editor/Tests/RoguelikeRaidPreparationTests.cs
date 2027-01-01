using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// What the Play button does to the profile, without scenes.
    /// </summary>
    public sealed class RoguelikeRaidPreparationTests
    {
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeRaidStarter _starter;
        private RoguelikeRaidPreparation _preparation;

        private RoguelikeProfile Profile => _stateManager.State;
        private RoguelikeProfile Saved => JsonConvert.DeserializeObject<RoguelikeProfile>(_saves.Json);

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _saves = new RoguelikeMemorySaveManager();
            StartGame();
        }

        [Test]
        public void NewProfileGetsACharacterAndARaid()
        {
            Assert.IsTrue(TryPrepare());

            Assert.AreEqual(1, Saved.Characters.Count);
            Assert.AreEqual(Saved.Characters[0].Id, Saved.Raid.CharacterId);
            Assert.AreEqual(_definitions.Classes[Saved.Characters[0].ClassId].MaxHealth, Saved.Raid.Hero.Health);
            Assert.AreEqual(JsonConvert.SerializeObject(Profile), _saves.Json);
        }

        [Test]
        public void SavedRaidIsContinuedAfterARestart()
        {
            TryPrepare();
            string json = _saves.Json;

            StartGame();

            Assert.IsTrue(TryPrepare());
            Assert.AreEqual(json, JsonConvert.SerializeObject(Profile));
        }

        [Test]
        public void NextRaidHasTheSameCharacterAndAnotherLevel()
        {
            TryPrepare();
            string characterId = Profile.Raid.CharacterId;
            int seed = Profile.Raid.Level.Seed;
            _stateManager.DropRaid();

            Assert.IsTrue(TryPrepare());
            Assert.AreEqual(characterId, Profile.Raid.CharacterId);
            Assert.AreEqual(1, Profile.Characters.Count);
            Assert.AreNotEqual(seed, Profile.Raid.Level.Seed);
        }

        [Test]
        public void RaidWithoutACharacterIdIsReplaced()
        {
            _saves.Json = JsonConvert.SerializeObject(new RoguelikeProfile { Raid = new RoguelikeRaidState { Level = RoguelikeTestLevels.CreateState() } });
            StartGame();

            LogAssert.Expect(LogType.Warning, new Regex("older than characters"));
            Assert.IsTrue(TryPrepare());
            Assert.AreEqual(Profile.Characters[0].Id, Profile.Raid.CharacterId);
        }

        [Test]
        public void RaidOfALostCharacterIsKeptAndNotStarted()
        {
            TryPrepare();
            Profile.Characters.Clear();

            LogAssert.Expect(LogType.Error, new Regex("was not found"));
            Assert.IsFalse(TryPrepare());
            Assert.IsNotNull(Profile.Raid);
            Assert.IsEmpty(Profile.Characters);
        }

        [Test]
        public void CharacterOfALostClassDoesNotStart()
        {
            AddCharacter();
            Profile.Characters[0].ClassId = "Lost";

            LogAssert.Expect(LogType.Error, new Regex("class or race is lost"));
            Assert.IsFalse(TryPrepare());
            Assert.IsNull(Profile.Raid);
        }

        [Test]
        public void SeveralSeedsAreTriedBeforeTheRaidIsRefused()
        {
            AddCharacter();
            // Rooms with rows of different length are not used.
            foreach (RoguelikeRoomDef room in _definitions.Rooms.Values)
                room.Rows.Add("#");

            for (int i = 0; i < 5; i++)
                LogAssert.Expect(LogType.Error, new Regex("Level was not generated"));

            Assert.IsFalse(TryPrepare());
            Assert.IsNull(Profile.Raid);
            Assert.AreEqual(1, Profile.Characters.Count);
        }

        [Test]
        public void FailedSaveReturnsThePreviousRaid()
        {
            TryPrepare();
            RoguelikeRaidState raid = Profile.Raid;
            _saves.IsBroken = true;

            LogAssert.Expect(LogType.Error, new Regex("new raid was not saved"));
            LogAssert.Expect(LogType.Error, new Regex("profile was not saved"));
            Assert.IsFalse(_starter.TryStart(raid.CharacterId, RoguelikeRaidDef.DEFAULT_ID, 1, true));
            Assert.AreSame(raid, Profile.Raid);
        }

        [Test]
        public void StartingItemWithoutAFreeSlotGoesToTheBackpack()
        {
            _definitions.Classes["Warrior"].StartingItems.Add(new RoguelikeStartingItemDef { Id = "Sword", Count = 1 });

            RoguelikeCharacterState warrior = new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human");

            Assert.AreEqual(4, warrior.Items.Count);
            Assert.IsFalse(warrior.IsEquipped(warrior.Items[3].Uid));
            Assert.AreEqual(1, new RoguelikeCharacterCalculator(_definitions).Calculate(warrior).BackpackUsed);
        }

        [Test]
        public void ItemInALostSlotIsInTheBackpack()
        {
            RoguelikeCharacterState warrior = new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human");
            _definitions.Races["Human"].Slots.RemoveAll(slot => slot.Id == "Body");

            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(warrior);

            Assert.AreEqual(1, stats.BackpackUsed);
            Assert.AreEqual(8, stats.ArmorClass);
        }

        [Test]
        public void ItemThatIsForOthersNowIsTakenOffOnLoad()
        {
            RoguelikeCharacterFactory factory = new RoguelikeCharacterFactory(_definitions);
            RoguelikeCharacterState warrior = factory.Create("Warrior", "Human");
            string shield = warrior.Equipment["LeftHand"];
            string sword = warrior.Equipment["RightHand"];
            RoguelikeEquipmentRules rules = new RoguelikeEquipmentRules(_definitions, new RoguelikeCharacterCalculator(_definitions));
            CollectionAssert.IsEmpty(rules.FindLost(warrior));

            _definitions.Items["WoodenShield"].Classes = new List<string> { "Pyromancer" };
            Profile.Characters.Add(warrior);
            _stateManager.TakeOffLostItems(rules);
            Assert.IsFalse(warrior.IsEquipped(shield));
            Assert.IsNotNull(warrior.FindItem(shield));
            Assert.IsTrue(warrior.IsEquipped(sword));

            // A new one gets it into the backpack.
            Assert.IsFalse(factory.Create("Warrior", "Human").Equipment.ContainsKey("LeftHand"));
        }

        [Test]
        public void ItemIsEquippedOnlyIntoAFittingSlot()
        {
            AddCharacter();
            RoguelikeCharacterState warrior = Profile.Characters[0];
            RoguelikeEquipmentLogic equipment = new RoguelikeEquipmentLogic(
                new RoguelikeEquipmentRules(_definitions, new RoguelikeCharacterCalculator(_definitions)), _stateManager);
            string sword = warrior.Equipment["RightHand"];

            Assert.IsFalse(equipment.TryEquip(warrior.Id, sword, "Body"));
            Assert.IsTrue(equipment.TryEquip(warrior.Id, sword, "LeftHand"));
            Assert.AreEqual(sword, Saved.Characters[0].Equipment["LeftHand"]);
        }

        // The first character of the profile goes, a new one is made when there is nobody.
        private bool TryPrepare()
        {
            if (Profile.Characters.Count == 0 && !_preparation.CanContinue())
                AddCharacter();

            return _preparation.TryPrepare(Profile.Characters.FirstOrDefault()?.Id);
        }

        private void AddCharacter()
        {
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human"));
        }

        private void StartGame()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(_saves);
            _stateManager.Load();
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeQuestLogic questLogic = new RoguelikeQuestLogic(_definitions, new RoguelikeLevelMapCache());
            _starter = new RoguelikeRaidStarter(
                _stateManager, calculator, new RoguelikeEnemyFactory(_definitions), RoguelikeTestLevels.CreateLevelFactory(_definitions), questLogic);
            _preparation = new RoguelikeRaidPreparation(_stateManager, _starter, questLogic);
        }
    }
}
