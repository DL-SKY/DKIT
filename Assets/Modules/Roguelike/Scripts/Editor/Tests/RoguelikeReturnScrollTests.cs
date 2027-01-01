using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// The scroll of return: loot, the turn, going home and death after the enemies answer.
    /// </summary>
    public sealed class RoguelikeReturnScrollTests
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
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human"));
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
        }

        [Test]
        public void EveryLevelHasTheScrollWithTheSameWeightAsHolyWater()
        {
            Assert.AreEqual(99, _definitions.Items["ReturnScroll"].StackSize);
            Assert.AreEqual(RoguelikeActivationKind.Return, _definitions.Items["ReturnScroll"].Activation.Kind);
            foreach (RoguelikeLevelDef level in _definitions.Levels.Values)
            {
                Assert.AreEqual(
                    level.Loot.Items.Single(item => item.Id == "HolyWater").Weight,
                    level.Loot.Items.Single(item => item.Id == "ReturnScroll").Weight,
                    level.Id);
            }
        }

        [Test]
        public void ReadingTheScrollTakesTheHeroHomeWithEverything()
        {
            StartRaid();
            Raid.Gold = 17;
            RoguelikeItemState scroll = Give("ReturnScroll", 3);
            Give("QuestRelic");
            int kept = Hero.Items.Count - 1;

            RoguelikeTurn turn = Execute(scroll);

            Assert.AreEqual(RoguelikeHeroMoveKind.Return, turn.Move.Kind);
            Assert.AreEqual(RoguelikeTurnEventKind.HeroReturned, turn.Events.Last().Kind);
            Assert.IsNull(_stateManager.State.Raid);
            Assert.AreEqual(17, _stateManager.State.Gold);
            Assert.AreEqual(2, Hero.FindItem(scroll.Uid).Count);
            Assert.IsNull(Hero.Items.Find(item => item.ItemId == "QuestRelic"));
            Assert.AreEqual(kept, Hero.Items.Count);
            Assert.IsTrue(_stateManager.State.Reports.Last().IsHome);
        }

        [Test]
        public void EnemiesAnswerFirstAndADeadHeroDoesNotGoHome()
        {
            _definitions.Enemies["Slime"].StrongDamage = "100";
            StartRaid();
            string heroId = Hero.Id;
            Raid.Hero.Health = 1;
            Vector2Int cell = Raid.Hero.Cell.ToVector();
            RoguelikeEnemyState slime = RoguelikeTestLevels.CreateEnemy(1, cell.x + 1, cell.y, RoguelikeEnemyMood.Chasing);
            slime.StrikeCell = Raid.Hero.Cell;
            Raid.Enemies.Add(slime);
            RoguelikeItemState scroll = Give("ReturnScroll");

            RoguelikeTurn turn = Execute(scroll);

            Assert.AreEqual(RoguelikeTurnEventKind.HeroDied, turn.Events.Last().Kind);
            Assert.IsNull(_stateManager.State.Raid);
            Assert.IsFalse(_stateManager.State.Characters.Exists(character => character.Id == heroId));
            Assert.IsFalse(_stateManager.State.Reports.Last().IsHome);
        }

        [Test]
        public void AStunnedHeroDoesNotReadTheScroll()
        {
            StartRaid();
            Raid.Hero.Statuses.Add(new RoguelikeStatusState { StatusId = "Stun", TurnsLeft = 1 });
            RoguelikeItemState scroll = Give("ReturnScroll");

            RoguelikeTurn turn = Execute(scroll);

            Assert.AreEqual(RoguelikeHeroMoveKind.Wait, turn.Move.Kind);
            Assert.IsNotNull(Raid);
            Assert.AreEqual(1, Hero.FindItem(scroll.Uid).Count);
        }

        [Test]
        public void TheScrollIsNotAppliedAtHome()
        {
            Assert.IsFalse(RoguelikeItemUse.NeedsTarget(_definitions.Items["ReturnScroll"]));
        }

        [Test]
        public void FoundScrollsJoinTheSameStack()
        {
            StartRaid();
            Give("ReturnScroll", 2);
            RoguelikeBackpackLogic backpack = new RoguelikeBackpackLogic(
                _definitions, new RoguelikeCharacterCalculator(_definitions));
            RoguelikeItemState found = new RoguelikeItemState
            {
                Uid = RoguelikeItemState.CreateUid(),
                ItemId = "ReturnScroll",
                Count = 3,
            };

            Assert.AreEqual(3, backpack.Take(Hero, found));
            Assert.AreEqual(1, Hero.Items.Count(item => item.ItemId == "ReturnScroll"));
            Assert.AreEqual(5, Hero.Items.Find(item => item.ItemId == "ReturnScroll").Count);
        }

        private void StartRaid()
        {
            Assert.IsTrue(_stateManager.StartRaid(RoguelikeTestLevels.CreateRaid(Hero.Id, new List<RoguelikeEnemyState>(), HALL)));
        }

        private RoguelikeItemState Give(string itemId, int count = 1)
        {
            RoguelikeItemState item = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = count };
            Hero.Items.Add(item);
            return item;
        }

        private RoguelikeTurn Execute(RoguelikeItemState item)
        {
            Assert.IsTrue(_logic.TryExecute(new RoguelikeHeroAction(RoguelikeHeroCommand.Return, itemUid: item.Uid), out RoguelikeTurn turn));
            Assert.AreNotEqual(RoguelikeHeroMoveKind.Blocked, turn.Move.Kind);
            return turn;
        }
    }
}
