using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Sight, chase, secret walls, the map and the way down.
    /// </summary>
    public sealed class RoguelikeChaseTests
    {
        private static readonly string[] HALL =
        {
            "########",
            "#<.....#",
            "#......#",
            "########",
        };

        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeMemorySaveManager _saves;
        private RoguelikeStateManager _stateManager;
        private RoguelikeHeroLogic _logic;
        private RoguelikeRaidTravel _travel;

        private RoguelikeRaidState Raid => _stateManager.State.Raid;
        private RoguelikeEnemyState Enemy => Raid.Enemies[0];

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _definitions.Enemies["Slime"].SightRange = 5;
            _saves = new RoguelikeMemorySaveManager();
            LoadGame();
            _stateManager.AddCharacter(new RoguelikeCharacterFactory(_definitions).Create("Warrior", "Human"));
        }

        [Test]
        public void SightIsTheSameInBothDirectionsAndStopsAtWalls()
        {
            RoguelikeLevelMap map = new RoguelikeLevelMap(RoguelikeTestLevels.Create(
                "#########",
                "#<..#...#",
                "#.#.....#",
                "#...#...#",
                "#########"));
            RoguelikeRaidState raid = RoguelikeTestLevels.CreateRaid("1", new List<RoguelikeEnemyState>());
            List<Vector2Int> cells = new List<Vector2Int>();
            for (int y = 0; y < map.Level.Height; y++)
            {
                for (int x = 0; x < map.Level.Width; x++)
                {
                    if (map.IsWalkable(new Vector2Int(x, y)))
                        cells.Add(new Vector2Int(x, y));
                }
            }

            foreach (Vector2Int from in cells)
            {
                foreach (Vector2Int to in cells)
                    Assert.AreEqual(map.CanSee(raid, from, to, 9), map.CanSee(raid, to, from, 9), $"{from} {to}");
            }

            Assert.IsFalse(map.CanSee(raid, new Vector2Int(3, 1), new Vector2Int(5, 1), 9));
            Assert.IsTrue(map.CanSee(raid, new Vector2Int(3, 2), new Vector2Int(6, 2), 9));
            Assert.IsFalse(map.CanSee(raid, new Vector2Int(3, 2), new Vector2Int(6, 2), 2));
        }

        [Test]
        public void GuardNoticesThenComesAndAttacks()
        {
            StartRaid(HALL, RoguelikeTestLevels.CreateEnemy(1, 4, 1, RoguelikeEnemyMood.OnGuard));

            Assert.AreEqual(RoguelikeTurnEventKind.EnemyNoticed, Wait().Events.Single().Kind);
            Assert.AreEqual(new Vector2Int(4, 1), Enemy.Cell.ToVector());
            Assert.AreEqual(RoguelikeTurnEventKind.EnemyMoved, Wait().Events.Single().Kind);
            Wait();
            Assert.AreEqual(new Vector2Int(2, 1), Enemy.Cell.ToVector());
            Assert.That(Wait().Events.Single().Kind,
                Is.EqualTo(RoguelikeTurnEventKind.HeroDamaged).Or.EqualTo(RoguelikeTurnEventKind.EnemyMissed));
        }

        [Test]
        public void FarGuardDoesNotNotice()
        {
            _definitions.Enemies["Slime"].SightRange = 3;
            StartRaid(HALL, RoguelikeTestLevels.CreateEnemy(1, 5, 1, RoguelikeEnemyMood.OnGuard));
            CollectionAssert.IsEmpty(Wait().Events);
        }

        [Test]
        public void EnemiesStandInAQueueInACorridor()
        {
            StartRaid(new[] { "########", "#<.....#", "########" },
                RoguelikeTestLevels.CreateEnemy(1, 5, 1, RoguelikeEnemyMood.Chasing),
                RoguelikeTestLevels.CreateEnemy(2, 6, 1, RoguelikeEnemyMood.Chasing));
            for (int i = 0; i < 8; i++)
                Wait();

            Assert.AreEqual(new Vector2Int(2, 1), Raid.Enemies[0].Cell.ToVector());
            Assert.AreEqual(new Vector2Int(3, 1), Raid.Enemies[1].Cell.ToVector());
        }

        [Test]
        public void LastInTheQueueWaitsEvenWhenItActsFirst()
        {
            // The hero is around the corner, so nobody sees him.
            StartRaid(new[] { "########", "#<#....#", "#.#.####", "#......#", "########" },
                RoguelikeTestLevels.CreateEnemy(1, 5, 1, RoguelikeEnemyMood.Chasing),
                RoguelikeTestLevels.CreateEnemy(2, 4, 1, RoguelikeEnemyMood.Chasing));
            foreach (RoguelikeEnemyState enemy in Raid.Enemies)
                enemy.LastSeen = new RoguelikeCellState { X = 3, Y = 3 };

            Wait();
            Assert.AreEqual(new Vector2Int(5, 1), Raid.Enemies[0].Cell.ToVector());
            Assert.AreEqual(0, Raid.Enemies[0].SearchCount);
            Wait();
            Assert.AreEqual(new Vector2Int(4, 1), Raid.Enemies[0].Cell.ToVector());
        }

        [Test]
        public void EnemyDoesNotRunAroundTheLevelInsteadOfTheQueue()
        {
            StartRaid(new[] { "############", "#<.........#", "#.########.#", "#.########.#", "#..........#", "############" },
                RoguelikeTestLevels.CreateEnemy(1, 2, 1, RoguelikeEnemyMood.Chasing),
                RoguelikeTestLevels.CreateEnemy(2, 3, 1, RoguelikeEnemyMood.Chasing));
            for (int i = 0; i < 3; i++)
                Wait();

            Assert.AreEqual(new Vector2Int(3, 1), Raid.Enemies[1].Cell.ToVector());
        }

        [Test]
        public void RestartInTheMiddleOfTheChaseChangesNothing()
        {
            StartRaid(new[] { "#########", "#<#.....#", "#.#.#####", "#.......#", "#########" },
                RoguelikeTestLevels.CreateEnemy(1, 7, 1, RoguelikeEnemyMood.Chasing));
            Enemy.LastSeen = new RoguelikeCellState { X = 6, Y = 1 };
            Wait();
            Wait();
            string before = _saves.Json;
            Wait();
            Wait();
            string expected = _saves.Json;

            _saves.Json = before;
            LoadGame();
            Wait();
            Wait();
            Assert.AreEqual(expected, _saves.Json);
        }

        [Test]
        public void LostHeroIsSearchedAndForgotten()
        {
            StartRaid(
                new[]
                {
                    "#########",
                    "#<#.....#",
                    "#.#.#####",
                    "#.......#",
                    "#########",
                },
                RoguelikeTestLevels.CreateEnemy(1, 7, 1, RoguelikeEnemyMood.Chasing));
            Enemy.LastSeen = new RoguelikeCellState { X = 5, Y = 1 };

            Wait();
            Wait();
            Assert.AreEqual(new Vector2Int(5, 1), Enemy.Cell.ToVector());
            Assert.AreEqual(RoguelikeEnemyMood.Chasing, Enemy.Mood);
            for (int i = 0; i < _definitions.Enemies["Slime"].SearchTurns + 1; i++)
                Wait();

            Assert.AreEqual(RoguelikeEnemyMood.OnGuard, Enemy.Mood);
            Assert.IsNull(Enemy.LastSeen);
        }

        [Test]
        public void ClosedDoorHidesTheHeroAndAnOpenOneDoesNot()
        {
            RoguelikeLevel level = new RoguelikeLevel(
                new List<string> { "#######", "#<.+..#", "#######" },
                new List<RoguelikeLevelRoom> { new RoguelikeLevelRoom("Test", RoguelikeRoomType.Start, 0, new RectInt(0, 0, 4, 3)) },
                new List<RoguelikeLevelConnection>());
            RoguelikeLevelMap map = new RoguelikeLevelMap(level);
            RoguelikeRaidState raid = RoguelikeTestLevels.CreateRaid("1", new List<RoguelikeEnemyState>(), "#######", "#<.+..#", "#######");
            Vector2Int left = new Vector2Int(2, 1);
            Vector2Int right = new Vector2Int(4, 1);

            Assert.IsTrue(map.IsDoor(new Vector2Int(3, 1)));
            Assert.IsFalse(map.CanSee(raid, left, right, 5));
            raid.Hero.Cell = new RoguelikeCellState { X = 3, Y = 1 };
            Assert.IsTrue(map.CanSee(raid, left, right, 5));
        }

        [Test]
        public void SecretWallOpensOnceAndShowsWhatIsBehind()
        {
            StartRaid(new[] { "######", "#<S.i#", "######" });
            Raid.Hero.Facing = RoguelikeDirection.East;
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Execute(RoguelikeHeroCommand.StepForward).Move.Kind);
            Assert.IsTrue(_logic.CanOpenWall());

            Assert.AreEqual(RoguelikeTurnEventKind.WallOpened, Execute(RoguelikeHeroCommand.OpenWall).Events.Single().Kind);

            Assert.AreEqual(1, Raid.TurnCount);
            Assert.AreEqual("#<..i#", Raid.Level.Rows[1]);
            Assert.IsTrue(RoguelikeExploration.IsKnown(Raid.Level, new Vector2Int(4, 1)));
            Assert.IsFalse(_logic.CanOpenWall());
            Assert.AreEqual(RoguelikeHeroMoveKind.Step, Execute(RoguelikeHeroCommand.StepForward).Move.Kind);
        }

        [Test]
        public void NewLevelShowsItsFirstRoomWithoutSecrets()
        {
            RoguelikeRaidState raid = RoguelikeTestLevels.CreateLevelFactory(_definitions)
                .Create(RoguelikeRaidDef.DEFAULT_ID, 1, 5, new RoguelikeRandom(1));
            RoguelikeLevelMap map = new RoguelikeLevelMap(RoguelikeLevelStateMapper.ToLevel(raid.Level));
            RoguelikeLevelRoom start = map.Level.Rooms.First(room => room.Type == RoguelikeRoomType.Start);

            int known = 0;
            int walkable = 0;
            for (int y = 0; y < map.Level.Height; y++)
            {
                for (int x = 0; x < map.Level.Width; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    walkable += map.IsWalkable(cell) ? 1 : 0;
                    known += RoguelikeExploration.IsKnown(raid.Level, cell) ? 1 : 0;
                    if (start.Bounds.Contains(cell))
                        Assert.AreEqual(map.IsWalkable(cell), RoguelikeExploration.IsKnown(raid.Level, cell), cell.ToString());
                }
            }

            Assert.Less(known, walkable);
        }

        [Test]
        public void HeroGoesThroughAllLevelsAndComesHome()
        {
            RoguelikeRaidLevelFactory factory = RoguelikeTestLevels.CreateLevelFactory(_definitions);
            RoguelikeRaidState first = factory.Create(RoguelikeRaidDef.DEFAULT_ID, 1, 5, new RoguelikeRandom(1));
            first.CharacterId = _stateManager.State.Characters[0].Id;
            first.Hero.Health = 20;
            _stateManager.StartRaid(first);
            Assert.IsFalse(_travel.TryDescend());

            for (int depth = 2; depth <= 5; depth++)
            {
                PlaceAtDescent();
                Assert.IsFalse(_travel.TryLeave());
                Assert.IsTrue(_travel.TryDescend());
                Assert.AreEqual(depth, Raid.Depth);
                Assert.AreEqual($"Level_0{depth}", Raid.Level.LevelId);
                Assert.AreEqual(20, Raid.Hero.Health);
                Assert.AreEqual(depth - 1, Raid.TurnCount);
            }

            PlaceAtDescent();
            Assert.IsFalse(_travel.TryDescend());
            Assert.IsTrue(_travel.TryLeave());
            Assert.IsNull(JsonConvert.DeserializeObject<RoguelikeProfile>(_saves.Json).Raid);
            Assert.AreEqual(1, _stateManager.State.Characters.Count);
        }

        [Test]
        public void RestartBeforeTheDescentGivesTheSameLevel()
        {
            StartRaid(new[] { "####", "#<>#", "####" });
            PlaceAtDescent();
            _stateManager.Save();
            string before = _saves.Json;
            _travel.TryDescend();
            string expected = _saves.Json;

            _saves.Json = before;
            LoadGame();
            _travel.TryDescend();
            // Numbers of things are unique in the whole world, everything else is the same.
            Assert.AreEqual(HideUids(expected), HideUids(_saves.Json));
        }

        [Test]
        public void WalkingStopsWhenAnEnemyComesIntoSight()
        {
            StartRaid(new[] { "#####", "#<..#", "###.#", "#...#", "#####" }, RoguelikeTestLevels.CreateEnemy(1, 1, 3));
            Raid.Hero.Facing = RoguelikeDirection.East;

            Assert.IsFalse(Execute(RoguelikeHeroCommand.StepForward).StopsWalking);
            Assert.IsFalse(Execute(RoguelikeHeroCommand.StepForward).StopsWalking);
            Assert.IsTrue(Execute(RoguelikeHeroCommand.StepRight).StopsWalking);
            Assert.IsFalse(Execute(RoguelikeHeroCommand.StepRight).StopsWalking);
        }

        [TestCase(1, 0, false, false, false)]
        [TestCase(3, 1, false, false, false)]
        [TestCase(1, 1, false, true, false)]
        [TestCase(0, -2, true, false, false)]
        [TestCase(-2, 1, false, false, true)]
        public void EnemyOutOfTheFrameIsMarked(int ahead, int right, bool isLeft, bool isRight, bool isBehind)
        {
            // The hero looks to the east, so the right side is the south.
            RoguelikeCreatureState hero = new RoguelikeCreatureState { Facing = RoguelikeDirection.East };
            RoguelikeSideMarkers markers = RoguelikeSideMarkers.Find(
                hero, new[] { RoguelikeTestLevels.CreateEnemy(1, ahead, right, RoguelikeEnemyMood.Chasing) });

            Assert.AreEqual((isLeft, isRight, isBehind), (markers.IsLeft, markers.IsRight, markers.IsBehind));
        }

        private void StartRaid(string[] rows, params RoguelikeEnemyState[] enemies)
        {
            Assert.IsTrue(_stateManager.StartRaid(
                RoguelikeTestLevels.CreateRaid(_stateManager.State.Characters[0].Id, enemies.ToList(), rows)));
        }

        private void PlaceAtDescent()
        {
            RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(Raid.Level);
            Raid.Hero.Cell = RoguelikeCellState.From(level.FindCells(RoguelikeRoomSymbols.DESCENT)[0]);
        }

        private RoguelikeTurn Wait()
        {
            return Execute(RoguelikeHeroCommand.Wait);
        }

        private static string HideUids(string json)
        {
            return Regex.Replace(json, "\"Uid\":\"[^\"]*\"", string.Empty);
        }

        private RoguelikeTurn Execute(RoguelikeHeroCommand command)
        {
            Assert.IsTrue(_logic.TryExecute(command, out RoguelikeTurn turn));
            return turn;
        }

        private void LoadGame()
        {
            _stateManager = new RoguelikeStateManager();
            _stateManager.InitWith(_saves);
            _stateManager.Load();
            _logic = RoguelikeTestLevels.CreateLogic(_definitions, _stateManager);
            _travel = new RoguelikeRaidTravel(
                _stateManager,
                RoguelikeTestLevels.CreateLevelFactory(_definitions),
                new RoguelikeLevelMapCache(),
                new RoguelikeCharacterCalculator(_definitions), _definitions);
        }
    }
}
