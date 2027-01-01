using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Editor.Rooms;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEditor;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Levels
{
    /// <summary>
    /// Edits level definitions and shows levels generated from them, unsaved changes included.
    /// </summary>
    public sealed class RoguelikeLevelWindow : EditorWindow
    {
        private const string MENU_PATH = "Tools/Roguelike/Level";
        private const string WINDOW_TITLE = "Roguelike Level";
        private const int MAX_ROOM_COUNT = 12;
        private const int MAX_FINAL_ROOM_COUNT = 3;
        private const int MAX_COPIES = 5;
        private const int NEW_LEVEL_ROOM_COUNT = 6;
        private const int NEW_LEVEL_FINAL_ROOM_COUNT = 1;
        private const int NEW_LEVEL_ROOM_COPIES = 2;
        private const int NEW_LEVEL_CORRIDOR_ROOM_CHANCE = 30;
        private const int NEW_LEVEL_SECRET_ROOM_CHANCE = 40;
        private const int NEW_LEVEL_ENEMY_COUNT = 5;
        private const int MAX_ENEMY_COUNT = 30;
        private const int BATCH_SIZE = 500;
        private const float PADDING = 24f;
        private const float MIN_CELL_SIZE = 6f;
        private const float MAX_CELL_SIZE = 20f;
        private const float MIN_CELL_SIZE_WITH_TEXT = 12f;
        private const float LEGEND_ITEM_WIDTH = 150f;
        private const float LEGEND_CELL_SIZE = 18f;
        private const float LEGEND_LINE_HEIGHT = 21f;
        private const float LEGEND_CAPTION_GAP = 5f;
        private const float APPLY_BUTTON_WIDTH = 110f;
        private const float SAVE_BUTTON_WIDTH = 160f;
        private const string PASSAGE_CAPTION = "Passage";

        [SerializeField] private RoguelikeLevelDocument _document;
        [SerializeField] private string _levelId;
        [SerializeField] private string _selectedId;
        [SerializeField] private string _savedText;
        [SerializeField] private string _savedJson;
        [SerializeField] private string _parseError;
        [SerializeField] private string _nameInput = string.Empty;
        [SerializeField] private int _seed = 1;
        [SerializeField] private bool _isRoomListOpen = true;
        [SerializeField] private bool _isLootOpen;
        [SerializeField] private bool _isLegendOpen = true;

        private readonly RoguelikeLevelFiles _files = new RoguelikeLevelFiles();
        private readonly RoguelikeLevelRoomsDrawer _roomsDrawer = new RoguelikeLevelRoomsDrawer();
        private readonly RoguelikeLootDrawer _lootDrawer = new RoguelikeLootDrawer();
        private readonly RoguelikeCellsDrawer _cellsDrawer = new RoguelikeCellsDrawer();
        private readonly List<string> _issues = new List<string>();
        private List<string> _levelIds = new List<string>();
        private List<string> _styles = new List<string>();
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeLevelGenerationResult _result;
        private string _summary;
        private string _batchReport;
        private Vector2 _scroll;
        private Action _pendingAction;

        private bool HasLevel => !string.IsNullOrEmpty(_levelId);
        private bool IsEditable => HasLevel && string.IsNullOrEmpty(_parseError);

        [MenuItem(MENU_PATH)]
        public static void Open()
        {
            RoguelikeLevelWindow window = GetWindow<RoguelikeLevelWindow>();
            window.titleContent = new GUIContent(WINDOW_TITLE);
            window.minSize = new Vector2(480f, 480f);
        }

        public override void SaveChanges()
        {
            // The base call marks the window as saved, so it is skipped when the user cancels.
            if (Save())
                base.SaveChanges();
        }

        private void OnEnable()
        {
            if (_document == null)
            {
                _document = CreateInstance<RoguelikeLevelDocument>();
                _document.hideFlags = HideFlags.DontSave;
                _levelId = null;
            }

            saveChangesMessage = "The level has unsaved changes. Save them?";
            Undo.undoRedoPerformed += Generate;
            ReloadDefinitions();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Generate;
        }

        private void OnDestroy()
        {
            if (_document == null)
                return;

            Undo.ClearUndo(_document);
            DestroyImmediate(_document);
        }

        private void OnFocus()
        {
            // Files may change outside the window.
            _levelIds = _files.GetIds();
        }

        private void OnGUI()
        {
            DrawLevelBar();
            if (!HasLevel)
                EditorGUILayout.HelpBox("Select a level definition and apply its settings, or enter a name and create one.", MessageType.Info);
            else if (!IsEditable)
                EditorGUILayout.HelpBox("Level '" + _levelId + "' is broken, fix the file by hand. " + _parseError, MessageType.Error);
            else
                DrawLevel();

            // Actions change the layout and open dialogs, so they run after all controls are drawn.
            if (_pendingAction == null)
                return;

            Action action = _pendingAction;
            _pendingAction = null;
            action();
            Repaint();
            GUIUtility.ExitGUI();
        }

        private void DrawLevelBar()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                int current = _levelIds.IndexOf(_selectedId);
                int selected = EditorGUILayout.Popup("Level definition", current, _levelIds.ToArray());
                if (selected != current)
                    _selectedId = _levelIds[selected];

                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(_selectedId)))
                {
                    if (GUILayout.Button("Apply settings", GUILayout.Width(APPLY_BUTTON_WIDTH)))
                        _pendingAction = ApplySelected;
                }
            }

            // The list may point to another definition, so the one in use is named separately.
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Settings in use", HasLevel ? _levelId + (hasUnsavedChanges ? ", changed" : string.Empty) : "none");
                using (new EditorGUI.DisabledScope(!hasUnsavedChanges))
                {
                    if (GUILayout.Button(HasLevel ? "Save to " + _levelId : "Save", GUILayout.Width(SAVE_BUTTON_WIDTH)))
                        _pendingAction = () => Save();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                _nameInput = EditorGUILayout.TextField("New level name", _nameInput);
                if (GUILayout.Button("Create", GUILayout.Width(60f)))
                    _pendingAction = () => CreateLevel(BuildNewLevel());

                using (new EditorGUI.DisabledScope(!IsEditable))
                {
                    if (GUILayout.Button("Copy", GUILayout.Width(60f)))
                    {
                        RoguelikeLevelDef copy = _document.ToDefinition(null);
                        _pendingAction = () => CreateLevel(copy);
                    }
                }
            }
        }

        private void DrawLevel()
        {
            DrawSeed();
            using (EditorGUILayout.ScrollViewScope scope = new EditorGUILayout.ScrollViewScope(_scroll))
            {
                _scroll = scope.scrollPosition;
                DrawStyle();
                DrawParameters();
                DrawEnemies();
                DrawLoot();
                DrawRooms();
                if (_issues.Count > 0)
                    EditorGUILayout.HelpBox(string.Join("\n", _issues), MessageType.Warning);

                if (!string.IsNullOrEmpty(_batchReport))
                    EditorGUILayout.HelpBox(_batchReport, MessageType.Info);

                EditorGUILayout.HelpBox(_summary, _result?.Level == null ? MessageType.Error : MessageType.None);
                DrawLegend();
                DrawMap();
            }
        }

        private void DrawSeed()
        {
            EditorGUI.BeginChangeCheck();
            int seed = EditorGUILayout.DelayedIntField("Seed (not saved)", _seed);
            if (EditorGUI.EndChangeCheck())
                ChangeSeed(seed);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Previous seed"))
                    ChangeSeed(_seed - 1);

                if (GUILayout.Button("Next seed"))
                    ChangeSeed(_seed + 1);

                if (GUILayout.Button("Random seed"))
                    ChangeSeed(UnityEngine.Random.Range(1, int.MaxValue));

                if (GUILayout.Button("Reload rooms"))
                    _pendingAction = ReloadDefinitions;

                if (GUILayout.Button("Test " + BATCH_SIZE + " levels"))
                    _pendingAction = TestBatch;
            }
        }

        private void DrawStyle()
        {
            // An unknown style shows as an empty choice, the warning below names it.
            int current = _styles.IndexOf(_document.Style);
            int selected = EditorGUILayout.Popup("Style", current, _styles.ToArray());
            if (selected == current)
                return;

            Undo.RecordObject(_document, "Edit level style");
            _document.Style = _styles[selected];
            Generate();
        }

        private void DrawParameters()
        {
            EditorGUI.BeginChangeCheck();
            int finalRoomCount = EditorGUILayout.IntSlider("Rooms with descent", _document.FinalRoomCount, 1, MAX_FINAL_ROOM_COUNT);
            int minRoomCount = RoguelikeLevelRequest.GetMinRoomCount(finalRoomCount);
            int roomCount = EditorGUILayout.IntSlider("All rooms", _document.RoomCount, minRoomCount, MAX_ROOM_COUNT);
            int maxRoomCopies = EditorGUILayout.IntSlider("Max same rooms", _document.MaxRoomCopies, 1, MAX_COPIES);
            int corridorRoomChance = EditorGUILayout.IntSlider(
                "Corridor rooms, %", _document.CorridorRoomChance, 0, RoguelikeLevelRequest.MAX_CORRIDOR_ROOM_CHANCE);
            int secretRoomChance = EditorGUILayout.IntSlider(
                "Secret rooms, %", _document.SecretRoomChance, 0, RoguelikeLevelRequest.MAX_SECRET_ROOM_CHANCE);
            if (!EditorGUI.EndChangeCheck())
                return;

            Undo.RecordObject(_document, "Edit level");
            _document.FinalRoomCount = finalRoomCount;
            _document.RoomCount = Mathf.Max(roomCount, minRoomCount);
            _document.MaxRoomCopies = maxRoomCopies;
            _document.CorridorRoomChance = corridorRoomChance;
            _document.SecretRoomChance = secretRoomChance;
            Generate();
        }

        // Enemies do not affect generation, so the map stays the same.
        private void DrawEnemies()
        {
            EditorGUI.BeginChangeCheck();
            int enemyCount = EditorGUILayout.IntSlider("Enemies", _document.EnemyCount, 0, MAX_ENEMY_COUNT);
            Dictionary<string, int> weights = new Dictionary<string, int>();
            EditorGUI.indentLevel++;
            foreach (string enemyId in _definitions.Enemies.Keys.Union(_document.Enemies.Select(enemy => enemy.Id)).OrderBy(id => id, StringComparer.Ordinal))
            {
                int weight = _document.Enemies.Find(enemy => enemy.Id == enemyId)?.Weight ?? 0;
                weights[enemyId] = Mathf.Max(EditorGUILayout.IntField(enemyId + ", weight", weight), 0);
            }

            EditorGUI.indentLevel--;
            if (!EditorGUI.EndChangeCheck())
                return;

            Undo.RecordObject(_document, "Edit level enemies");
            _document.EnemyCount = enemyCount;
            _document.Enemies = weights
                .Where(pair => pair.Value > 0)
                .Select(pair => new RoguelikeLevelEnemyDef { Id = pair.Key, Weight = pair.Value })
                .ToList();
            Generate();
        }

        // Things do not affect generation either.
        private void DrawLoot()
        {
            _isLootOpen = EditorGUILayout.Foldout(_isLootOpen, "Loot", true);
            if (!_isLootOpen)
                return;

            // The drawer changes a copy, so Undo gets the state before the change.
            RoguelikeLootDef loot = _document.ToDefinition(_levelId).Loot;
            if (!_lootDrawer.Draw(loot, _definitions.Items.Keys))
                return;

            Undo.RecordObject(_document, "Edit level loot");
            _document.Loot = loot;
            Generate();
        }

        private void DrawRooms()
        {
            _isRoomListOpen = EditorGUILayout.Foldout(_isRoomListOpen, "Allowed rooms: " + _document.Rooms.Count, true);
            if (_isRoomListOpen)
                _roomsDrawer.Draw(_definitions.Rooms, _document.Rooms, position.width - PADDING, SetRoomAllowed);
        }

        private void SetRoomAllowed(string roomId, bool isAllowed)
        {
            _pendingAction = () =>
            {
                Undo.RecordObject(_document, "Edit level rooms");
                _document.SetRoomAllowed(roomId, isAllowed);
                Generate();
            };
        }

        private void DrawLegend()
        {
            _isLegendOpen = EditorGUILayout.Foldout(_isLegendOpen, "Legend", true);
            if (!_isLegendOpen)
                return;

            // A finished level has no possible passages: they are either connected or replaced with walls.
            List<RoguelikeRoomSymbolStyles.Style> styles = RoguelikeRoomSymbolStyles.ALL
                .Where(style => style.Symbol != RoguelikeRoomSymbols.POSSIBLE_PASSAGE)
                .ToList();
            int columns = Mathf.Max(1, Mathf.FloorToInt((position.width - PADDING) / LEGEND_ITEM_WIDTH));
            int lines = (styles.Count + columns - 1) / columns;
            Rect area = GUILayoutUtility.GetRect(LEGEND_ITEM_WIDTH, lines * LEGEND_LINE_HEIGHT);
            for (int i = 0; i < styles.Count; i++)
            {
                float x = area.x + i % columns * LEGEND_ITEM_WIDTH;
                float y = area.y + i / columns * LEGEND_LINE_HEIGHT;
                _cellsDrawer.DrawCell(new Rect(x, y, LEGEND_CELL_SIZE, LEGEND_CELL_SIZE), styles[i].Symbol, true);

                float captionX = x + LEGEND_CELL_SIZE + LEGEND_CAPTION_GAP;
                string caption = styles[i].Symbol == RoguelikeRoomSymbols.REQUIRED_PASSAGE ? PASSAGE_CAPTION : styles[i].Caption;
                GUI.Label(new Rect(captionX, y, x + LEGEND_ITEM_WIDTH - captionX, LEGEND_CELL_SIZE), caption);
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

        /// <summary>
        /// Picks up rooms and levels changed outside the window.
        /// </summary>
        private void ReloadDefinitions()
        {
            _definitions = new RoguelikeDefinitionsManager();
            _definitions.Init();
            _levelIds = _files.GetIds();
            _styles = _definitions.Styles.Keys.OrderBy(id => id, StringComparer.Ordinal).ToList();

            bool isSelectionLost = !HasLevel || !_files.Exists(_levelId);
            if (isSelectionLost && !hasUnsavedChanges)
                Select(_levelIds.FirstOrDefault());
            else
                Generate();
        }

        private void Generate()
        {
            _result = null;
            _summary = string.Empty;
            _issues.Clear();
            hasUnsavedChanges = false;
            if (IsEditable)
            {
                RoguelikeLevelDef definition = _document.ToDefinition(_levelId);
                hasUnsavedChanges = RoguelikeLevelFiles.ToJson(definition) != _savedJson;
                RoguelikeLevelsValidation.CheckLevel(definition, _definitions, _issues);
                RoguelikeEnemiesValidation.CheckLevel(definition, _definitions, _issues);
                RoguelikeLootValidation.CheckLevel(definition, _definitions, _issues);
                try
                {
                    _result = CreateGenerator().Generate(new RoguelikeLevelRequest(_seed, definition));
                    _summary = Describe(_result);
                }
                catch (ArgumentOutOfRangeException exception)
                {
                    _summary = "The level settings are wrong: " + exception.ParamName + ".";
                }
            }

            Repaint();
        }

        private void TestBatch()
        {
            // Wrong settings are already shown in the summary.
            if (_result == null)
                return;

            RoguelikeLevelBatchReport report = new RoguelikeLevelBatchReport(CreateGenerator());
            try
            {
                _batchReport = report.Build(_document.ToDefinition(_levelId), _seed, BATCH_SIZE, ShowProgress);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private RoguelikeLevelGenerator CreateGenerator()
        {
            return new RoguelikeLevelGenerator(_definitions, new RoguelikeLevelChecker());
        }

        /// <summary>
        /// Replaces the window settings with the ones from the file of the selected definition.
        /// </summary>
        private void ApplySelected()
        {
            // Discarding changes also moves the list back to the current definition.
            string id = _selectedId;
            bool isConfirmed = id == _levelId ? ConfirmDiscard() : ConfirmUnsavedChanges();
            if (isConfirmed)
                Select(id);
        }

        private void Select(string id)
        {
            _levelId = id != null && _files.Exists(id) ? id : null;
            _selectedId = _levelId;
            _savedText = null;
            _savedJson = null;
            _parseError = null;
            _batchReport = null;
            if (HasLevel)
            {
                _savedText = _files.ReadText(id);
                RoguelikeLevelDef definition = _files.Parse(id, _savedText, out _parseError);
                if (definition != null)
                {
                    _savedJson = RoguelikeLevelFiles.ToJson(definition);
                    _document.Load(definition);
                }
            }

            // Undo must not bring settings of the previous level into this one.
            Undo.ClearUndo(_document);
            GUIUtility.keyboardControl = 0;
            Generate();
        }

        /// <summary>
        /// Returns false when the user wants to stay on the current level.
        /// </summary>
        private bool ConfirmUnsavedChanges()
        {
            if (!hasUnsavedChanges)
                return true;

            int answer = EditorUtility.DisplayDialogComplex(
                WINDOW_TITLE, "Level '" + _levelId + "' has unsaved changes.", "Save", "Cancel", "Discard");
            switch (answer)
            {
                case 0:
                    return Save();
                case 2:
                    Select(_levelId);
                    return true;
                default:
                    return false;
            }
        }

        private bool Save()
        {
            if (!IsEditable)
                return false;

            bool isChangedOutside = !_files.Exists(_levelId) || _files.ReadText(_levelId) != _savedText;
            if (isChangedOutside && !EditorUtility.DisplayDialog(
                WINDOW_TITLE, "The file of level '" + _levelId + "' was changed or deleted outside this window. Overwrite it?", "Overwrite", "Cancel"))
                return false;

            string json = RoguelikeLevelFiles.ToJson(_document.ToDefinition(_levelId));
            _files.Write(_levelId, json);
            _savedText = json;
            _savedJson = json;
            hasUnsavedChanges = false;
            return true;
        }

        private bool ConfirmDiscard()
        {
            return !hasUnsavedChanges || EditorUtility.DisplayDialog(
                WINDOW_TITLE, "Discard all unsaved changes of level '" + _levelId + "'?", "Discard", "Cancel");
        }

        private void CreateLevel(RoguelikeLevelDef definition)
        {
            string id = _nameInput?.Trim();
            string error = _files.CheckNewId(id);
            if (error != null)
            {
                EditorUtility.DisplayDialog(WINDOW_TITLE, error, "OK");
                return;
            }

            if (!ConfirmUnsavedChanges())
                return;

            _files.Write(id, RoguelikeLevelFiles.ToJson(definition));
            _levelIds = _files.GetIds();
            Select(id);
        }

        /// <summary>
        /// Every room is allowed except a treasure and a trader.
        /// </summary>
        private RoguelikeLevelDef BuildNewLevel()
        {
            return new RoguelikeLevelDef
            {
                Style = RoguelikeLevelStyleDef.DEFAULT_ID,
                RoomCount = NEW_LEVEL_ROOM_COUNT,
                FinalRoomCount = NEW_LEVEL_FINAL_ROOM_COUNT,
                MaxRoomCopies = NEW_LEVEL_ROOM_COPIES,
                CorridorRoomChance = NEW_LEVEL_CORRIDOR_ROOM_CHANCE,
                SecretRoomChance = NEW_LEVEL_SECRET_ROOM_CHANCE,
                Rooms = _definitions.Rooms.Values
                    .Where(room => room.Type != RoguelikeRoomType.Treasure
                        && room.Type != RoguelikeRoomType.Trader
                        && room.Type != RoguelikeRoomType.Quest)
                    .Select(room => room.Id)
                    .OrderBy(id => id, StringComparer.Ordinal)
                    .ToList(),
                EnemyCount = NEW_LEVEL_ENEMY_COUNT,
                Enemies = _definitions.Enemies.Keys
                    .OrderBy(id => id, StringComparer.Ordinal)
                    .Select(id => new RoguelikeLevelEnemyDef { Id = id, Weight = 1 })
                    .ToList(),
                Loot = new RoguelikeLootDef { SureItems = new List<string>(), Items = new List<RoguelikeLootItemDef>() },
            };
        }

        private static void ShowProgress(float progress)
        {
            EditorUtility.DisplayProgressBar(WINDOW_TITLE, "Generating " + BATCH_SIZE + " levels", progress);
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
