using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Modules.Localization.Scripts.Implementation;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.State;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Every text the player sees is in the tables, and the tables have nothing else.
    /// </summary>
    public sealed class RoguelikeTextsTests
    {
        private const string GAME_CODE = "Modules/Roguelike/Scripts/Implementation";
        private const string WINDOWS_CODE = "Modules/Windows/Scripts/Implementation/Roguelike";
        private const string WINDOWS_PREFABS = "Assets/Modules/Windows/Resources/Prefabs/Views/Roguelike";

        // The report for the developers: testers copy it and send it, the windows do not show it.
        private const string REPORT_FILE = "RoguelikeStatisticsText.cs";

        // The name of the game is shown before the language is known.
        private const string GAME_NAME = "ROGUELIKE";

        private RoguelikeDefinitionsManager _definitions;

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
        }

        [Test]
        public void TablesHaveExactlyTheUsedKeys()
        {
            List<string> used = FindConstants().Select(field => (string)field.GetRawConstantValue()).Concat(FindDefinitionKeys()).ToList();
            CollectionAssert.AllItemsAreUnique(used);
            foreach (KeyValuePair<SystemLanguage, string> language in _definitions.LocalizationSettings.LanguageFolders)
            {
                Dictionary<string, string> table = LoadTable(language.Value);
                CollectionAssert.IsEmpty(used.Except(table.Keys), $"{language.Key}: missing");
                CollectionAssert.IsEmpty(table.Keys.Except(used), $"{language.Key}: not used");
                CollectionAssert.IsEmpty(table.Where(pair => string.IsNullOrWhiteSpace(pair.Value)).Select(pair => pair.Key), $"{language.Key}: empty");
            }
        }

        [Test]
        public void EveryConstantIsUsedInCode()
        {
            string code = string.Join("\n", FindSources().Select(File.ReadAllText));
            CollectionAssert.IsEmpty(FindConstants()
                .Select(field => field.Name)
                .Where(name => !Regex.IsMatch(code, $@"\b{nameof(RoguelikeTextKeys)}\.{name}\b")));
        }

        [Test]
        public void TranslationsHaveTheSamePlaceholders()
        {
            List<Dictionary<string, string>> tables = _definitions.LocalizationSettings.LanguageFolders.Values.Select(LoadTable).ToList();
            foreach (KeyValuePair<string, string> text in tables[0])
            {
                foreach (Dictionary<string, string> table in tables.Skip(1))
                    CollectionAssert.AreEquivalent(FindPlaceholders(text.Value), FindPlaceholders(table[text.Key]), text.Key);
            }
        }

        [Test]
        public void EnglishTableHasNoRussianLetters()
        {
            string folder = _definitions.LocalizationSettings.LanguageFolders[SystemLanguage.English];
            CollectionAssert.IsEmpty(LoadTable(folder).Where(pair => Regex.IsMatch(pair.Value, @"\p{IsCyrillic}")).Select(pair => pair.Key));
        }

        [Test]
        public void CodeHasNoTextsForThePlayer()
        {
            List<string> found = new List<string>();
            foreach (string path in FindSources().Where(path => Path.GetFileName(path) != REPORT_FILE))
            {
                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++)
                {
                    // Letters of any language set right to a label, or Russian letters in any string.
                    if (Regex.IsMatch(lines[i], "\"[^\"]*\\p{IsCyrillic}") || Regex.IsMatch(lines[i], "\\.text = \\$?\"[^\"{]*\\p{L}"))
                        found.Add($"{Path.GetFileName(path)}:{i + 1} {lines[i].Trim()}");
                }
            }

            CollectionAssert.IsEmpty(found);
        }

        [Test]
        public void PrefabsHaveNoTextsForThePlayer()
        {
            List<string> found = new List<string>();
            string[] prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { WINDOWS_PREFABS });
            Assert.IsNotEmpty(prefabs);
            foreach (string path in prefabs.Select(AssetDatabase.GUIDToAssetPath))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                found.AddRange(prefab.GetComponentsInChildren<TMP_Text>(true)
                    .Where(label => label.text != GAME_NAME && label.text.Any(char.IsLetter))
                    .Select(label => $"{prefab.name}/{label.transform.parent.name}/{label.name}: {label.text}"));
            }

            CollectionAssert.IsEmpty(found);
        }

        [Test]
        public void CharacterOlderThanTheLocalizationKeepsTheName()
        {
            RoguelikeItemDescriber describer = new RoguelikeItemDescriber(_definitions, RoguelikeTestLevels.CreateLocalization(_definitions));
            RoguelikeCharacterState character = new RoguelikeCharacterState { RaceId = "Human", Name = "Олаф" };
            Assert.AreEqual("Олаф", describer.GetCharacterName(character));

            character.Name = "character_name.bran";
            Assert.AreEqual("Бран", describer.GetCharacterName(character));

            character.Name = null;
            Assert.IsNull(describer.GetCharacterName(character));
        }

        private IEnumerable<string> FindDefinitionKeys()
        {
            return _definitions.Classes.Values.Select(definition => definition.Name)
                .Concat(_definitions.Enemies.Values.Select(definition => definition.Name))
                .Concat(_definitions.Items.Values.Select(definition => definition.Name))
                .Concat(_definitions.Races.Values.SelectMany(definition => definition.Names))
                .Concat(_definitions.Perks.Values.SelectMany(definition => new[] { definition.Name, definition.Description }))
                .Concat(_definitions.Skills.Values.SelectMany(definition => new[] { definition.Name, definition.Description }))
                .Concat(_definitions.Statuses.Values.SelectMany(definition => new[] { definition.Name, definition.Description }));
        }

        private static IEnumerable<FieldInfo> FindConstants()
        {
            return typeof(RoguelikeTextKeys).GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => field.IsLiteral);
        }

        private static IEnumerable<string> FindSources()
        {
            return new[] { GAME_CODE, WINDOWS_CODE }
                .SelectMany(folder => Directory.GetFiles(Path.Combine(Application.dataPath, folder), "*.cs", SearchOption.AllDirectories));
        }

        private static Dictionary<string, string> LoadTable(string folder)
        {
            TextAsset asset = Resources.Load<TextAsset>(string.Format(LocalizationManager.LANGUAGE_RESOURCE_PATTERN, folder));
            return JObject.Parse(asset.text)["Locals"].ToObject<Dictionary<string, string>>();
        }

        private static List<string> FindPlaceholders(string text)
        {
            return Regex.Matches(text, @"\{\d+\}").Cast<Match>().Select(match => match.Value).Distinct().ToList();
        }
    }
}
