using Modules.Windows.Scripts.Implementation.Roguelike;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeTargetPlateTests
    {
        private static readonly Vector2 FRAME = new Vector2(1080f, 1200f);
        private static readonly Vector2 SIZE = new Vector2(388f, 136f);

        // The panel of the level and the mini map.
        private static readonly Rect[] OBSTACLES = { new Rect(20f, 1016f, 640f, 168f), new Rect(788f, 908f, 280f, 280f) };

        [Test]
        public void PlateStandsOnTheHeadWhenThereIsRoom()
        {
            Assert.AreEqual(new Vector2(540f, 600f), Find(540f, 600f));
        }

        [TestCase(1000f, 870f)]
        [TestCase(80f, 210f)]
        public void PlateStaysInsideTheFrame(float headX, float expectedX)
        {
            Assert.AreEqual(new Vector2(expectedX, 500f), Find(headX, 500f));
        }

        [Test]
        public void PlateGoesBelowThePanelOfTheLevel()
        {
            Assert.AreEqual(new Vector2(540f, 1016f - 8f - SIZE.y), Find(540f, 931f));
        }

        [Test]
        public void PlateGoesBelowTheMiniMap()
        {
            Assert.AreEqual(new Vector2(870f, 908f - 8f - SIZE.y), Find(964f, 791f));
        }

        [Test]
        public void PlateDoesNotJumpBetweenThePanels()
        {
            const float MAX_STEP = 5f;
            float previous = Find(210f, 900f).y;
            for (float x = 211f; x <= 870f; x++)
            {
                float current = Find(x, 900f).y;
                Assert.LessOrEqual(Mathf.Abs(current - previous), MAX_STEP, "At " + x);
                previous = current;
            }
        }

        [Test]
        public void PlateHasRoomOnAWideCanvas()
        {
            Rect[] obstacles = { new Rect(20f, 1166f, 640f, 168f), new Rect(923f, 1058f, 280f, 280f) };
            Vector2 place = RoguelikeTargetPlateView.FindPlace(new Vector2(1100f, 890f), SIZE, new Vector2(1215f, 1350f), obstacles);
            Assert.AreEqual(new Vector2(1005f, 890f), place);
        }

        private static Vector2 Find(float x, float y)
        {
            return RoguelikeTargetPlateView.FindPlace(new Vector2(x, y), SIZE, FRAME, OBSTACLES);
        }
    }
}
