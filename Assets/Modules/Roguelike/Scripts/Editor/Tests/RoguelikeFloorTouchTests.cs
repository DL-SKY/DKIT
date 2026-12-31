using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.State;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Which thing on the floor is under the finger.
    /// </summary>
    public sealed class RoguelikeFloorTouchTests
    {
        private const float TOUCH_ZONE = 100f;

        private static readonly Vector2Int NEAR = new Vector2Int(2, 2);
        private static readonly Vector2Int FAR = new Vector2Int(2, 3);

        private GameObject _scene;
        private RenderTexture _screen;
        private Camera _camera;
        private RoguelikeFloorView _floor;

        [SetUp]
        public void SetUp()
        {
            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            definitions.Init();
            _scene = new GameObject("Floor touch test");
            _screen = new RenderTexture(1080, 1080, 0);
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.transform.SetParent(_scene.transform, false);
            _camera.targetTexture = _screen;
            // Straight at the things: the near one covers the low part of the far one.
            Vector3 near = RoguelikeLevelGeometry.GetFloorCenter(NEAR);
            Vector3 way = (RoguelikeLevelGeometry.GetFloorCenter(FAR) - near).normalized;
            _camera.transform.position = near - way * 4f + Vector3.up * 1.5f;
            _camera.transform.rotation = Quaternion.LookRotation(way);

            RoguelikeEnemiesView enemies = _scene.AddComponent<RoguelikeEnemiesView>();
            _floor = new GameObject("Floor").AddComponent<RoguelikeFloorView>();
            _floor.transform.SetParent(_scene.transform, false);
            RoguelikeRaidState raid = RoguelikeTestLevels.CreateRaid("hero", new List<RoguelikeEnemyState>());
            raid.FloorItems.Clear();
            raid.Chests.Clear();
            raid.FloorItems.Add(CreateItem(NEAR, "Bow"));
            raid.FloorItems.Add(CreateItem(FAR, "Arrow"));
            _floor.Init(raid, definitions, _camera.transform, enemies);
            foreach (RoguelikeFigureView figure in _floor.GetComponentsInChildren<RoguelikeFigureView>())
                figure.Face(way);
        }

        [TearDown]
        public void TearDown()
        {
            _camera.targetTexture = null;
            Object.DestroyImmediate(_scene);
            Object.DestroyImmediate(_screen);
        }

        [Test]
        public void TouchFindsTheThingUnderIt()
        {
            Assert.AreEqual(NEAR, Find(GetPoint(NEAR), 0f));
            Assert.AreEqual(FAR, _floor.FindItemAt(GetPoint(FAR), _camera, 0f, cell => cell == FAR));
        }

        [Test]
        public void UnseenThingIsNotFound()
        {
            Assert.IsNull(_floor.FindItemAt(GetPoint(NEAR), _camera, TOUCH_ZONE, cell => false));
        }

        [Test]
        public void EmptyPlaceHasNoThing()
        {
            Assert.IsNull(Find(new Vector2(5f, 1070f), 0f));
            Assert.IsNull(Find(new Vector2(5f, 1070f), TOUCH_ZONE));
        }

        [Test]
        public void ThingBehindTheCameraIsNotFound()
        {
            Vector2 point = GetPoint(NEAR);
            _camera.transform.Rotate(0f, 180f, 0f);
            Assert.IsNull(Find(point, TOUCH_ZONE));
        }

        [Test]
        public void ZoneOfASmallThingIsWiderThanItsPicture()
        {
            Transform figure = _floor.GetComponentsInChildren<RoguelikeFigureView>()[0].transform;
            figure.localScale = Vector3.one * 0.05f;
            Vector2 beside = (Vector2)_camera.WorldToScreenPoint(figure.position) + Vector2.right * (TOUCH_ZONE * 0.4f);
            Assert.IsNull(_floor.FindItemAt(beside, _camera, 0f, cell => cell == NEAR));
            Assert.AreEqual(NEAR, _floor.FindItemAt(beside, _camera, TOUCH_ZONE, cell => cell == NEAR));
        }

        private Vector2Int? Find(Vector2 point, float minSize)
        {
            return _floor.FindItemAt(point, _camera, minSize, cell => true);
        }

        // A little over the floor, on the picture.
        private Vector2 GetPoint(Vector2Int cell)
        {
            return _camera.WorldToScreenPoint(RoguelikeLevelGeometry.GetFloorCenter(cell) + Vector3.up * 0.1f);
        }

        private static RoguelikeFloorItemState CreateItem(Vector2Int cell, string itemId)
        {
            return new RoguelikeFloorItemState
            {
                Cell = RoguelikeCellState.From(cell),
                Item = new RoguelikeItemState { Uid = itemId, ItemId = itemId }
            };
        }
    }
}
