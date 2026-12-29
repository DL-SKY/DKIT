using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Rooms;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEditor;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Levels
{
    /// <summary>
    /// Shows a level generated from the current rooms. Saves nothing.
    /// </summary>
    public sealed class RoguelikeLevelWindow : EditorWindow
    {
        private const string MENU_PATH = "Tools/Roguelike/Level";
        private const string WINDOW_TITLE = "Roguelike Level";
        private const int MAX_ROOM_COUNT = 12;
        private const int MAX_FINAL_ROOM_COUNT = 3;
        private const int MAX_COPIES = 5;
        private const int BATCH_SIZE = 500;
        private const float PADDING = 24f;
        private const float MIN_CELL_SIZE = 6f;
        private const float MAX_CELL_SIZE = 20f;
        private const float MIN_CELL_SIZE_WITH_TEXT = 12f;

        [SerializeField] private int _seed = 1;
        [SerializeField] private int _depth = 1;
        [SerializeField] private int _roomCount = 6;
        [SerializeField] private int _finalRoomCount = RoguelikeLevelRequest.DEFAULT_FINAL_ROOM_COUNT;
        [SerializeField] private int _maxRoomCopies = RoguelikeLevelRequest.DEFAULT_MAX_ROOM_COPIES;
        [SerializeField] private int _corridorRoomChance = RoguelikeLevelRequest.DEFAULT_CORRIDOR_ROOM_CHANCE;
        [SerializeField] private bool _hasTreasure;
        [SerializeField] private bool _hasTrader;

        private readonly RoguelikeCellsDrawer _cellsDrawer = new RoguelikeCellsDrawer();
        private RoguelikeLevelGenerationResult _result;
        private string _summary;
        private string _batchReport;
        private Vector2 _scroll;

        [MenuItem(MENU_PATH)]
        public static void Open()
        {
            RoguelikeLevelWindow window = GetWindow<RoguelikeLevelWindow>();
            window.titleContent = new GUIContent(WINDOW_TITLE);
            window.minSize = new Vector2(480f, 480f);
        }

        private void OnEnable()
        {
            Generate();
        }

        private void OnGUI()
        {
            DrawParameters();
            DrawButtons();

            using (EditorGUILayout.ScrollViewScope scope = new EditorGUILayout.ScrollViewScope(_scroll))
            {
                _scroll = scope.scrollPosition;
                if (!string.IsNullOrEmpty(_batchReport))
                    EditorGUILayout.HelpBox(_batchReport, MessageType.Info);

                EditorGUILayout.HelpBox(_summary, _result?.Level == null ? MessageType.Error : MessageType.None);
                DrawMap();
            }
        }

        private void DrawParameters()
        {
            EditorGUI.BeginChangeCheck();
            _seed = EditorGUILayout.DelayedIntField("Seed", _seed);
            _depth = Mathf.Max(1, EditorGUILayout.DelayedIntField("Depth", _depth));
            _finalRoomCount = EditorGUILayout.IntSlider("Rooms with descent", _finalRoomCount, 1, MAX_FINAL_ROOM_COUNT);
            _roomCount = EditorGUILayout.IntSlider(
                "All rooms", _roomCount, RoguelikeLevelRequest.GetMinRoomCount(_finalRoomCount), MAX_ROOM_COUNT);
            _maxRoomCopies = EditorGUILayout.IntSlider("Max same rooms", _maxRoomCopies, 1, MAX_COPIES);
            _corridorRoomChance = EditorGUILayout.IntSlider(
                "Corridor rooms, %", _corridorRoomChance, 0, RoguelikeLevelRequest.MAX_CORRIDOR_ROOM_CHANCE);
            _hasTreasure = EditorGUILayout.Toggle("Allow treasure", _hasTreasure);
            _hasTrader = EditorGUILayout.Toggle("Allow trader", _hasTrader);
            if (EditorGUI.EndChangeCheck())
                Generate();
        }

        private void DrawButtons()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Previous seed"))
                    ChangeSeed(_seed - 1);

                if (GUILayout.Button("Next seed"))
                    ChangeSeed(_seed + 1);

                if (GUILayout.Button("Random seed"))
                    ChangeSeed(Random.Range(1, int.MaxValue));

                if (GUILayout.Button("Reload rooms"))
                    Generate();

                if (GUILayout.Button("Test " + BATCH_SIZE + " levels"))
                    TestBatch();
            }
        }

        private void DrawMap()
        {
            RoguelikeLevel level = _result?.Level;
            if (level == null)
                return;

            float cellSize = Mathf.Clamp(Mathf.Floor((position.width - PADDING) / level.Width), MIN_CELL_SIZE, MAX_CELL_SIZE);
            float width = level.Width * cellSize;
            float height = level.Height * cellSize;
            Rect area = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            if (Event.current.type == EventType.Repaint)
                _cellsDrawer.DrawCells(area, level.Rows, cellSize, cellSize >= MIN_CELL_SIZE_WITH_TEXT);
        }

        private void ChangeSeed(int seed)
        {
            _seed = seed;
            GUIUtility.keyboardControl = 0;
            Generate();
        }

        private void Generate()
        {
            RoguelikeLevelGenerator generator = CreateGenerator(out _);
            _result = generator.Generate(CreateRequest(_seed));
            _summary = Describe(_result);
            Repaint();
        }

        private void TestBatch()
        {
            RoguelikeLevelGenerator generator = CreateGenerator(out RoguelikeDefinitionsManager definitions);
            RoguelikeLevelBatchReport report = new RoguelikeLevelBatchReport(definitions, generator);
            try
            {
                _batchReport = report.Build(_seed, BATCH_SIZE, CreateRequest, ShowProgress);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private RoguelikeLevelRequest CreateRequest(int seed)
        {
            List<RoguelikeRoomType> specialTypes = new List<RoguelikeRoomType>();
            if (_hasTreasure)
                specialTypes.Add(RoguelikeRoomType.Treasure);

            if (_hasTrader)
                specialTypes.Add(RoguelikeRoomType.Trader);

            return new RoguelikeLevelRequest(
                seed, _depth, _roomCount, _finalRoomCount, _maxRoomCopies, specialTypes, _corridorRoomChance);
        }

        private static void ShowProgress(float progress)
        {
            EditorUtility.DisplayProgressBar(WINDOW_TITLE, "Generating " + BATCH_SIZE + " levels", progress);
        }

        // Definitions are loaded again every time to pick up rooms changed in the editor.
        private static RoguelikeLevelGenerator CreateGenerator(out RoguelikeDefinitionsManager definitions)
        {
            definitions = new RoguelikeDefinitionsManager();
            definitions.Init();
            return new RoguelikeLevelGenerator(definitions, new RoguelikeLevelChecker());
        }

        private static string Describe(RoguelikeLevelGenerationResult result)
        {
            RoguelikeLevel level = result.Level;
            if (level == null)
                return "The level was not generated. Check rooms with Test definitions in Tools/Roguelike/Cheats.";

            IEnumerable<string> roomIds = level.Rooms.Select(room => room.RoomId);
            return "Size " + level.Width + "x" + level.Height
                + ", steps to the nearest descent " + RoguelikeLevelBatchReport.GetPathLength(level)
                + ", loops " + level.LoopCount
                + ", attempts " + result.AttemptCount
                + (result.IsFallback ? ", FALLBACK" : string.Empty)
                + "\nRooms: " + string.Join(", ", roomIds);
        }
    }
}
