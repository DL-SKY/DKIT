using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Dices.Scripts;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeCharacterDefinitionsTests
    {
        private RoguelikeDefinitionsManager _definitions;

        // Every test may break the records: they are loaded again for the next one.
        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
        }

        [TestCase("2+d3", 1, 2, 3, 5)]
        [TestCase("2d4+d6+1", 2, 1, 4, 15)]
        [TestCase("d100", 1, 0, 1, 100)]
        [TestCase("1+d2+3", 1, 4, 5, 6)]
        [TestCase("7", 0, 7, 7, 7)]
        public void DamageIsParsed(string text, int dicePartCount, int constant, int min, int max)
        {
            Assert.IsTrue(RoguelikeDamage.TryParse(text, out RoguelikeDamage damage, out string error), error);
            Assert.AreEqual(dicePartCount, damage.Dice.Count);
            Assert.AreEqual(constant, damage.Constant);
            Assert.AreEqual(min, damage.Min);
            Assert.AreEqual(max, damage.Max);
        }

        [Test]
        public void DamageKeepsCountAndTypeOfDice()
        {
            RoguelikeDamage.TryParse("2d4+d6+1", out RoguelikeDamage damage, out _);

            CollectionAssert.AreEqual(new[] { 2, 1 }, damage.Dice.Select(dice => dice.Count));
            CollectionAssert.AreEqual(new[] { DiceType.D4, DiceType.D6 }, damage.Dice.Select(dice => dice.Type));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("2+")]
        [TestCase("+d3")]
        [TestCase("2 + d3")]
        [TestCase("2-d3")]
        [TestCase("d")]
        [TestCase("d5")]
        [TestCase("d-4")]
        [TestCase("0d4")]
        [TestCase("2D4")]
        [TestCase("2d4d6")]
        [TestCase("sword")]
        [TestCase("99999999999")]
        public void WrongDamageIsNotParsed(string text)
        {
            Assert.IsFalse(RoguelikeDamage.TryParse(text, out RoguelikeDamage damage, out string error));
            Assert.IsNull(damage);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void RecordsAreLoaded()
        {
            Assert.IsTrue(_definitions.IsReady);
            CollectionAssert.IsEmpty(_definitions.LoadIssues);
            Assert.AreEqual(12, _definitions.Rules.BackpackSlots);

            RoguelikeClassDef warrior = _definitions.Classes["Warrior"];
            Assert.AreEqual(2, warrior.Stats.Strength);
            Assert.AreEqual(0, warrior.Stats.Dexterity);
            Assert.AreEqual(-1, warrior.Stats.Magic);
            Assert.AreEqual(0, warrior.Stats.Luck);
            Assert.AreEqual(32, warrior.MaxHealth);
            Assert.AreEqual(5, warrior.HealthPerLevel);
            Assert.AreEqual(6, warrior.BaseArmorClass);
            CollectionAssert.AreEqual(new[] { "Sword", "WoodenShield", "ChainMail" }, warrior.StartingItems.Select(item => item.Id));

            List<RoguelikeSlotDef> slots = _definitions.Races["Human"].Slots;
            CollectionAssert.AreEqual(new[] { "RightHand", "LeftHand", "RightRing", "LeftRing", "Head", "Body", "Feet" }, slots.Select(slot => slot.Id));
            CollectionAssert.AreEqual(
                new[] { RoguelikeSlotSide.Right, RoguelikeSlotSide.Left, RoguelikeSlotSide.None },
                slots.Take(3).Select(slot => slot.Side));

            RoguelikeItemDef sword = _definitions.Items["Sword"];
            Assert.AreEqual("2+d3", sword.Weapon.Damage);
            CollectionAssert.AreEqual(new[] { RoguelikeStat.Strength }, sword.Weapon.AttackStats);
            Assert.AreEqual(1, sword.Weapon.Range);
            Assert.AreEqual(2, _definitions.Items["WoodenShield"].ArmorClass);
            Assert.AreEqual(1, _definitions.Items["LeatherArmor"].ArmorClass);
            Assert.AreEqual(4, _definitions.Items["ChainMail"].ArmorClass);
        }

        [Test]
        public void ItemsOutsideStartingKitsHaveAPrice()
        {
            HashSet<string> starting = new HashSet<string>(_definitions.Classes.Values
                .SelectMany(characterClass => characterClass.StartingItems)
                .Select(item => item.Id));
            CollectionAssert.IsEmpty(_definitions.Items.Values
                .Where(item => !starting.Contains(item.Id) && item.Price <= 0)
                .Select(item => item.Id));
            Assert.AreEqual(100, _definitions.Items["QuestRelic"].Price);
        }

        [Test]
        public void RecordWithoutRequiredFieldDoesNotLoad()
        {
            AssertFieldIsRequired<RoguelikeRulesDef>("{}", "BackpackSlots");
            AssertFieldIsRequired<RoguelikeRaceDef>("{ }", "Name");
            AssertFieldIsRequired<RoguelikeRaceDef>("{ \"Name\": \"race\" }", "Slots");
            AssertFieldIsRequired<RoguelikeRaceDef>("{ \"Name\": \"race\", \"Slots\": [ { \"Id\": \"Body\" } ] }", "Type");
            AssertFieldIsRequired<RoguelikeRaceDef>("{ \"Name\": \"race\", \"Slots\": [], \"Male\": { \"Names\": [] } }", "Portraits");
            AssertFieldIsRequired<RoguelikeRaceDef>("{ \"Name\": \"race\", \"Slots\": [], \"Male\": { \"Names\": [], \"Portraits\": [] } }", "Female");
            AssertFieldIsRequired<RoguelikeClassDef>("{ \"Stats\": { \"Strength\": 1, \"Dexterity\": 1, \"Magic\": 1 } }", "Luck");
            AssertFieldIsRequired<RoguelikeItemDef>("{ \"Type\": \"Weapon\", \"Weapon\": { \"Damage\": \"d4\", \"Range\": 1 } }", "AttackStats");
        }

        [Test]
        public void SpritesArePixelPerfect()
        {
            List<Sprite> sprites = _definitions.Items.Values.Select(item => Resources.Load<Sprite>(item.Sprite)).ToList();
            sprites.AddRange(_definitions.Items.Values.Where(item => item.HandPrefab != null).Select(item => RoguelikeHandsView.LoadPrefab(item).Sprite));
            sprites.AddRange(_definitions.Perks.Values.Select(perk => Resources.Load<Sprite>(perk.Sprite)));
            sprites.AddRange(_definitions.Races.Values.SelectMany(race => race.Male.Portraits.Concat(race.Female.Portraits)).Select(Resources.Load<Sprite>));
            foreach (Sprite sprite in sprites)
            {
                string path = sprite.name;
                Texture2D texture = sprite.texture;
                Assert.AreEqual(FilterMode.Point, texture.filterMode, path);
                Assert.AreEqual(1, texture.mipmapCount, path);
                Assert.AreEqual(TextureFormat.RGBA32, texture.format, path);
            }
        }

        [Test]
        public void EmptyCatalogIsReported()
        {
            List<string> issues = new List<string>();
            RoguelikeCharactersValidation.CheckCatalog(new RoguelikeDefinitionsManager(), issues);

            AssertIssues(issues, "Classes", "Races");
        }

        [Test]
        public void TwoEnumNamesInOneStringDoNotLoad()
        {
            const string JSON = "{\"Damage\":\"d4\",\"AttackStats\":[\"Strength, Dexterity\"],\"Range\":1}";

            Assert.Throws<JsonSerializationException>(() => JsonConvert.DeserializeObject<RoguelikeWeaponDef>(JSON, new RoguelikeEnumConverter()));
        }

        [Test]
        public void ItemTakesFirstFreeSlotsThatFit()
        {
            RoguelikeRaceDef human = _definitions.Races["Human"];
            RoguelikeItemDef sword = _definitions.Items["Sword"];

            CollectionAssert.AreEqual(new[] { "RightHand" }, human.FindFreeSlots(sword, Array.Empty<string>()));
            CollectionAssert.AreEqual(new[] { "LeftHand" }, human.FindFreeSlots(sword, new[] { "RightHand" }));
            Assert.IsNull(human.FindFreeSlots(sword, new[] { "RightHand", "LeftHand" }));

            sword.SlotCount = 2;
            CollectionAssert.AreEqual(new[] { "RightHand", "LeftHand" }, human.FindFreeSlots(sword, Array.Empty<string>()));
            Assert.IsNull(human.FindFreeSlots(sword, new[] { "LeftHand" }));
        }

        [Test]
        public void BrokenRulesAreReported()
        {
            RoguelikeRulesDef rules = _definitions.Rules;
            rules.BackpackSlots = 0;

            List<string> issues = new List<string>();
            RoguelikeDefinitionsValidation.CheckRules(rules, issues);

            Assert.IsFalse(rules.IsUsable());
            AssertIssues(issues, "BackpackSlots");
        }

        [Test]
        public void BrokenClassIsReported()
        {
            RoguelikeClassDef warrior = _definitions.Classes["Warrior"];
            AssertCatalogIssues(() => warrior.MaxHealth = 0, "MaxHealth");
            AssertCatalogIssues(() => warrior.HealthPerLevel = -1, "HealthPerLevel");
            AssertCatalogIssues(() => warrior.BaseArmorClass = 0, "BaseArmorClass");
            AssertCatalogIssues(() => warrior.StartingItems.Add(new RoguelikeStartingItemDef { Id = "Nope", Count = 1 }), "'Nope' does not exist");
        }

        [Test]
        public void StartingItemsMustFitTheBackpack()
        {
            RoguelikeClassDef warrior = _definitions.Classes["Warrior"];
            // The hands and the body are taken, 12 + 2 more items fill the backpack. Only races that do not change its size are left.
            foreach (string raceId in new[] { "Gnome", "Tengu" })
                _definitions.Races[raceId].Perks.Clear();

            for (int i = 0; i < 14; i++)
                warrior.StartingItems.Add(new RoguelikeStartingItemDef { Id = "Sword", Count = 1 });

            AssertCatalogIssues(() => { });
            // Every race has the same hands.
            AssertCatalogIssues(
                () => warrior.StartingItems.Add(new RoguelikeStartingItemDef { Id = "Sword", Count = 1 }),
                _definitions.Races.Select(race => "15 starting items").ToArray());
        }

        [Test]
        public void BrokenRaceIsReported()
        {
            RoguelikeRaceDef human = _definitions.Races["Human"];
            AssertCatalogIssues(() => human.Slots[0].Side = RoguelikeSlotSide.None, "a hand needs Side");
            AssertCatalogIssues(() => human.Slots[2].Side = RoguelikeSlotSide.Left, "only a hand");
            AssertCatalogIssues(() => human.Slots[1].Id = "RightHand", "more than once");
            AssertCatalogIssues(() => human.Slots[1].Id = "", "slot 2 has no Id");
            AssertCatalogIssues(() => human.Slots[1] = null, "slot 2 has no Id");
            AssertCatalogIssues(() => human.Slots[2].Type = (RoguelikeSlotType)99, "Type is missing or unknown");
            AssertCatalogIssues(() => human.Slots.Clear(), "Slots is empty");
        }

        [Test]
        public void BrokenLooksAreReported()
        {
            RoguelikeRaceDef human = _definitions.Races["Human"];
            AssertCatalogIssues(() => human.Name = " ", "Name is empty");
            AssertCatalogIssues(() => human.Male.Names.Clear(), "Male Names is empty");
            AssertCatalogIssues(() => human.Female.Portraits.Clear(), "Female Portraits is empty");
            AssertCatalogIssues(() => human.Female.Names[0] = " ", "Female Names has an empty value");
            AssertCatalogIssues(() => human.Male.Portraits[0] = null, "Male Portraits has an empty value");
            AssertCatalogIssues(() => human.Female.Names[0] = human.Male.Names[0], "is used more than once");
            AssertCatalogIssues(() => human.Male.Portraits[1] = human.Male.Portraits[0], "is used more than once");
            AssertCatalogIssues(() => human.Male.Portraits[0] = "Portraits/Nope", "portrait 'Portraits/Nope' was not found");
        }

        [Test]
        public void BrokenItemIsReported()
        {
            RoguelikeItemDef sword = _definitions.Items["Sword"];
            RoguelikeItemDef armor = _definitions.Items["LeatherArmor"];
            AssertCatalogIssues(() => sword.SlotCount = 0, "SlotCount");
            AssertCatalogIssues(() => sword.SlotCount = 3, "no race that may wear it has 3");
            AssertCatalogIssues(() => armor.SlotTypes.Clear(), "SlotTypes is empty");
            AssertCatalogIssues(() => armor.SlotTypes[0] = (RoguelikeSlotType)99, "unknown type '99'");
            AssertCatalogIssues(() => armor.Type = RoguelikeItemType.None, "Type is missing or unknown");
            AssertCatalogIssues(() => armor.Type = RoguelikeItemType.Weapon, "a weapon needs the Weapon block");
            AssertCatalogIssues(() => sword.Type = RoguelikeItemType.Shield, "only a weapon");
            RoguelikeItemDef water = _definitions.Items["HolyWater"];
            AssertCatalogIssues(() => water.Potion = new RoguelikePotionDef { CooldownCut = 1 }, "only such a potion", "Activation Drink needs the Potion block");
            AssertCatalogIssues(() => water.Activation = null, "a potion that is drunk needs the Potion block");
            AssertCatalogIssues(() => water.Type = RoguelikeItemType.Scroll, "a scroll needs Activation Identify or Return", "only a potion may have Activation RemoveCurse");
            AssertCatalogIssues(() => sword.Weapon.Damage = "2+d5", "'d5' has a wrong die");
            AssertCatalogIssues(() => sword.Weapon.AttackStats.Clear(), "AttackStats is empty");
            AssertCatalogIssues(() => sword.Weapon.AttackStats[0] = RoguelikeStat.None, "unknown stat");
            AssertCatalogIssues(() => sword.Weapon.Range = 0, "Range");
            AssertCatalogIssues(() => sword.HandPrefab = null, "needs HandPrefab");
            AssertCatalogIssues(() => sword.HandPrefab = "Items/Nope", "HandPrefab 'Items/Nope' was not found");
            AssertCatalogIssues(() => armor.HandPrefab = "Items/Roguelike/Held/Sword", "only an item for a hand");
            AssertCatalogIssues(() => armor.Price = -1, "Price");
            AssertCatalogIssues(() => armor.Races = new List<string> { "Nobody" }, "no race that may wear it", "Races: 'Nobody' does not exist");
            AssertCatalogIssues(
                () => _definitions.Items["ChainMail"].Classes = new List<string> { "Cleric", "Runeblade", "Nobody", null },
                "Classes: 'Nobody' does not exist",
                "Classes: '' does not exist",
                "starting item 'ChainMail' is not for this class");
        }

        /// <summary>
        /// Breaks a record of the loaded catalog, expects exactly these problems and puts the record back.
        /// </summary>
        private void AssertCatalogIssues(Action breakRecord, params string[] expectedParts)
        {
            string classes = JsonConvert.SerializeObject(_definitions.Classes);
            string races = JsonConvert.SerializeObject(_definitions.Races);
            string items = JsonConvert.SerializeObject(_definitions.Items);

            breakRecord();
            List<string> issues = new List<string>();
            RoguelikeCharactersValidation.CheckCatalog(_definitions, issues);
            AssertIssues(issues, expectedParts);

            Restore(classes, _definitions.Classes);
            Restore(races, _definitions.Races);
            Restore(items, _definitions.Items);
        }

        private static void Restore<T>(string json, IReadOnlyDictionary<string, T> records)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace };
            Dictionary<string, object> saved = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
            foreach (KeyValuePair<string, T> pair in records)
                JsonConvert.PopulateObject(saved[pair.Key].ToString(), pair.Value, settings);
        }

        private static void AssertIssues(List<string> issues, params string[] expectedParts)
        {
            string text = string.Join("\n", issues);
            Assert.AreEqual(expectedParts.Length, issues.Count, text);
            for (int i = 0; i < expectedParts.Length; i++)
                StringAssert.Contains(expectedParts[i], issues[i]);
        }

        private static void AssertFieldIsRequired<T>(string json, string field) where T : Modules.Definitions.Scripts.Defs.AbstractDefinition
        {
            JsonException exception = Assert.Catch<JsonException>(() => RoguelikeDefinitionLoader.Deserialize<T>(json));
            StringAssert.Contains("'" + field + "'", exception.Message);
        }
    }
}
