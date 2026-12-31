using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Icons of statuses and of the states of an enemy.
    /// </summary>
    public sealed class RoguelikeSignTests
    {
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeLocalization _localization;
        private RoguelikeSignDescriber _describer;

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            RoguelikeStatusLogic statusLogic = new RoguelikeStatusLogic(_definitions);
            _localization = RoguelikeTestLevels.CreateLocalization(_definitions);
            _describer = new RoguelikeSignDescriber(
                _definitions, new RoguelikeEnemyLogic(_definitions, statusLogic, new RoguelikeEnemyFightLogic(statusLogic)), _localization);
        }

        [Test]
        public void StatusHasTheTurnsLeftAndTheNumbersOfItsDefinition()
        {
            RoguelikeStatusDef burning = _definitions.Statuses["Burning"];
            burning.Damage = "7";
            burning.ArmorClass = -4;
            RoguelikeEnemyState slime = RoguelikeTestLevels.CreateEnemy(1, 2, 2);
            slime.Statuses.Add(new RoguelikeStatusState { StatusId = "Burning", TurnsLeft = 2 });
            slime.Statuses.Add(new RoguelikeStatusState { StatusId = "Gone", TurnsLeft = 2 });

            RoguelikeSign sign = _describer.GetStatusSigns(slime).Single();
            Assert.AreEqual(2, sign.TurnsLeft);
            Assert.AreEqual("Горит", sign.Name);
            foreach (string part in new[] { _localization.Get(burning.Description), "7.", "-4.", "ходов: 2." })
                StringAssert.Contains(part, sign.Text);
        }

        [Test]
        public void UrgentStatesOfAnEnemyGoFirst()
        {
            RoguelikeEnemyState wolf = RoguelikeTestLevels.CreateEnemy(1, 2, 2, RoguelikeEnemyMood.Chasing, "Wolf");
            wolf.ChaseTurns = _definitions.Enemies["Wolf"].ExtraActionEvery - 1;
            wolf.Statuses.Add(new RoguelikeStatusState { StatusId = "StunImmunity", TurnsLeft = 1 });

            List<RoguelikeSign> signs = _describer.GetEnemySigns(wolf);
            CollectionAssert.AreEqual(new[] { "DoubleAction", "StunImmunity", "Chasing" }, signs.Select(sign => sign.Id));
            Assert.IsFalse(signs.Last().IsOverHead);

            // A strike is the whole turn.
            wolf.StrikeCell = new RoguelikeCellState { X = 3, Y = 2 };
            CollectionAssert.AreEqual(new[] { "Strike", "StunImmunity", "Chasing" }, _describer.GetEnemySigns(wolf).Select(sign => sign.Id));
        }

        [Test]
        public void StunnedWolfDoesNotPromiseTwoActions()
        {
            RoguelikeEnemyState wolf = RoguelikeTestLevels.CreateEnemy(1, 2, 2, RoguelikeEnemyMood.Chasing, "Wolf");
            wolf.ChaseTurns = _definitions.Enemies["Wolf"].ExtraActionEvery - 1;
            wolf.Statuses.Add(new RoguelikeStatusState { StatusId = "Stun", TurnsLeft = 1 });
            CollectionAssert.AreEqual(new[] { "Stun", "Chasing" }, _describer.GetEnemySigns(wolf).Select(sign => sign.Id));
        }

        [Test]
        public void StunCountsActionsAndTellsWhatComesNext()
        {
            RoguelikeEnemyState slime = RoguelikeTestLevels.CreateEnemy(1, 2, 2);
            slime.Statuses.Add(new RoguelikeStatusState { StatusId = "Stun", TurnsLeft = 2 });
            string text = _describer.GetStatusSigns(slime).Single().Text;
            StringAssert.Contains("действий: 2.", text);
            StringAssert.Contains("не оглушить, ходов: 5.", text);
            StringAssert.Contains("+4", _describer.GetGuardSign(4).Text);
        }

        [TestCase(RoguelikeEnemyMood.Asleep, "Asleep", true)]
        [TestCase(RoguelikeEnemyMood.OnGuard, "OnGuard", false)]
        [TestCase(RoguelikeEnemyMood.Chasing, "Chasing", false)]
        public void EveryMoodHasASign(RoguelikeEnemyMood mood, string id, bool isOverHead)
        {
            RoguelikeSign sign = _describer.GetEnemySigns(RoguelikeTestLevels.CreateEnemy(1, 2, 2, mood)).Single();
            Assert.AreEqual(id, sign.Id);
            Assert.AreEqual(isOverHead, sign.IsOverHead);
        }

        [TestCase(RoguelikeSignDescriber.ASLEEP_SPRITE)]
        [TestCase(RoguelikeSignDescriber.ON_GUARD_SPRITE)]
        [TestCase(RoguelikeSignDescriber.CHASING_SPRITE)]
        [TestCase(RoguelikeSignDescriber.STRIKE_SPRITE)]
        [TestCase(RoguelikeSignDescriber.DOUBLE_ACTION_SPRITE)]
        [TestCase(RoguelikeSignDescriber.GUARD_SPRITE)]
        [TestCase(RoguelikeSignDescriber.SKIP_SPRITE)]
        [TestCase(RoguelikeSignDescriber.RAGE_SPRITE)]
        public void IconExists(string path)
        {
            Assert.IsNotNull(Resources.Load<Sprite>(path));
        }

        [Test]
        public void StatusWithoutAnIconOrADescriptionIsReported()
        {
            RoguelikeStatusDef burning = _definitions.Statuses["Burning"];
            burning.Sprite = "Nope";
            burning.Description = " ";
            List<string> issues = new List<string>();
            RoguelikeSkillsValidation.CheckStatus(burning, _definitions.Statuses, issues);
            Assert.AreEqual(2, issues.Count, string.Join("\n", issues));
        }
    }
}
