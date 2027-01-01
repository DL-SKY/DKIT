using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Secret walls, secret rooms and the extra chests and guards behind them.
    /// </summary>
    public sealed class RoguelikeSecretRoomTests
    {
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeLevelGenerator _generator;

        [SetUp]
        public void SetUp()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _generator = new RoguelikeLevelGenerator(_definitions, new RoguelikeLevelChecker());
        }

        [Test]
        public void SecretWallsStayOnlyWhenASecretRoomIsAttached()
        {
            int withSecret = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                RoguelikeLevel level = Generate(seed, 100);
                Assert.IsNotNull(level, "seed " + seed);
                Assert.AreEqual(_definitions.Levels["Level_01"].RoomCount, level.MainRoomCount, "seed " + seed);

                List<RoguelikeLevelRoom> secrets = level.Rooms.Where(room => room.Type == RoguelikeRoomType.Secret).ToList();
                List<Vector2Int> walls = level.FindCells(RoguelikeRoomSymbols.SECRET_WALL);
                Assert.AreEqual(secrets.Count, walls.Count, "seed " + seed);
                foreach (RoguelikeLevelRoom secret in secrets)
                {
                    Assert.IsTrue(walls.Exists(wall => Touches(secret.Bounds, wall)), "seed " + seed);
                    Assert.Greater(level.FindCells(RoguelikeRoomSymbols.CHEST).Count(cell => secret.Bounds.Contains(cell)), 0);
                }

                if (secrets.Count > 0)
                    withSecret++;
            }

            Assert.Greater(withSecret, 0);
        }

        [Test]
        public void ZeroChanceTurnsEverySecretWallIntoAWall()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                RoguelikeLevel level = Generate(seed, 0);
                Assert.IsNotNull(level, "seed " + seed);
                Assert.IsEmpty(level.FindCells(RoguelikeRoomSymbols.SECRET_WALL), "seed " + seed);
                Assert.IsFalse(level.Rooms.Any(room => room.Type == RoguelikeRoomType.Secret), "seed " + seed);
            }
        }

        [Test]
        public void SecretChestsAndGuardsAreExtraAndAlwaysPresent()
        {
            RoguelikeRaidLevelFactory factory = RoguelikeTestLevels.CreateLevelFactory(_definitions);
            int seen = 0;
            for (int seed = 1; seed <= 40 && seen < 3; seed++)
            {
                RoguelikeRaidState raid = factory.Create(RoguelikeRaidDef.DEFAULT_ID, 1, seed, new RoguelikeRandom(seed));
                if (raid == null)
                    continue;

                RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(raid.Level);
                List<RoguelikeLevelRoom> secrets = level.Rooms.Where(room => room.Type == RoguelikeRoomType.Secret).ToList();
                if (secrets.Count == 0)
                    continue;

                seen++;
                RoguelikeLevelDef settings = _definitions.Levels["Level_01"];
                int openChests = raid.Chests.Count(chest => !level.IsSecretRoomCell(chest.Cell.ToVector()));
                int openEnemies = raid.Enemies.Count(enemy => !level.IsSecretRoomCell(enemy.Cell.ToVector()));
                Assert.LessOrEqual(openChests, settings.Loot.ChestCount, "seed " + seed);
                Assert.LessOrEqual(openEnemies, settings.EnemyCount, "seed " + seed);

                foreach (RoguelikeLevelRoom secret in secrets)
                {
                    List<Vector2Int> chests = level.FindCells(RoguelikeRoomSymbols.CHEST).FindAll(secret.Bounds.Contains);
                    List<Vector2Int> guards = level.FindCells(RoguelikeRoomSymbols.ENEMY).FindAll(secret.Bounds.Contains);
                    foreach (Vector2Int cell in chests)
                        Assert.IsNotNull(raid.FindChestAt(cell), "seed " + seed + " chest " + cell);
                    foreach (Vector2Int cell in guards)
                        Assert.IsTrue(raid.Enemies.Exists(enemy => enemy.Cell.ToVector() == cell), "seed " + seed + " guard " + cell);
                }
            }

            Assert.Greater(seen, 0);
        }

        private RoguelikeLevel Generate(int seed, int secretRoomChance)
        {
            RoguelikeLevelDef source = _definitions.Levels["Level_01"];
            RoguelikeLevelDef copy = new RoguelikeLevelDef
            {
                Id = source.Id,
                Style = source.Style,
                RoomCount = source.RoomCount,
                FinalRoomCount = source.FinalRoomCount,
                MaxRoomCopies = source.MaxRoomCopies,
                CorridorRoomChance = source.CorridorRoomChance,
                SecretRoomChance = secretRoomChance,
                Rooms = source.Rooms,
                EnemyCount = source.EnemyCount,
                Enemies = source.Enemies,
                Loot = source.Loot,
            };
            return _generator.Generate(new RoguelikeLevelRequest(seed, copy)).Level;
        }

        private static bool Touches(RectInt bounds, Vector2Int cell)
        {
            return cell.x >= bounds.xMin - 1
                && cell.x <= bounds.xMax
                && cell.y >= bounds.yMin - 1
                && cell.y <= bounds.yMax
                && !bounds.Contains(cell);
        }
    }
}
