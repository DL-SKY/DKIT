using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// A simple player goes through whole raids. The second game is restarted before every turn and must stay the same.
    /// </summary>
    public sealed class RoguelikeWholeRaidTests
    {
        private const int MAX_TURNS = 1500;
        private const int STRONG_HEALTH = 5000;
        private const int MAX_THROWS = 5;
        private const int TRACE_LENGTH = 16;

        private RoguelikeDefinitionsManager _definitions;
        private Game _game;
        private Game _restarted;
        private int _throwCount;
        private int _outfitCount;
        private int _itemSkillCount;

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _throwCount = 0;
            _outfitCount = 0;
            _itemSkillCount = 0;
        }

        [TearDown]
        public void TearDown()
        {
            RoguelikeStatisticsLogic.Now = () => RoguelikeTestClock.START;
        }

        [TestCase("Warrior", 11, true)]
        [TestCase("Ranger", 12, true)]
        [TestCase("Mage", 13, true)]
        [TestCase("Warrior", 21, false)]
        [TestCase("Ranger", 22, false)]
        [TestCase("Mage", 23, false)]
        public void RestartBeforeEveryTurnChangesNothing(string classId, int seed, bool isStrong)
        {
            DateTime now = RoguelikeTestClock.START;
            RoguelikeStatisticsLogic.Now = () => now;
            _game = new Game(_definitions, new RoguelikeMemorySaveManager());
            _game.Start(classId, seed, isStrong ? STRONG_HEALTH : 0, isStrong ? "FireMantle" : null);
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            System.Random random = new System.Random(seed);
            int depth = 1;
            int turn = 0;
            for (; turn < MAX_TURNS && _game.Raid != null; turn++)
            {
                if (_game.Raid.Depth != depth)
                {
                    depth = _game.Raid.Depth;
                    visited.Clear();
                }

                _restarted = new Game(_definitions, new RoguelikeMemorySaveManager { Json = _game.Saves.Json });
                Func<Game, bool> action = Choose(visited, random);
                now = now.AddSeconds(1);
                bool isDone = action(_game);
                Assert.IsTrue(isDone, $"turn {turn}");
                Assert.AreEqual(isDone, action(_restarted), $"turn {turn}");
                Assert.AreEqual(HideUids(_game.Saves.Json), HideUids(_restarted.Saves.Json), $"turn {turn}");
                Assert.AreEqual(JsonConvert.SerializeObject(_game.State), _game.Saves.Json, $"turn {turn}");
                CheckState(turn);
            }

            Assert.IsNull(
                _game.Raid,
                $"The raid has not ended: depth {depth}, cell {_game.Raid?.Hero.Cell.ToVector()}, health {_game.Raid?.Hero.Health}, last turns:\n{_game.Trace}");
            RoguelikeRaidReport report = _game.State.Reports.Single();
            Assert.AreEqual(isStrong, report.IsHome);
            Assert.AreEqual(turn, report.Statistics.PlaySeconds, 0.001);
            Assert.AreEqual(isStrong ? 1 : 0, _game.State.Characters.Count);
            Assert.AreEqual(isStrong ? report.Gold : 0, _game.State.Gold);
            Assert.AreEqual(!isStrong, report.KilledBy != null);
            if (isStrong)
            {
                Assert.AreEqual(5, report.Depth);
                Assert.AreEqual(4, report.Statistics.Choices.Count(choice => !choice.IsHome));
                Assert.IsTrue(report.Statistics.Choices.Last().IsLastLevel);
                Assert.Greater(_outfitCount, 0);
                Assert.Greater(_itemSkillCount, 0);
                Assert.Greater(report.Statistics.KillCount, 0);
            }
        }

        [Test]
        public void StatisticsHasTimeChoicesAndTheNextRaid()
        {
            DateTime now = RoguelikeTestClock.START;
            RoguelikeStatisticsLogic.Now = () => now;
            _game = new Game(_definitions, new RoguelikeMemorySaveManager());
            _game.Start("Warrior", 11, 0);
            _game.Raid.Enemies.Clear();
            now = now.AddSeconds(10);
            _game.Execute(RoguelikeHeroCommand.Wait);
            // The game was closed for the night.
            now = now.AddHours(8);
            _game.Execute(RoguelikeHeroCommand.Wait);
            Assert.IsTrue(_game.Travel.TryLeave());

            RoguelikeRaidReport report = JsonConvert.DeserializeObject<RoguelikeProfile>(_game.Saves.Json).Reports.Single();
            Assert.AreEqual(130, report.Statistics.PlaySeconds);
            Assert.AreEqual(2, report.Statistics.WaitTurnCount);
            Assert.IsTrue(report.Statistics.Choices.Single().IsHome);
            Assert.AreEqual(32, report.Statistics.Choices.Single().MaxHealth);
            Assert.IsNull(report.SecondsToNextRaid);

            now = now.AddSeconds(25);
            _game.StartRaid(_game.State.Characters[0].Id, 12);
            Assert.AreEqual(25, _game.State.Reports.Single().SecondsToNextRaid);
        }

        [Test]
        public void BrokenRaidIsNotCountedAsLeaving()
        {
            _game = new Game(_definitions, new RoguelikeMemorySaveManager());
            _game.Start("Warrior", 11, 0);
            StringAssert.Contains("Незаконченная вылазка: Warrior", RoguelikeStatisticsText.CreateFull(_game.State));
            _game.FinishBroken();
            Assert.IsTrue(_game.State.Reports.Single().IsBroken);
            Assert.AreEqual(1, _game.State.Characters.Count);
            StringAssert.DoesNotContain("выходов домой: 1", RoguelikeStatisticsText.CreateFull(_game.State));
        }

        [Test]
        public void FailedStartDoesNotCountAsTheNextRaid()
        {
            RoguelikeMemorySaveManager saves = new RoguelikeMemorySaveManager();
            _game = new Game(_definitions, saves);
            _game.Start("Warrior", 11, 0);
            Assert.IsTrue(_game.Travel.TryLeave());
            RoguelikeStatisticsLogic.Now = () => RoguelikeTestClock.START.AddSeconds(5);
            saves.IsBroken = true;
            LogAssert.ignoreFailingMessages = true;
            Assert.IsFalse(_game.TryStartRaid(_game.State.Characters[0].Id, 12));
            LogAssert.ignoreFailingMessages = false;
            Assert.IsNull(_game.State.Raid);
            Assert.IsNull(_game.State.Reports.Single().SecondsToNextRaid);
        }

        [Test]
        public void DeathTellsWhoHasKilledAndWhereTheFightWas()
        {
            _game = new Game(_definitions, new RoguelikeMemorySaveManager());
            _game.Start("Warrior", 11, 1);
            RoguelikeCellState cell = _game.Raid.Hero.Cell;
            _definitions.Enemies["Wolf"].AttackBonus = 100;
            _game.Raid.Enemies.Clear();
            RoguelikeLevelMap map = _game.Maps.Get(_game.Raid.Level);
            Vector2Int place = RoguelikeGridPaths.DIRECTIONS.Select(direction => cell.ToVector() + direction).First(map.IsWalkable);
            _game.Raid.Enemies.Add(RoguelikeTestLevels.CreateEnemy(1, place.x, place.y, RoguelikeEnemyMood.Chasing, "Wolf"));
            _game.Execute(RoguelikeHeroCommand.Wait);

            RoguelikeRaidReport report = _game.State.Reports.Single();
            Assert.IsFalse(report.IsHome);
            Assert.AreEqual("Wolf", report.KilledBy);
            Assert.AreEqual(1, report.Statistics.EntranceFightTurnCount);
            StringAssert.Contains("Wolf 1", RoguelikeStatisticsText.CreateFull(_game.State));
        }

        // Fights, takes rewards, drinks and explores. Falls back to a random step when enemies close the way.
        private Func<Game, bool> Choose(HashSet<Vector2Int> visited, System.Random random)
        {
            RoguelikeRewardState reward = _game.Logic.FindReward();
            if (reward != null && _game.Logic.CanChooseReward())
            {
                string option = reward.Options[random.Next(reward.Options.Count)];
                return game => game.Logic.TryChooseReward(option);
            }

            RoguelikeSkillInfo skill = _game.Logic.GetSkills().Find(info => info.CanUse && info.Id != "Leap");
            if (skill.Id != null)
                return game => game.Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, 0, skill.Id));

            string wornUid = _game.Logic.GetActivations()
                .Find(info => info.CanUse && info.Kind == RoguelikeActivationKind.Skill && info.SkillId != "Leap").ItemUid;
            if (wornUid != null)
            {
                _itemSkillCount++;
                int worn = _game.State.Characters[0].Items.FindIndex(item => item.Uid == wornUid);
                return game => game.Logic.TryCreateActivation(game.State.Characters[0].Items[worn].Uid, 0, out RoguelikeHeroAction action)
                    && game.Execute(action);
            }

            if (_game.Logic.TryGetTarget(out RoguelikeTarget target) && target.CanAttack)
                return game => game.Execute(RoguelikeHeroCommand.Attack);

            // Only an enemy in front can be hit.
            RoguelikeCreatureState raidHero = _game.Raid.Hero;
            Vector2Int place = raidHero.Cell.ToVector();
            if (_game.Raid.Enemies.Exists(enemy => (enemy.Cell.ToVector() - place).sqrMagnitude == 1)
                && !_game.Raid.Enemies.Exists(enemy => enemy.Cell.ToVector() == place + raidHero.Facing.ToOffset()))
            {
                return game => game.Execute(RoguelikeHeroCommand.TurnRight);
            }

            RoguelikeCharacterState hero = _game.State.Characters[0];
            // By the place in the list: new things have different numbers in the two games.
            int useful = hero.Items.FindIndex(item => _game.Logic.CanDrink(item.Uid));
            if (useful >= 0)
                return game => game.Execute(new RoguelikeHeroAction(RoguelikeHeroCommand.UseItem, itemUid: game.State.Characters[0].Items[useful].Uid));

            // Changes the things sometimes.
            int change = random.Next(12) == 0
                ? hero.Items.FindIndex(item => hero.IsEquipped(item.Uid) ? _game.Logic.CanTakeOff(item.Uid) : _game.Logic.CanEquip(item.Uid))
                : -1;
            if (change >= 0)
            {
                _outfitCount++;
                RoguelikeHeroCommand command = hero.IsEquipped(hero.Items[change].Uid) ? RoguelikeHeroCommand.TakeOff : RoguelikeHeroCommand.Equip;
                return game => game.Execute(new RoguelikeHeroAction(command, itemUid: game.State.Characters[0].Items[change].Uid));
            }

            if (_game.Travel.IsAtDescent())
                return game => game.Travel.IsLastLevel() ? game.Travel.TryLeave() : game.Travel.TryDescend();

            // Not every time: the player comes back for the thrown thing.
            int extra = hero.Items.FindIndex(item => !hero.IsEquipped(item.Uid) && _throwCount < MAX_THROWS);
            if (extra >= 0)
            {
                _throwCount++;
                return game => game.Logic.TryThrow(game.State.Characters[0].Items[extra].Uid);
            }

            Vector2Int cell = _game.Raid.Hero.Cell.ToVector();
            visited.Add(cell);
            Vector2Int? next = FindStep(cell, visited);
            Vector2Int step = next.HasValue && random.Next(10) > 0 ? next.Value - cell : RoguelikeGridPaths.DIRECTIONS[random.Next(4)];
            foreach (RoguelikeHeroCommand command in new[]
                { RoguelikeHeroCommand.StepForward, RoguelikeHeroCommand.StepRight, RoguelikeHeroCommand.StepBack, RoguelikeHeroCommand.StepLeft })
            {
                int turns = command == RoguelikeHeroCommand.StepForward ? 0
                    : command == RoguelikeHeroCommand.StepRight ? 1
                    : command == RoguelikeHeroCommand.StepBack ? 2 : 3;
                if (_game.Raid.Hero.Facing.Turn(turns).ToOffset() == step && IsStep(command))
                    return game => game.Execute(command);
            }

            return game => game.Execute(RoguelikeHeroCommand.Wait);
        }

        private bool IsStep(RoguelikeHeroCommand command)
        {
            RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(_game.Raid.Level);
            return RoguelikeHeroRules.Resolve(level, _game.Raid, command).Kind == RoguelikeHeroMoveKind.Step;
        }

        // To the nearest chest or thing, then to the way down.
        private Vector2Int? FindStep(Vector2Int start, HashSet<Vector2Int> visited)
        {
            RoguelikeLevelMap map = _game.Maps.Get(_game.Raid.Level);
            HashSet<Vector2Int> goals = new HashSet<Vector2Int>(_game.Raid.Chests.Where(chest => !chest.IsOpen).Select(chest => chest.Cell.ToVector()));
            goals.UnionWith(_game.Raid.FloorItems.Select(item => item.Cell.ToVector()));
            goals.ExceptWith(visited);
            return FindStep(map, start, goals) ?? FindStep(map, start, new HashSet<Vector2Int>(map.Level.FindCells(RoguelikeRoomSymbols.DESCENT)));
        }

        private static Vector2Int? FindStep(RoguelikeLevelMap map, Vector2Int start, HashSet<Vector2Int> goals)
        {
            Dictionary<Vector2Int, Vector2Int> from = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                if (cell != start && goals.Contains(cell))
                {
                    while (from[cell] != start)
                        cell = from[cell];

                    return cell;
                }

                foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
                {
                    Vector2Int next = cell + direction;
                    if (!map.IsWalkable(next) || from.ContainsKey(next))
                        continue;

                    from[next] = cell;
                    queue.Enqueue(next);
                }
            }

            return null;
        }

        private void CheckState(int turn)
        {
            foreach (RoguelikeCharacterState character in _game.State.Characters)
            {
                List<string> uids = character.Items.Select(item => item.Uid)
                    .Concat(_game.Raid?.FloorItems.Select(item => item.Item.Uid) ?? Enumerable.Empty<string>())
                    .ToList();
                Assert.AreEqual(uids.Count, uids.Distinct().Count(), $"turn {turn}: a thing is doubled");
                Assert.IsTrue(character.Equipment.Values.All(uid => character.FindItem(uid) != null), $"turn {turn}: a worn thing is lost");
                Assert.IsTrue(character.Items.TrueForAll(item => item.Count > 0), $"turn {turn}: an empty stack");
                RoguelikeCharacterStats stats = _game.Calculator.Calculate(character);
                Assert.LessOrEqual(stats.BackpackUsed, stats.BackpackSize, $"turn {turn}: the backpack is too full");
            }

            if (_game.Raid == null)
                return;

            List<Vector2Int> cells = _game.Raid.FloorItems.Select(item => item.Cell.ToVector()).ToList();
            Assert.AreEqual(cells.Count, cells.Distinct().Count(), $"turn {turn}: two things in a cell");
        }

        private static string HideUids(string json)
        {
            // Worn things refer to the numbers too.
            Dictionary<string, string> numbers = new Dictionary<string, string>();
            JObject profile = JObject.Parse(json);
            // The order of records in a dictionary has no meaning and may change after loading.
            List<JToken> dictionaries = profile.SelectTokens("Characters[*].Equipment").ToList();
            dictionaries.Add(profile.SelectToken("Raid.Cooldowns"));
            // The numbers of new things differ in the two games, so only the turns are compared.
            if (profile.SelectToken("Raid.ItemCooldowns") is JObject itemCooldowns)
                itemCooldowns.Replace(new JArray(itemCooldowns.Properties().Select(property => (int)property.Value).OrderBy(turns => turns)));

            foreach (JObject dictionary in dictionaries.OfType<JObject>())
                dictionary.Replace(new JObject(dictionary.Properties().OrderBy(property => property.Name)));

            return Regex.Replace(profile.ToString(), "\"[0-9a-f]{32}\"", match =>
            {
                if (!numbers.TryGetValue(match.Value, out string number))
                    numbers[match.Value] = number = "#" + numbers.Count;

                return number;
            });
        }

        private sealed class Game
        {
            private readonly RoguelikeStateManager _stateManager = new RoguelikeStateManager();
            private readonly RoguelikeDefinitionsManager _definitions;
            private readonly Queue<string> _trace = new Queue<string>();

            public readonly RoguelikeMemorySaveManager Saves;
            public readonly RoguelikeHeroLogic Logic;
            public readonly RoguelikeRaidTravel Travel;
            public readonly RoguelikeCharacterCalculator Calculator;
            public readonly RoguelikeLevelMapCache Maps = new RoguelikeLevelMapCache();

            /// <summary>The last turns, to see where the player is stuck.</summary>
            public string Trace => string.Join("\n", _trace);

            public RoguelikeProfile State => _stateManager.State;
            public RoguelikeRaidState Raid => State.Raid;

            public Game(RoguelikeDefinitionsManager definitions, RoguelikeMemorySaveManager saves)
            {
                _definitions = definitions;
                Saves = saves;
                _stateManager.InitWith(saves);
                _stateManager.Load();
                Calculator = new RoguelikeCharacterCalculator(definitions);
                Logic = RoguelikeTestLevels.CreateLogic(definitions, _stateManager);
                Travel = new RoguelikeRaidTravel(_stateManager, RoguelikeTestLevels.CreateLevelFactory(definitions), Maps, Calculator, definitions);
            }

            /// <param name="bodyItemId">Worn instead of the first thing on the body. Null keeps it.</param>
            public void Start(string classId, int seed, int health, string bodyItemId = null)
            {
                RoguelikeCharacterState character = new RoguelikeCharacterFactory(_definitions).Create(classId, "Human");
                if (bodyItemId != null)
                    character.FindEquipped("Body").ItemId = bodyItemId;

                _stateManager.AddCharacter(character);
                StartRaid(character.Id, seed);
                if (health > 0)
                    Raid.Hero.Health = health;

                _stateManager.Save();
            }

            public void FinishBroken()
            {
                Assert.IsTrue(_stateManager.FinishRaid(null));
            }

            public void StartRaid(string characterId, int seed)
            {
                Assert.IsTrue(TryStartRaid(characterId, seed));
            }

            public bool TryStartRaid(string characterId, int seed)
            {
                RoguelikeRaidStarter starter = new RoguelikeRaidStarter(
                    _stateManager, Calculator, new RoguelikeEnemyFactory(_definitions), RoguelikeTestLevels.CreateLevelFactory(_definitions));
                return starter.TryStart(characterId, RoguelikeRaidDef.DEFAULT_ID, seed);
            }

            public bool Execute(RoguelikeHeroAction action)
            {
                if (!Logic.TryExecute(action, out RoguelikeTurn turn))
                    return false;

                // A free turn of the head is written later, as when the game is put away.
                if (!turn.Move.SpendsTurn)
                    _stateManager.Save();

                if (Raid != null)
                    _trace.Enqueue($"{Raid.Hero.Cell.ToVector()} {turn.Move.Kind}: {string.Join(", ", turn.Events.Select(turnEvent => turnEvent.Kind + " " + turnEvent.EnemyId))}");

                if (_trace.Count > TRACE_LENGTH)
                    _trace.Dequeue();

                return turn.Move.Kind != RoguelikeHeroMoveKind.Blocked;
            }
        }
    }
}
