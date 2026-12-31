using System;
using System.IO;
using System.Text.RegularExpressions;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeSaveManagerTests
    {
        private const string PROFILE_ID = "profile";

        private string _directory;
        private string _path;
        private RoguelikeSaveManager _saves;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Application.temporaryCachePath, "RoguelikeSaveTests", Guid.NewGuid().ToString("N"));
            _saves = new RoguelikeSaveManager(_directory);
            _path = Path.Combine(_directory, PROFILE_ID + RoguelikeSaveManager.FILE_EXTENSION);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_directory, true);
        }

        [Test]
        public void LastSaveIsLoaded()
        {
            Save("first");
            Save("second");

            Assert.AreEqual("second", Load());
            Assert.IsFalse(File.Exists(_path + RoguelikeSaveManager.TEMP_EXTENSION));
        }

        [Test]
        public void BrokenFileIsReplacedByTheBackup()
        {
            Save("first");
            Save("second");
            File.WriteAllText(_path, "{ \"PlayerId\": \"sec");

            LogAssert.Expect(LogType.Error, new Regex("is not readable"));
            Assert.AreEqual("first", Load());
        }

        [Test]
        public void BrokenFileIsKeptAsideAndDoesNotReplaceTheBackup()
        {
            Save("first");
            Save("second");
            File.WriteAllText(_path, "not json");
            File.WriteAllText(_path + RoguelikeSaveManager.CORRUPT_EXTENSION, "older");

            LogAssert.Expect(LogType.Error, new Regex("is not readable"));
            Assert.AreEqual("first", Load());
            Assert.AreEqual("not json", File.ReadAllText(_path + RoguelikeSaveManager.CORRUPT_EXTENSION));

            // The backup is good before the next save and after it.
            Assert.AreEqual("first", Load());
            Save("third");
            Assert.AreEqual("third", Load());
            File.Delete(_path);
            Assert.AreEqual("first", Load());
        }

        [Test]
        public void BrokenFileIsKeptAsideWhenTheNewerOneIsUsed()
        {
            Save("first");
            Save("second");
            File.Move(_path, _path + RoguelikeSaveManager.TEMP_EXTENSION);
            File.WriteAllText(_path, "not json");

            LogAssert.Expect(LogType.Error, new Regex("is not readable"));
            Assert.AreEqual("second", Load());
            Assert.AreEqual("second", Load());
            Assert.AreEqual("not json", File.ReadAllText(_path + RoguelikeSaveManager.CORRUPT_EXTENSION));
        }

        [Test]
        public void NewerFileIsUsedWhenTheWriteStoppedBeforeTheLastStep()
        {
            Save("first");
            Save("second");
            File.Move(_path, _path + RoguelikeSaveManager.TEMP_EXTENSION);

            Assert.AreEqual("second", Load());
        }

        [Test]
        public void RestoredNewerFileSurvivesTheNextInterruptedWrite()
        {
            Save("first");
            Save("second");
            File.Move(_path, _path + RoguelikeSaveManager.TEMP_EXTENSION);
            Assert.AreEqual("second", Load());

            // The next write starts with the temporary file and stops there.
            File.WriteAllText(_path + RoguelikeSaveManager.TEMP_EXTENSION, string.Empty);
            Assert.AreEqual("second", Load());
        }

        [Test]
        public void UnreadableSaveIsKeptAside()
        {
            File.WriteAllText(_path, "not json");

            LogAssert.Expect(LogType.Error, new Regex("is not readable"));
            Assert.IsNull(Load());
            Assert.AreEqual("not json", File.ReadAllText(_path + RoguelikeSaveManager.CORRUPT_EXTENSION));
        }

        private void Save(string playerId)
        {
            _saves.Save(PROFILE_ID, new RoguelikeProfile { PlayerId = playerId });
        }

        private string Load()
        {
            return _saves.TryLoad(PROFILE_ID, out RoguelikeProfile profile) ? profile.PlayerId : null;
        }
    }
}
