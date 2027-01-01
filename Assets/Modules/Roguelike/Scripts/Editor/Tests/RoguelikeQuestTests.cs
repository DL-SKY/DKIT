using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Raid quests: the last level, the reward and the chest.
    /// </summary>
    public sealed class RoguelikeQuestTests
    {
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeHeroLogic _logic;
        private RoguelikeRaidStarter _starter;

        private RoguelikeRaidState Raid => _stateManager.State.Raid;
        private RoguelikeCharacterState Hero => _stateManager.State.Characters[0];

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _saves = new RoguelikeMemorySaveManager();
            LoadGame();
        }

        [Test]
        public void CatalogHasNoIssues()
        {
            CollectionAssert.IsEmpty(RoguelikeDefinitionsValidation.Test());
        }

        [Test]
        public void PlayButtonDoesNotChooseTheTestRaid()
        {
            List<string> ids = new RoguelikeQuestLogic(_definitions, new RoguelikeLevelMapCache()).FindPlayableRaidIds();
            CollectionAssert.AreEquivalent(
                new[] { "Raid_ShortFind", "Raid_ShortKill", "Raid_LongFind", "Raid_LongKill" }, ids);
            CollectionAssert.DoesNotContain(ids, RoguelikeRaidDef.DEFAULT_ID);
        }

        [TestCase("Level_ShortQuest")]
        [TestCase("Level_LongQuest")]
        public void LastLevelAlwaysHasOneQuestCell(string levelId)
        {
            RoguelikeLevelGenerator generator = new RoguelikeLevelGenerator(_definitions, new RoguelikeLevelChecker());
            RoguelikeLevelDef level = _definitions.Levels[levelId];
            for (int seed = 1; seed <= 20; seed++)
            {
                RoguelikeLevel generated = generator.Generate(new RoguelikeLevelRequest(seed, level)).Level;
                Assert.IsNotNull(generated, "seed " + seed);
                Assert.AreEqual(1, generated.Rooms.Count(room => room.Type == RoguelikeRoomType.Quest), "seed " + seed);
                Assert.AreEqual(1, generated.FindCells(RoguelikeRoomSymbols.QUEST).Count, "seed " + seed);
            }
        }

        [Test]
        public void RewardIsRolledAtTheStartAndKeptAfterARestart()
        {
            Start("Raid_ShortFind", 3);
            Assert.AreEqual("FindArtifact", Raid.QuestId);
            Assert.IsNotEmpty(Raid.QuestReward);
            Assert.IsTrue(Raid.QuestReward.Exists(item => item.ItemId == "LargeExperiencePotion"));
            Assert.IsTrue(Raid.QuestReward.Exists(item => item.ItemId == "IdentifyScroll"));
            Assert.IsTrue(Raid.QuestReward.Exists(item => item.ItemId == "Gold" && item.Count == 100));
            string reward = string.Join(",", Raid.QuestReward.Select(item => item.ItemId + ":" + item.Count));

            LoadGame();
            Assert.AreEqual(reward, string.Join(",", Raid.QuestReward.Select(item => item.ItemId + ":" + item.Count)));
        }

        [Test]
        public void ArtifactOnTheLastLevelCompletesTheQuestAndPutsTheRewardChest()
        {
            Start("Raid_ShortFind", 5);
            EnterLastLevel();
            Assert.IsTrue(Raid.HasQuestTarget);
            Assert.AreEqual("QuestRelic", Raid.FindItemAt(Raid.QuestTargetCell.ToVector())?.Item.ItemId);

            PutHeroOn(Raid.QuestTargetCell.ToVector());
            Execute(RoguelikeHeroCommand.Wait);
            Assert.IsNotNull(Hero.Items.Find(item => item.ItemId == "QuestRelic"));
            Assert.IsTrue(Raid.IsQuestCompleted);
            Assert.IsTrue(Raid.HasRewardChest);
            Assert.AreEqual(1, Raid.Chests.Count(chest => chest.IsReward));
        }

        [Test]
        public void FullBackpackLeavesTheArtifactAndTheQuestOpen()
        {
            Start("Raid_ShortFind", 7);
            EnterLastLevel();
            FillBackpack();
            PutHeroOn(Raid.QuestTargetCell.ToVector());
            Execute(RoguelikeHeroCommand.Wait);

            Assert.IsNull(Hero.Items.Find(item => item.ItemId == "QuestRelic"));
            Assert.IsFalse(Raid.IsQuestCompleted);
            Assert.IsFalse(Raid.HasRewardChest);
        }

        [Test]
        public void RewardChestGivesTheSavedThingsAndDoesNotRollAgain()
        {
            Start("Raid_ShortFind", 9);
            EnterLastLevel();
            PutHeroOn(Raid.QuestTargetCell.ToVector());
            Execute(RoguelikeHeroCommand.Wait);
            Assert.IsTrue(Raid.HasRewardChest);

            FillBackpack();
            Vector2Int chestCell = Raid.RewardChestCell.ToVector();
            PutHeroBeside(chestCell);
            RoguelikeTurn turn = StepToward(chestCell);
            Assert.IsNotNull(turn.ChestItems);
            Assert.IsTrue(Raid.FindChestAt(chestCell).IsOpen);
            Assert.IsTrue(Raid.FindChestAt(chestCell).IsReward);
            Assert.IsNotEmpty(Raid.FloorItems);

            string left = string.Join(",", Raid.FindChestAt(chestCell).Items.Select(item => item.ItemId));
            LoadGame();
            Assert.AreEqual(left, string.Join(",", Raid.FindChestAt(chestCell).Items.Select(item => item.ItemId)));
        }

        [Test]
        public void BossDeathCompletesTheKillQuest()
        {
            Start("Raid_ShortKill", 11);
            EnterLastLevel();
            RoguelikeEnemyState boss = Raid.Enemies.Find(enemy => enemy.EnemyId == "QuestBoss");
            Assert.IsNotNull(boss);
            Raid.MissCount = 2;
            boss.Health = 1;
            PutHeroBeside(boss.Cell.ToVector());
            Face(boss.Cell.ToVector());
            Execute(RoguelikeHeroCommand.StepForward);

            Assert.IsTrue(Raid.IsQuestCompleted);
            Assert.IsTrue(Raid.HasRewardChest);
        }

        [Test]
        public void ComingHomeRemovesTheArtifact()
        {
            Start("Raid_ShortFind", 13);
            EnterLastLevel();
            PutHeroOn(Raid.QuestTargetCell.ToVector());
            Execute(RoguelikeHeroCommand.Wait);
            Assert.IsNotNull(Hero.Items.Find(item => item.ItemId == "QuestRelic"));
            int kept = Hero.Items.Count - 1;

            Assert.IsTrue(_stateManager.FinishRaid(null, _definitions));
            Assert.IsNull(_stateManager.State.Raid);
            Assert.IsNull(Hero.Items.Find(item => item.ItemId == "QuestRelic"));
            Assert.AreEqual(kept, Hero.Items.Count);
        }

        [Test]
        public void RewardChestIsNotPlacedOnTheEntranceOrTheDescent()
        {
            Start("Raid_ShortKill", 17);
            EnterLastLevel();
            RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(Raid.Level);
            Vector2Int entrance = level.FindCells(RoguelikeRoomSymbols.ENTRANCE)[0];
            Vector2Int descent = level.FindCells(RoguelikeRoomSymbols.DESCENT)[0];
            PutHeroBeside(entrance);
            Face(entrance);

            RoguelikeEnemyState boss = Raid.Enemies.Find(enemy => enemy.EnemyId == "QuestBoss");
            Assert.IsNotNull(boss);
            Vector2Int besideBoss = FreeCellBeside(Raid.Hero.Cell.ToVector(), entrance);
            boss.Cell = RoguelikeCellState.From(besideBoss);
            Face(besideBoss);
            Raid.MissCount = 2;
            boss.Health = 1;
            Execute(RoguelikeHeroCommand.StepForward);

            Assert.IsTrue(Raid.HasRewardChest);
            Vector2Int chest = Raid.RewardChestCell.ToVector();
            Assert.AreNotEqual(RoguelikeRoomSymbols.ENTRANCE, level.GetSymbol(chest));
            Assert.AreNotEqual(RoguelikeRoomSymbols.DESCENT, level.GetSymbol(chest));
            Assert.AreNotEqual(entrance, chest);
            Assert.AreNotEqual(descent, chest);
        }

        private Vector2Int FreeCellBeside(Vector2Int hero, Vector2Int forbidden)
        {
            RoguelikeLevelMap map = new RoguelikeLevelMap(RoguelikeLevelStateMapper.ToLevel(Raid.Level));
            foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
            {
                Vector2Int cell = hero + direction;
                if (cell != forbidden && map.IsWalkable(cell) && Raid.FindEnemyAt(cell) == null)
                    return cell;
            }

            Assert.Fail("No free cell beside " + hero);
            return hero;
        }

        private void Start(string raidId, int seed)
        {
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human"));
            Assert.IsTrue(_starter.TryStart(Hero.Id, raidId, seed));
        }

        private void EnterLastLevel()
        {
            RoguelikeRaidLevelFactory factory = RoguelikeTestLevels.CreateLevelFactory(_definitions);
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            RoguelikeCharacterStats stats = calculator.Calculate(Hero);
            RoguelikeRandom random = RoguelikeRandom.FromState(Raid.RandomState);
            RoguelikeRaidState next = factory.CreateWithAnySeed(Raid.RaidId, 2, random.Next(int.MaxValue), random, stats.Stats.Luck);
            Assert.IsNotNull(next);
            Assert.IsTrue(_stateManager.EnterLevel(next, stats, new RoguelikeRaidChoice()));
        }

        private void PutHeroOn(Vector2Int cell)
        {
            Raid.Hero.Cell = RoguelikeCellState.From(cell);
        }

        private void PutHeroBeside(Vector2Int cell)
        {
            foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
            {
                Vector2Int beside = cell - direction;
                if (new RoguelikeLevelMap(RoguelikeLevelStateMapper.ToLevel(Raid.Level)).IsWalkable(beside)
                    && Raid.FindEnemyAt(beside) == null)
                {
                    Raid.Hero.Cell = RoguelikeCellState.From(beside);
                    Raid.Hero.Facing = DirectionTo(beside, cell);
                    return;
                }
            }

            Assert.Fail("No free cell beside " + cell);
        }

        private void Face(Vector2Int target)
        {
            Raid.Hero.Facing = DirectionTo(Raid.Hero.Cell.ToVector(), target);
        }

        private RoguelikeTurn StepToward(Vector2Int target)
        {
            Face(target);
            return Execute(RoguelikeHeroCommand.StepForward);
        }

        private static RoguelikeDirection DirectionTo(Vector2Int from, Vector2Int to)
        {
            Vector2Int offset = to - from;
            for (int i = 0; i < RoguelikeGridPaths.DIRECTIONS.Count; i++)
            {
                if (RoguelikeGridPaths.DIRECTIONS[i] == offset)
                    return (RoguelikeDirection)i;
            }

            return RoguelikeDirection.North;
        }

        private void FillBackpack()
        {
            RoguelikeCharacterStats stats = new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
            while (stats.BackpackUsed < stats.BackpackSize)
            {
                Hero.Items.Add(new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = "Dagger", Count = 1 });
                stats = new RoguelikeCharacterCalculator(_definitions).Calculate(Hero);
            }
        }

        private RoguelikeTurn Execute(RoguelikeHeroCommand command)
        {
            Assert.IsTrue(_logic.TryExecute(new RoguelikeHeroAction(command), out RoguelikeTurn turn));
            return turn;
        }

        private void LoadGame()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(_saves);
            _stateManager.Load();
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(_definitions);
            _starter = new RoguelikeRaidStarter(
                _stateManager,
                calculator,
                new RoguelikeEnemyFactory(_definitions),
                RoguelikeTestLevels.CreateLevelFactory(_definitions),
                new RoguelikeQuestLogic(_definitions, new RoguelikeLevelMapCache()));
        }
    }
}
