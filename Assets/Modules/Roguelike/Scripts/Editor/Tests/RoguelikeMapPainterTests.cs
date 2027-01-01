using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// The map marks the way down, and on the last level the way home.
    /// </summary>
    public sealed class RoguelikeMapPainterTests
    {
        private const int CELL_PIXELS = 7;
        private const int MARGIN = 1;

        private static readonly Color32 DESCENT = new Color32(89, 255, 191, 255);
        private static readonly Color32 FLOOR = new Color32(74, 80, 122, 255);

        private static readonly string[] HALL =
        {
            "#####",
            "#<.>#",
            "#####",
        };

        private RoguelikeMapPainter _painter;

        [SetUp]
        public void SetUp()
        {
            _painter = new RoguelikeMapPainter();
        }

        [TearDown]
        public void TearDown()
        {
            if (_painter.Texture != null)
                Object.DestroyImmediate(_painter.Texture);
        }

        [Test]
        public void DescentArrowPointsDownUntilTheLastLevel()
        {
            Paint(false);

            // The wide part of a down arrow sits below the middle of the cell.
            Assert.AreEqual(DESCENT, Pixel(Descent(), 2, 4));
            Assert.AreEqual(FLOOR, Pixel(Descent(), 2, 2));
        }

        [Test]
        public void LastDescentArrowPointsUpAndStaysGreen()
        {
            Paint(true);

            // The wide part of an up arrow sits above the middle of the cell.
            Assert.AreEqual(DESCENT, Pixel(Descent(), 2, 2));
            Assert.AreEqual(FLOOR, Pixel(Descent(), 2, 4));
        }

        private void Paint(bool isLastLevel)
        {
            RoguelikeRaidState raid = RoguelikeTestLevels.CreateRaid("1", new List<RoguelikeEnemyState>(), HALL);
            raid.Level.Explored = new List<string> { "11111", "11111", "11111" };
            RoguelikeLevelMap map = new RoguelikeLevelMap(RoguelikeLevelStateMapper.ToLevel(raid.Level));
            _painter.Paint(raid, map, raid.Enemies, isLastLevel);
        }

        private Vector2Int Descent()
        {
            return RoguelikeTestLevels.Create(HALL).FindCells(RoguelikeRoomSymbols.DESCENT)[0];
        }

        private Color32 Pixel(Vector2Int cell, int x, int y)
        {
            int width = _painter.Size.x * CELL_PIXELS;
            int height = _painter.Size.y * CELL_PIXELS;
            int column = (cell.x + MARGIN) * CELL_PIXELS + x;
            int row = height - 1 - ((cell.y + MARGIN) * CELL_PIXELS + y);
            return _painter.Texture.GetPixels32()[row * width + column];
        }
    }
}
