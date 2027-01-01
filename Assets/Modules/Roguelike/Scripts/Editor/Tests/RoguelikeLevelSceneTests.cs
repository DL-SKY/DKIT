using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Roguelike.Scripts.Implementation.State.Actions;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeLevelSceneTests
    {
        private static readonly Color ENTRANCE_LIGHT = Color.blue;

        private const int SEED_COUNT = 50;

        private readonly List<Object> _created = new List<Object>();
        private Texture2D _wall;
        private Texture2D _floor;
        private Texture2D _ceiling;

        [SetUp]
        public void SetUp()
        {
            _wall = CreateTexture(4);
            _floor = CreateTexture(4);
            _ceiling = CreateTexture(2);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        [Test]
        public void SavedLevelIsTheSameAfterJson()
        {
            RoguelikeLevel level = Generate(1);
            RoguelikeLevelState state = RoguelikeLevelStateMapper.ToState(level, "Level_01", 1);

            string json = JsonConvert.SerializeObject(state);
            RoguelikeLevelState loadedState = JsonConvert.DeserializeObject<RoguelikeLevelState>(json);
            RoguelikeLevel loaded = RoguelikeLevelStateMapper.ToLevel(loadedState);

            Assert.IsTrue(RoguelikeLevelStateMapper.IsUsable(loadedState));
            CollectionAssert.AreEqual(level.Rows, loaded.Rows);
            CollectionAssert.AreEqual(level.Rooms.Select(room => room.Bounds), loaded.Rooms.Select(room => room.Bounds));
            CollectionAssert.AreEqual(level.Rooms.Select(room => room.Type), loaded.Rooms.Select(room => room.Type));
            CollectionAssert.AreEqual(
                level.Connections.SelectMany(connection => connection.Corridor),
                loaded.Connections.SelectMany(connection => connection.Corridor));
            Assert.AreEqual(json, JsonConvert.SerializeObject(RoguelikeLevelStateMapper.ToState(loaded, "Level_01", 1)));
        }

        [Test]
        public void SavedLevelWithBrokenRoomOrWithoutEntranceIsNotUsable()
        {
            RoguelikeLevelState state = CreateState();
            state.Rooms[0].Width = state.Rows[0].Length + 1;
            Assert.IsFalse(RoguelikeLevelStateMapper.IsUsable(state));

            state = CreateState();
            state.Rooms[0].X = -1;
            Assert.IsFalse(RoguelikeLevelStateMapper.IsUsable(state));

            state = CreateState();
            state.Rooms[0] = null;
            Assert.IsFalse(RoguelikeLevelStateMapper.IsUsable(state));

            state = CreateState();
            for (int i = 0; i < state.Rows.Count; i++)
                state.Rows[i] = state.Rows[i].Replace(RoguelikeRoomSymbols.ENTRANCE, RoguelikeRoomSymbols.FLOOR);
            Assert.IsFalse(RoguelikeLevelStateMapper.IsUsable(state));
        }

        [Test]
        public void RaidIsReplacedOnlyOnRequest()
        {
            RoguelikeProfile profile = new RoguelikeProfile { Raid = new RoguelikeRaidState() };
            profile.Characters.Add(new RoguelikeCharacterState { Id = "hero" });

            Assert.IsFalse(new StartRoguelikeRaidStateAction(RoguelikeTestLevels.CreateRaid("hero", new List<RoguelikeEnemyState>())).Validate(profile).IsValid);
            Assert.IsTrue(new StartRoguelikeRaidStateAction(RoguelikeTestLevels.CreateRaid("hero", new List<RoguelikeEnemyState>()), true).Validate(profile).IsValid);
        }

        [Test]
        public void MeshHasEveryVisibleFaceAndNoOther()
        {
            RoguelikeMeshData data = new RoguelikeLevelMeshBuilder(CreateSmallLevel(), CreateStyle()).Build(GetAllCells(CreateSmallLevel()));

            Assert.AreEqual(3, data.GetQuadCount(_floor));
            Assert.AreEqual(3, data.GetQuadCount(_ceiling));
            // 8 faces around the square room, one of them is a secret wall, 5 in the way out,
            // 5 in the way down and 12 in its curb.
            Assert.AreEqual(30, data.GetQuadCount(_wall));
        }

        [Test]
        public void SkyAboveTheWayOutHasTheLightColorOfTheStyle()
        {
            RoguelikeMeshData data = new RoguelikeLevelMeshBuilder(CreateSmallLevel(), CreateStyle()).Build(GetAllCells(CreateSmallLevel()));
            Mesh mesh = data.ToMesh("Test", new List<Texture2D>());
            _created.Add(mesh);

            List<Color> shining = mesh.colors.Where(color => color.a > 0.5f).ToList();
            Assert.IsNotEmpty(shining);
            foreach (Color color in shining)
                Assert.Greater(color.b, color.r);
        }

        [Test]
        public void SymbolMayHaveOwnTextureAndObject()
        {
            Texture2D own = CreateTexture(1);
            GameObject stairs = new GameObject("Stairs");
            _created.Add(stairs);
            RoguelikeLevelStyle style = CreateStyle(
                (RoguelikeRoomSymbols.ENTRANCE, new RoguelikeStyleCell(own)),
                (RoguelikeRoomSymbols.DESCENT, new RoguelikeStyleCell(null, own, stairs)));
            RoguelikeMeshData data = new RoguelikeLevelMeshBuilder(CreateSmallLevel(), style).Build(GetAllCells(CreateSmallLevel()));

            // 5 in the way out and the ceiling above the stairs, which replace the way down.
            Assert.AreEqual(6, data.GetQuadCount(own));
            Assert.AreEqual(4, data.GetQuadCount(_floor));
            Assert.AreEqual(8, data.GetQuadCount(_wall));
        }

        [Test]
        public void EntranceHasAHoleAndNoLadder()
        {
            Texture2D wood = CreateTexture(1);
            RoguelikeLevel level = CreateSmallLevel();
            Vector2Int cell = GetAllCells(level).Single(place => level.GetSymbol(place) == RoguelikeRoomSymbols.ENTRANCE);
            RoguelikeLevelStyle style = CreateStyle((RoguelikeRoomSymbols.ENTRANCE, new RoguelikeStyleCell(null, ladderTexture: wood)));
            RoguelikeMeshData data = new RoguelikeLevelMeshBuilder(level, style).Build(new[] { cell });
            Assert.AreEqual(0, data.GetQuadCount(wood));
        }

        [TestCase(false, RoguelikeRoomSymbols.DESCENT, -2f, 1f)]
        [TestCase(true, RoguelikeRoomSymbols.DESCENT, 0f, 2.3f)]
        public void LadderStandsInTheCornerAndGoesThroughTheHole(bool isLastLevel, char symbol, float bottom, float top)
        {
            const float GAP = 0.05f;
            const float EYE_CIRCLE = 0.9f;
            Texture2D wood = CreateTexture(1);
            RoguelikeLevel level = CreateSmallLevel();
            Vector2Int cell = GetAllCells(level).Single(place => level.GetSymbol(place) == symbol);
            char ladderSymbol = isLastLevel ? RoguelikeRoomSymbols.ENTRANCE : symbol;
            RoguelikeLevelStyle style = CreateStyle((ladderSymbol, new RoguelikeStyleCell(null, ladderTexture: wood)));
            RoguelikeMeshData data = new RoguelikeLevelMeshBuilder(level, style, isLastLevel).Build(new[] { cell });
            List<Texture2D> textures = new List<Texture2D>();
            Mesh mesh = data.ToMesh("Test", textures);
            _created.Add(mesh);

            Vector3[] vertices = mesh.vertices;
            Vector3 center = RoguelikeLevelGeometry.GetFloorCenter(cell);
            List<Vector3> points = mesh.GetTriangles(textures.IndexOf(wood)).Select(index => vertices[index] - center).ToList();
            Assert.AreEqual(bottom, points.Min(point => point.y), GAP);
            Assert.AreEqual(top, points.Max(point => point.y), GAP);
            foreach (Vector3 point in points)
            {
                Assert.LessOrEqual(Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.z)), RoguelikeLevelGeometry.CELL_SIZE * 0.5f + GAP);
                // At the height of the eyes the ladder must not cut the view of a turning hero.
                if (Mathf.Abs(point.y - 1f) < 0.1f)
                    Assert.Greater(new Vector2(point.x, point.z).magnitude, EYE_CIRCLE - GAP);
            }
        }

        [Test]
        public void MeshFacesLookAtTheViewer()
        {
            RoguelikeMeshData data = new RoguelikeMeshData();
            data.AddQuad(_wall, Vector3.forward, Vector3.right, Vector3.up, 0, Color.white, Color.white);
            Mesh mesh = data.ToMesh("Test", new List<Texture2D>());
            _created.Add(mesh);

            Assert.AreEqual(Vector3.back, mesh.normals[0]);
            mesh.RecalculateNormals();
            Assert.AreEqual(Vector3.back, mesh.normals[0]);
        }

        [Test]
        public void RoomsAndCorridorsCoverEveryOpenCellOnce()
        {
            for (int seed = 0; seed < SEED_COUNT; seed++)
            {
                RoguelikeLevel level = Generate(seed);
                List<Vector2Int> parts = new List<Vector2Int>();
                foreach (RoguelikeLevelRoom room in level.Rooms)
                {
                    foreach (Vector2Int cell in room.Bounds.allPositionsWithin)
                        parts.Add(cell);
                }

                foreach (RoguelikeLevelConnection connection in level.Connections)
                    parts.AddRange(connection.Corridor);

                CollectionAssert.AreEquivalent(
                    GetAllCells(level).Where(cell => level.IsWalkable(cell, false)),
                    parts.Where(cell => level.IsWalkable(cell, false)),
                    "Seed " + seed);
            }
        }

        [Test]
        public void EveryConnectionHasOneDoorPerPassageOrOneForTwins()
        {
            for (int seed = 0; seed < SEED_COUNT; seed++)
            {
                RoguelikeLevel level = Generate(seed);
                List<RoguelikeDoorPlace> doors = RoguelikeDoorFinder.Find(level);
                int expected = level.Connections
                    .Where(connection => !IsSecretConnection(level, connection))
                    .Sum(connection => connection.Corridor.Count == 0 ? 1 : 2);

                Assert.AreEqual(expected, doors.Count, "Seed " + seed);
                foreach (RoguelikeDoorPlace door in doors)
                {
                    Assert.IsTrue(level.IsWalkable(door.Cell + door.Way, false), "Seed " + seed);
                    Assert.IsTrue(level.IsWalkable(door.Cell - door.Way, false), "Seed " + seed);
                }
            }
        }

        [Test]
        public void CatalogHasNoIssues()
        {
            CollectionAssert.IsEmpty(RoguelikeDefinitionsValidation.Test());
        }

        [Test]
        public void BrokenStyleIsReportedAndNotLoaded()
        {
            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            definitions.Init();
            RoguelikeLevelStyleDef style = definitions.Styles[RoguelikeLevelStyleDef.DEFAULT_ID];
            style.Cells["#"].Texture = "Nope";
            style.Cells["S"] = new RoguelikeStyleCellDef();
            style.Cells["."].LadderTexture = style.Cells["<"].LadderTexture;
            style.Light.DarknessColor = "dark";

            List<string> issues = new List<string>();
            Assert.IsNull(RoguelikeLevelStyleLoader.Load(style, issues));
            // The lost texture is reported twice: by its path and as a wall without a texture.
            Assert.AreEqual(5, issues.Count, string.Join("\n", issues));
        }

        [Test]
        public void CameraFrameIsBetweenTheControlsAndTheTopOfTheSafeArea()
        {
            Rect frame = RoguelikeCameraFrame.GetViewport(new Vector2Int(1080, 2160), new Rect(0f, 60f, 1080f, 2000f));

            Assert.AreEqual(1f, frame.width, 0.001f);
            Assert.AreEqual(2060f / 2160f, frame.yMax, 0.001f);
            Assert.AreEqual((60f + RoguelikeCameraFrame.CONTROLS_HEIGHT) / 2160f, frame.yMin, 0.001f);
        }

        [TestCase(1080, 1920, 711f)]
        [TestCase(1080, 2160, 800f)]
        [TestCase(1080, 2400, 800f)]
        [TestCase(1440, 3200, 1066f)]
        public void ControlsKeepTheirHeightOnEveryScreen(int width, int height, float pixels)
        {
            Rect frame = RoguelikeCameraFrame.GetViewport(new Vector2Int(width, height), new Rect(0f, 0f, width, height));

            Assert.AreEqual(pixels, frame.yMin * height, 0.01f);
            Assert.AreEqual(1f, frame.yMax, 0.001f);
        }

        [Test]
        public void NarrowCameraFrameKeepsTheSideView()
        {
            const float ASPECT = 0.675f;
            float angle = RoguelikeCameraFrame.GetFieldOfView(60f, ASPECT);

            Assert.AreEqual(Camera.VerticalToHorizontalFieldOfView(60f, 0.9f), Camera.VerticalToHorizontalFieldOfView(angle, ASPECT), 0.01f);
            Assert.AreEqual(60f, RoguelikeCameraFrame.GetFieldOfView(60f, 1.2f));
        }

        [Test]
        public void GameplayWindowEndsWhereTheCameraFrameEnds()
        {
            Transform area = Resources.Load<GameObject>("Prefabs/Views/Roguelike/GameplayView").transform.Find("SafeArea");

            foreach (string part in new[] { "WindowFrame", "HitCover" })
            {
                RectTransform window = (RectTransform)area.Find(part);
                Assert.AreEqual(Vector2.zero, window.anchorMin, part);
                Assert.AreEqual(Vector2.one, window.anchorMax, part);
                Assert.AreEqual(new Vector2(0f, RoguelikeCameraFrame.CONTROLS_HEIGHT), window.offsetMin, part);
                Assert.AreEqual(Vector2.zero, window.offsetMax, part);
            }
        }

        private static bool IsSecretConnection(RoguelikeLevel level, RoguelikeLevelConnection connection)
        {
            return level.Rooms[connection.FirstRoom].Type == RoguelikeRoomType.Secret
                || level.Rooms[connection.SecondRoom].Type == RoguelikeRoomType.Secret;
        }

        private static RoguelikeLevel Generate(int seed)
        {
            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            definitions.Init();
            RoguelikeLevelGenerator generator = new RoguelikeLevelGenerator(definitions, new RoguelikeLevelChecker());
            return generator.Generate(new RoguelikeLevelRequest(seed, definitions.Levels["Level_01"])).Level;
        }

        private static RoguelikeLevelState CreateState()
        {
            return RoguelikeLevelStateMapper.ToState(Generate(1), "Level_01", 1);
        }

        private static RoguelikeLevel CreateSmallLevel()
        {
            string[] rows = { "#####", "#<.S#", "#.>##", "#####" };
            return new RoguelikeLevel(rows, new List<RoguelikeLevelRoom>(), new List<RoguelikeLevelConnection>());
        }

        [Test]
        public void SecretShineMaterialHasAllSettings()
        {
            Material material = Resources.Load<Material>(RoguelikeSecretHintsView.MATERIAL_PATH);

            Assert.IsNotNull(material);
            Assert.IsTrue(material.shader.isSupported);
            Assert.AreEqual("Roguelike/SecretShine", material.shader.name);
            foreach (string setting in new[] { "_Power", "_Width", "_Slant", "_RunSeconds", "_PeriodSeconds" })
                Assert.IsTrue(material.HasProperty(setting), setting);

            Assert.Greater(material.GetFloat("_RunSeconds"), 0f);
            Assert.Greater(material.GetFloat("_PeriodSeconds"), material.GetFloat("_RunSeconds"));
        }

        private Texture2D CreateTexture(int tileCount)
        {
            Texture2D texture = new Texture2D(tileCount, 1);
            _created.Add(texture);
            return texture;
        }

        private RoguelikeLevelStyle CreateStyle(params (char Symbol, RoguelikeStyleCell Cell)[] extraCells)
        {
            Dictionary<char, RoguelikeStyleCell> cells = new Dictionary<char, RoguelikeStyleCell>
            {
                { RoguelikeRoomSymbols.WALL, new RoguelikeStyleCell(_wall) },
                { RoguelikeRoomSymbols.FLOOR, new RoguelikeStyleCell(_floor, _ceiling) },
            };
            foreach ((char symbol, RoguelikeStyleCell cell) in extraCells)
                cells.Add(symbol, cell);

            return new RoguelikeLevelStyle(cells, new RoguelikeStyleLight(new RoguelikeStyleLightDef(), Color.black, ENTRANCE_LIGHT, Color.green));
        }

        private static List<Vector2Int> GetAllCells(RoguelikeLevel level)
        {
            List<Vector2Int> cells = new List<Vector2Int>();
            foreach (Vector2Int cell in new RectInt(0, 0, level.Width, level.Height).allPositionsWithin)
                cells.Add(cell);

            return cells;
        }
    }
}
