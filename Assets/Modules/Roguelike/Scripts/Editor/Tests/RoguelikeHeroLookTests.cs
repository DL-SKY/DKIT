using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeHeroLookTests
    {
        private const float TOLERANCE = 0.01f;

        [Test]
        public void DragToTheRightAndUpLooksToTheRightAndUp()
        {
            RoguelikeHeroLook look = CreateLook();
            look.Drag(new Vector2(0.1f, 0.1f));

            Vector3 forward = look.Rotation * Vector3.forward;
            Assert.Greater(forward.x, 0f);
            Assert.Greater(forward.y, 0f);
        }

        [TestCase(5f, 0f, 40f)]
        [TestCase(-5f, 0f, 40f)]
        [TestCase(0f, 5f, 25f)]
        [TestCase(0f, -5f, 25f)]
        public void LookStopsAtTheLimit(float x, float y, float expected)
        {
            RoguelikeHeroLook look = CreateLook();
            look.Drag(new Vector2(x, y));

            Assert.AreEqual(expected, GetAngle(look), TOLERANCE);
        }

        [Test]
        public void ViewStaysWhileHeldAndReturnsAfterTheRelease()
        {
            RoguelikeHeroLook look = CreateLook();
            look.Drag(new Vector2(0.2f, 0f));
            look.Tick(10f);
            Assert.AreEqual(18f, GetAngle(look), TOLERANCE);

            look.Release();
            look.Tick(0.125f);
            Assert.AreEqual(9f, GetAngle(look), TOLERANCE);

            look.Tick(0.125f);
            Assert.AreEqual(0f, GetAngle(look), TOLERANCE);
        }

        private static float GetAngle(RoguelikeHeroLook look)
        {
            return Vector3.Angle(Vector3.forward, look.Rotation * Vector3.forward);
        }

        private static RoguelikeHeroLook CreateLook()
        {
            return new RoguelikeHeroLook(new RoguelikeCameraSettingsDef
            {
                FieldOfView = 60f,
                LookYawLimit = 40f,
                LookPitchLimit = 25f,
                LookDegreesPerScreenWidth = 90f,
                LookReturnSeconds = 0.25f,
            });
        }
    }
}
