using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Modules.Localization.Scripts.Implementation;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Names, sexes and portraits of characters: new ones and those from old profiles.
    /// </summary>
    public sealed class RoguelikeLookTests
    {
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeLocalization _localization;
        private RoguelikeLookLogic _lookLogic;
        private RoguelikeHiring _hiring;

        private RoguelikeProfile Profile => _stateManager.State;
        private RoguelikeRaceDef Human => _definitions.Races["Human"];

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _saves = new RoguelikeMemorySaveManager();
            LoadGame();
            Assert.IsTrue(_localization.TrySelect(SystemLanguage.Russian));
        }

        [Test]
        public void CandidatesAreNamedAndDoNotRepeatEachOtherAndTheHired()
        {
            Assert.IsTrue(_hiring.TryPrepareCandidates());
            foreach (RoguelikeCharacterState candidate in Profile.Candidates.ToList())
                Assert.IsTrue(_hiring.TryHire(candidate.Id));

            _stateManager.SetCandidates(null);
            Assert.IsTrue(_hiring.TryPrepareCandidates());

            List<RoguelikeCharacterState> all = Profile.Characters.Concat(Profile.Candidates).ToList();
            Assert.AreEqual(6, all.Count);
            CollectionAssert.AllItemsAreUnique(all.Select(character => character.Name));
            foreach (RoguelikeCharacterState character in all)
                AssertComplete(character);

            // Three portraits for a sex of a race: they repeat only when more people have it.
            foreach (IGrouping<string, RoguelikeCharacterState> group in all.GroupBy(character => character.RaceId + character.Sex))
                Assert.AreEqual(Mathf.Min(3, group.Count()), group.Select(character => character.Portrait).Distinct().Count());
        }

        [Test]
        public void BothSexesComeAndNamesRepeatOnlyWhenAllAreTaken()
        {
            List<RoguelikeCharacterState> all = new List<RoguelikeCharacterState>();
            for (int i = 0; i < 100; i++)
            {
                RoguelikeCharacterState character = new RoguelikeCharacterState { RaceId = "Human" };
                _lookLogic.Complete(character, all);
                AssertComplete(character);
                all.Add(character);
            }

            foreach (RoguelikeSex sex in new[] { RoguelikeSex.Male, RoguelikeSex.Female })
            {
                List<int> uses = all.Where(character => character.Sex == sex).GroupBy(character => character.Name).Select(group => group.Count()).ToList();
                Assert.AreEqual(Human.FindLook(sex).Names.Count, uses.Count);
                Assert.LessOrEqual(uses.Max() - uses.Min(), 1);
            }
        }

        [Test]
        public void OldProfileIsCompletedOnceAndKeepsItsPeople()
        {
            RoguelikeCharacterState keyed = Add("character_name.bran");
            RoguelikeCharacterState hero = Add("character_name.vera");
            RoguelikeCharacterState plain = Add("Олаф");
            RoguelikeCharacterState foreign = Add("Гость");
            RoguelikeCharacterState nameless = Add(null);
            RoguelikeCharacterState candidate = Create("character_name.yara");
            _stateManager.SetCandidates(new List<RoguelikeCharacterState> { candidate });
            Profile.Raid = RoguelikeTestLevels.CreateRaid(hero.Id, new List<RoguelikeEnemyState>());
            _stateManager.Save();
            RemoveLooksFromTheSave();

            LoadGame();
            Assert.AreEqual(RoguelikeSex.None, Find(keyed).Sex);
            _stateManager.CompleteLooks(_lookLogic);
            AssertLook(keyed, "Бран", RoguelikeSex.Male);
            AssertLook(hero, "Вера", RoguelikeSex.Female);
            AssertLook(plain, "Олаф", RoguelikeSex.Male);
            AssertLook(candidate, "Яра", RoguelikeSex.Female);
            Assert.AreEqual("Гость", Find(foreign).Name);
            AssertComplete(Find(foreign));
            AssertComplete(Find(nameless));
            Assert.AreEqual(hero.Id, Profile.Raid.CharacterId);
            Assert.AreEqual(keyed.Items.Count, Find(keyed).Items.Count);

            // The result is already in the file and does not change, even in another language.
            string json = _saves.Json;
            LoadGame();
            Assert.IsTrue(_localization.TrySelect(SystemLanguage.English));
            string english = _saves.Json;
            _stateManager.CompleteLooks(_lookLogic);
            Assert.AreEqual(english, _saves.Json);
            Assert.AreEqual(JObject.Parse(json)["Characters"].ToString(), JObject.Parse(english)["Characters"].ToString());
            AssertLook(keyed, "Бран", RoguelikeSex.Male);
        }

        [Test]
        public void OldNameIsWrittenInTheLanguageOfTheGame()
        {
            RoguelikeCharacterState character = Add("character_name.bran");
            Assert.IsTrue(_localization.TrySelect(SystemLanguage.English));
            _stateManager.CompleteLooks(_lookLogic);
            Assert.AreEqual("Bran", character.Name);
        }

        [Test]
        public void NamelessCharacterDoesNotTakeTheNameOfAnOldKey()
        {
            // One name of each sex is free, all others are still keys.
            RoguelikeCharacterState nameless = Add(null);
            foreach (string key in Human.Male.Names.Skip(1).Concat(Human.Female.Names.Skip(1)))
                Add(key);

            _stateManager.CompleteLooks(_lookLogic);
            Assert.AreEqual(_localization.Get(Human.FindLook(nameless.Sex).Names[0]), nameless.Name);
        }

        [Test]
        public void OnlyWhatIsMissingIsFilled()
        {
            RoguelikeCharacterState character = Add("character_name.bran");
            character.Sex = RoguelikeSex.Female;
            _stateManager.CompleteLooks(_lookLogic);

            // The player may invent any name, this one is not a key any more.
            Assert.AreEqual("character_name.bran", character.Name);
            Assert.AreEqual(RoguelikeSex.Female, character.Sex);
            CollectionAssert.Contains(Human.Female.Portraits, character.Portrait);
        }

        [Test]
        public void CharacterOfALostRaceStillGetsAReadableName()
        {
            RoguelikeCharacterState character = Add("character_name.vera");
            character.RaceId = "Lost";
            _stateManager.CompleteLooks(_lookLogic);
            Assert.AreEqual("Вера", character.Name);
            Assert.IsNull(character.Portrait);

            // There is nothing more to do, so the profile is not saved at every start.
            Assert.IsFalse(_lookLogic.IsIncomplete(character));
            Assert.IsFalse(_lookLogic.IsIncomplete(new RoguelikeCharacterState { RaceId = "Lost", Name = "Гость" }));
        }

        [Test]
        public void ErrorInLooksDoesNotStopTheStart()
        {
            Add(null);
            bool isComplete = false;
            RoguelikeLooksInitTask task = new RoguelikeLooksInitTask(0, _stateManager, null);
            task.OnComplete += _ => isComplete = true;
            LogAssert.Expect(LogType.Error, new Regex("Looks of old characters were not completed"));
            task.Run();
            Assert.IsTrue(isComplete);
        }

        [Test]
        public void DeathScreenShowsTheName()
        {
            RoguelikeCharacterState character = Create("Гость");
            RoguelikeRaidReport report = new RoguelikeRaidReport
            {
                ClassId = "Warrior",
                CharacterLevel = 1,
                Statistics = new RoguelikeRaidStatistics(),
            };
            RoguelikeDeathInfo info = RoguelikeDeathDescriber.Create(
                character, report, _definitions, new RoguelikeItemDescriber(_definitions, _localization), _localization);
            StringAssert.StartsWith("Гость, ", info.Hero);
        }

        [Test]
        public void CardWithALostPortraitHasNoPictureAndKeepsTheText()
        {
            MainMenuView prefab = Resources.Load<MainMenuView>(MainMenuView.Path);
            MainMenuView menu = Object.Instantiate(prefab);
            try
            {
                RoguelikeCharacterCardView card = menu.GetComponentInChildren<RoguelikeCharacterCardView>(true);
                Image icon = card.transform.Find("Icon").GetComponent<Image>();
                card.Show(new RoguelikeCharacterInfo("1", "Гость", Human.Male.Portraits[0]), false);
                Assert.IsTrue(icon.enabled);

                card.Show(new RoguelikeCharacterInfo("1", "Гость", "Portraits/Nope"), false);
                Assert.IsFalse(icon.enabled);
                Assert.AreEqual("Гость", card.GetComponentInChildren<TMPro.TMP_Text>(true).text);
            }
            finally
            {
                Object.DestroyImmediate(menu.gameObject);
            }
        }

        private void AssertComplete(RoguelikeCharacterState character)
        {
            RoguelikeLookDef look = _definitions.Races[character.RaceId].FindLook(character.Sex);
            Assert.IsNotNull(look);
            CollectionAssert.Contains(look.Portraits, character.Portrait);
            StringAssert.DoesNotContain("character_name", character.Name);
            Assert.IsNotEmpty(character.Name);
        }

        private void AssertLook(RoguelikeCharacterState old, string name, RoguelikeSex sex)
        {
            RoguelikeCharacterState character = Find(old);
            Assert.AreEqual(name, character.Name);
            Assert.AreEqual(sex, character.Sex);
            AssertComplete(character);
        }

        private RoguelikeCharacterState Find(RoguelikeCharacterState old)
        {
            return Profile.FindCharacter(old.Id) ?? Profile.FindCandidate(old.Id);
        }

        private RoguelikeCharacterState Create(string name)
        {
            RoguelikeCharacterState character = new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human");
            character.Name = name;
            return character;
        }

        private RoguelikeCharacterState Add(string name)
        {
            RoguelikeCharacterState character = Create(name);
            Assert.IsTrue(_stateManager.AddCharacter(character));
            return character;
        }

        // Old files do not have these fields at all.
        private void RemoveLooksFromTheSave()
        {
            JObject json = JObject.Parse(_saves.Json);
            foreach (JObject character in json["Characters"].Concat(json["Candidates"]).Cast<JObject>())
            {
                Assert.IsTrue(character.Remove(nameof(RoguelikeCharacterState.Sex)));
                Assert.IsTrue(character.Remove(nameof(RoguelikeCharacterState.Portrait)));
            }

            _saves.Json = json.ToString();
        }

        private void LoadGame()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(_saves);
            _stateManager.Load();
            _localization = new RoguelikeLocalization(new LocalizationManager(), _definitions, _stateManager);
            Assert.IsTrue(_localization.TryInit());
            _lookLogic = new RoguelikeLookLogic(_definitions, _localization);
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            _hiring = new RoguelikeHiring(
                _definitions,
                _stateManager,
                new RoguelikeCharacterFactory(_definitions),
                calculator,
                new RoguelikeStashLogic(_definitions, new RoguelikeBackpackLogic(_definitions, calculator)),
                _lookLogic);
        }
    }
}
