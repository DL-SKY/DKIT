using Modules.Roguelike.Scripts.Implementation.LevelScene;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Prefabs of held items: the left hand and animations.
    /// </summary>
    public sealed class RoguelikeHeldItemTests
    {
        private const float NEAR_PLANE = 0.3f;

        private RoguelikeHeldItemView _view;

        [TearDown]
        public void TearDown()
        {
            if (_view != null)
                Object.DestroyImmediate(_view.gameObject);
        }

        [TestCase("Sword")]
        [TestCase("WoodenShield")]
        [TestCase("Bow")]
        [TestCase("Staff")]
        [TestCase("Wand")]
        [TestCase("Rapier")]
        [TestCase("Mace")]
        [TestCase("Guisarme")]
        [TestCase("Bombs")]
        public void LeftHandIsAMirrorOfTheRightOne(string item)
        {
            Bounds right = Show(item, false);
            Bounds left = Show(item, true);
            Assert.AreEqual(-right.center.x, left.center.x, 0.001f);
            Assert.AreEqual(right.center.y, left.center.y, 0.001f);
            Assert.AreEqual(right.size.x, left.size.x, 0.001f);
        }

        [TestCase("Sword")]
        [TestCase("WoodenShield")]
        [TestCase("Bow")]
        [TestCase("Staff")]
        [TestCase("Wand")]
        [TestCase("Rapier")]
        [TestCase("Mace")]
        [TestCase("Guisarme")]
        [TestCase("Bombs")]
        public void NearPlaneOfTheCameraDoesNotCutTheItem(string item)
        {
            Assert.Greater(Show(item, false).min.z, NEAR_PLANE);
            _view.Animate(1f);
            Assert.Greater(GetBounds().min.z, NEAR_PLANE);
        }

        [Test]
        public void LookComesBackAfterAnAttack()
        {
            Bounds before = Show("Sword", true);
            _view.Animate(1f);
            Assert.AreNotEqual(before, GetBounds());
            _view.Animate(0f);
            Assert.AreEqual(before.center.x, GetBounds().center.x, 0.001f);
            Assert.AreEqual(before.center.y, GetBounds().center.y, 0.001f);
        }

        [TestCase("WoodenShield")]
        [TestCase("IronShield")]
        public void ShieldComesCloserToTheCenterWhenGuarding(string item)
        {
            Bounds before = Show(item, true);
            _view.Animate(0f, 1f);
            Bounds covered = GetBounds();
            Assert.Less(Mathf.Abs(covered.center.x), Mathf.Abs(before.center.x));
            Assert.Greater(covered.center.y, before.center.y);
            Assert.Greater(covered.min.z, NEAR_PLANE);
            _view.Animate(0f);
            Assert.AreEqual(before.center.x, GetBounds().center.x, 0.001f);
            Assert.AreEqual(before.center.y, GetBounds().center.y, 0.001f);
        }

        [TestCase("Sword")]
        [TestCase("Bow")]
        [TestCase("Staff")]
        [TestCase("Wand")]
        public void GripStaysBehindTheEdgeOfTheWindow(string item)
        {
            Show(item, false);
            Assert.Less(GetBottomOnScreen(), -1f);
            _view.Animate(1f);
            Assert.Less(GetBottomOnScreen(), -1f);
        }

        [Test]
        public void ItemsKeepTheirPlaceAtTheEdgesOfAnyWindow()
        {
            Assert.AreEqual(0f, RoguelikeHandsView.GetEdgeShift(1f, RoguelikeHandsView.DESIGN_FIELD_OF_VIEW, RoguelikeHandsView.DESIGN_ASPECT).magnitude, 0.0001f);
            Vector2 wide = RoguelikeHandsView.GetEdgeShift(1f, RoguelikeHandsView.DESIGN_FIELD_OF_VIEW, 1.5f);
            Assert.Greater(wide.x, 0f);
            Assert.AreEqual(0f, wide.y, 0.0001f);
            Vector2 open = RoguelikeHandsView.GetEdgeShift(1f, 90f, RoguelikeHandsView.DESIGN_ASPECT);
            Assert.Greater(open.x, 0f);
            Assert.Less(open.y, 0f);
        }

        [Test]
        public void PrefabWithoutAPictureIsNotComplete()
        {
            Show("Sword", false);
            Assert.IsTrue(_view.IsComplete);
            _view.GetComponentInChildren<SpriteRenderer>().sprite = null;
            Assert.IsFalse(_view.IsComplete);
        }

        // -1 is the bottom edge.
        private float GetBottomOnScreen()
        {
            SpriteRenderer picture = _view.GetComponentInChildren<SpriteRenderer>();
            Vector3 bottom = picture.transform.TransformPoint(new Vector3(0f, picture.sprite.bounds.min.y, 0f));
            return bottom.y / (bottom.z * Mathf.Tan(RoguelikeHandsView.DESIGN_FIELD_OF_VIEW * 0.5f * Mathf.Deg2Rad));
        }

        private Bounds Show(string item, bool isLeft)
        {
            TearDown();
            _view = Object.Instantiate(Resources.Load<RoguelikeHeldItemView>("Items/Roguelike/Held/" + item));
            _view.Place(isLeft, Vector2.zero);
            _view.Animate(0f);
            return GetBounds();
        }

        private Bounds GetBounds()
        {
            return _view.GetComponentInChildren<SpriteRenderer>().bounds;
        }
    }
}
