using Modules.Windows.Scripts.Implementation.Roguelike;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeTargetPlateTests
    {
        private static readonly Vector2 FRAME = new Vector2(1080f, 1200f);
        private static readonly Vector2 SIZE = new Vector2(388f, 136f);

        // The number of the turn and the mini map with the floor under it.
        private static readonly Rect[] OBSTACLES = { new Rect(316f, 1096f, 448f, 88f), new Rect(788f, 840f, 280f, 348f) };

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
        public void PlateGoesBelowTheTurn()
        {
            Assert.AreEqual(new Vector2(540f, 1096f - 8f - SIZE.y), Find(540f, 1000f));
        }

        [Test]
        public void PlateGoesBelowTheMapAndTheFloor()
        {
            Assert.AreEqual(new Vector2(870f, 840f - 8f - SIZE.y), Find(964f, 791f));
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
        public void PlateGoesBelowTheMapOnAWideCanvas()
        {
            Rect[] obstacles = { new Rect(383f, 1246f, 448f, 88f), new Rect(923f, 990f, 280f, 348f) };
            Vector2 place = RoguelikeTargetPlateView.FindPlace(new Vector2(1100f, 890f), SIZE, new Vector2(1215f, 1350f), obstacles);
            Assert.AreEqual(new Vector2(1005f, 990f - 8f - SIZE.y), place);
        }

        private static Vector2 Find(float x, float y)
        {
            return RoguelikeTargetPlateView.FindPlace(new Vector2(x, y), SIZE, FRAME, OBSTACLES);
        }
    }
}
