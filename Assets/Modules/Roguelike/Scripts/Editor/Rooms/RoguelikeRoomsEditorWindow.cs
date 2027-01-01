using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEditor;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Rooms
{
    /// <summary>
    /// Creates, changes and deletes room templates. Problems are shown but do not forbid saving.
    /// </summary>
    public sealed class RoguelikeRoomsEditorWindow : EditorWindow
    {
        private const string MENU_PATH = "Tools/Roguelike/Rooms";
        private const string WINDOW_TITLE = "Roguelike Rooms";
        private const string ALL_TYPES_CAPTION = "All types";
        private const float LIST_WIDTH = 230f;
        private const float PALETTE_WIDTH = 170f;
        private const float PADDING = 40f;
        private const float MIN_CELL_SIZE = 16f;
        private const float MAX_CELL_SIZE = 32f;
        private const float PREVIEW_CELL_SIZE = 7f;
        private const float PREVIEW_GAP = 10f;
        private const int LEFT_BUTTON = 0;
        private const int RIGHT_BUTTON = 1;
        private const int NEW_ROOM_SIZE = 7;
        private const int NEW_CORRIDOR_HEIGHT = 3;
        private const int NEW_SECRET_ROOM_SIZE = 5;

        [SerializeField] private RoguelikeRoomDocument _document;
        [SerializeField] private string _roomId;
        [SerializeField] private string _savedText;
        [SerializeField] private string _savedJson;
        [SerializeField] private string _parseError;
        [SerializeField] private string _nameInput = string.Empty;
        [SerializeField] private string _search = string.Empty;
        [SerializeField] private RoguelikeRoomType _typeFilter;
        [SerializeField] private RoguelikeRoomType _newRoomType = RoguelikeRoomType.Normal;
        [SerializeField] private char _brush = RoguelikeRoomSymbols.FLOOR;
        [SerializeField] private bool _isPreviewOpen = true;

        private readonly RoguelikeRoomFiles _files = new RoguelikeRoomFiles();
        private readonly List<RoomEntry> _entries = new List<RoomEntry>();
        private readonly RoguelikeCellsDrawer _cellsDrawer = new RoguelikeCellsDrawer();
        private readonly List<string> _issues = new List<string>();
        private List<List<string>> _variants = new List<List<string>>();
        private Vector2 _listScroll;
        private Vector2 _roomScroll;
        private Action _pendingAction;
        private int _strokeUndoGroup;

        private bool HasRoom => !string.IsNullOrEmpty(_roomId);
        private bool IsEditable => HasRoom && string.IsNullOrEmpty(_parseError);

        [MenuItem(MENU_PATH)]
        public static void Open()
        {
            RoguelikeRoomsEditorWindow window = GetWindow<RoguelikeRoomsEditorWindow>();
            window.titleContent = new GUIContent(WINDOW_TITLE);
            window.minSize = new Vector2(760f, 480f);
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
                _document = CreateInstance<RoguelikeRoomDocument>();
                _document.hideFlags = HideFlags.DontSave;
                ClearSelection();
            }

            saveChangesMessage = "The room has unsaved changes. Save them?";
            Undo.undoRedoPerformed += Repaint;
            RefreshList();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Repaint;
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
            RefreshList();
        }

        private void OnGUI()
        {
            if (Event.current.type == EventType.Layout)
                RefreshState();

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawListPanel();
                DrawRoomPanel();
            }

            // Actions change the layout and open dialogs, so they run after all controls are drawn.
            if (_pendingAction == null)
                return;

            Action action = _pendingAction;
            _pendingAction = null;
            action();
            Repaint();
            GUIUtility.ExitGUI();
        }

        private void RefreshState()
        {
            _issues.Clear();
            if (!IsEditable)
            {
                hasUnsavedChanges = false;
                _variants.Clear();
                return;
            }

            RoguelikeRoomDef definition = _document.ToDefinition(_roomId);
            RoguelikeRoomsValidation.CheckRoom(definition, _issues);
            hasUnsavedChanges = RoguelikeRoomFiles.ToJson(definition) != _savedJson;
            _variants = RoguelikeRoomTransforms.GetVariants(_document.Rows, _document.IsTransformLocked);
        }

        private void DrawListPanel()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(LIST_WIDTH)))
            {
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
                _typeFilter = DrawTypeFilter(_typeFilter);

                using (EditorGUILayout.ScrollViewScope scope = new EditorGUILayout.ScrollViewScope(_listScroll))
                {
                    _listScroll = scope.scrollPosition;
                    foreach (RoomEntry entry in _entries)
                    {
                        if (IsVisible(entry))
                            DrawEntry(entry);
                    }
                }

                DrawFileActions();
            }
        }

        private static RoguelikeRoomType DrawTypeFilter(RoguelikeRoomType current)
        {
            string[] names = Enum.GetNames(typeof(RoguelikeRoomType));
            names[(int)RoguelikeRoomType.None] = ALL_TYPES_CAPTION;
            return (RoguelikeRoomType)EditorGUILayout.Popup((int)current, names);
        }

        private bool IsVisible(RoomEntry entry)
        {
            return (_typeFilter == RoguelikeRoomType.None || entry.Type == _typeFilter)
                && entry.Id.IndexOf(_search ?? string.Empty, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void DrawEntry(RoomEntry entry)
        {
            bool isSelected = entry.Id == _roomId;
            string caption = entry.Id + (isSelected && hasUnsavedChanges ? " *" : string.Empty)
                + "  (" + (entry.IsBroken ? "broken" : entry.Type.ToString()) + ")"
                + (entry.HasIssues ? "  !" : string.Empty);

            string id = entry.Id;
            if (GUILayout.Toggle(isSelected, caption, "Button") && !isSelected)
                _pendingAction = () => SelectWithConfirmation(id);
        }

        private void DrawFileActions()
        {
            EditorGUILayout.LabelField("Name");
            _nameInput = EditorGUILayout.TextField(_nameInput);
            _newRoomType = (RoguelikeRoomType)EditorGUILayout.EnumPopup("New room type", _newRoomType);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Create"))
                    _pendingAction = CreateRoom;

                using (new EditorGUI.DisabledScope(!IsEditable))
                {
                    if (GUILayout.Button("Copy"))
                        _pendingAction = CopyRoom;
                }

                using (new EditorGUI.DisabledScope(!HasRoom))
                {
                    if (GUILayout.Button("Rename"))
                        _pendingAction = RenameRoom;

                    if (GUILayout.Button("Delete"))
                        _pendingAction = DeleteRoom;
                }
            }
        }

        private void DrawRoomPanel()
        {
            using (new EditorGUILayout.VerticalScope())
            {
                if (!HasRoom)
                {
                    EditorGUILayout.HelpBox("Select a room or enter a name and create one.", MessageType.Info);
                    return;
                }

                if (!IsEditable)
                {
                    EditorGUILayout.HelpBox("Room '" + _roomId + "' is broken, fix the file by hand. " + _parseError, MessageType.Error);
                    return;
                }

                DrawRoomToolbar();
                using (EditorGUILayout.ScrollViewScope scope = new EditorGUILayout.ScrollViewScope(_roomScroll))
                {
                    _roomScroll = scope.scrollPosition;
                    DrawProperties();
                    EditorGUILayout.Space(6f);
                    DrawSizeButtons();
                    EditorGUILayout.Space(6f);

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        DrawPalette();
                        DrawGrid();
                        GUILayout.FlexibleSpace();
                    }

                    EditorGUILayout.Space(6f);
                    DrawIssues();
                    DrawPreview();
                }
            }
        }

        private void DrawRoomToolbar()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(_roomId + (hasUnsavedChanges ? " *" : string.Empty), EditorStyles.boldLabel);
                using (new EditorGUI.DisabledScope(!hasUnsavedChanges))
                {
                    if (GUILayout.Button("Revert", GUILayout.Width(80f)))
                        _pendingAction = RevertRoom;

                    if (GUILayout.Button("Save", GUILayout.Width(80f)))
                        _pendingAction = () => Save();
                }
            }
        }

        private void DrawProperties()
        {
            EditorGUI.BeginChangeCheck();
            RoguelikeRoomType type = (RoguelikeRoomType)EditorGUILayout.EnumPopup("Type", _document.Type);
            int weight = EditorGUILayout.IntField("Weight", _document.Weight);
            bool isTransformLocked = EditorGUILayout.Toggle("Forbid rotation", _document.IsTransformLocked);
            if (!EditorGUI.EndChangeCheck())
                return;

            Undo.RecordObject(_document, "Edit room properties");
            _document.Type = type;
            _document.Weight = weight;
            _document.IsTransformLocked = isTransformLocked;
        }

        private void DrawSizeButtons()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Size " + _document.Width + "x" + _document.Height, GUILayout.Width(80f));
                DrawSizePair("Left", _document.Width, () => _document.AddColumn(true), () => _document.RemoveColumn(true));
                DrawSizePair("Right", _document.Width, () => _document.AddColumn(false), () => _document.RemoveColumn(false));
                DrawSizePair("Top", _document.Height, () => _document.AddRow(true), () => _document.RemoveRow(true));
                DrawSizePair("Bottom", _document.Height, () => _document.AddRow(false), () => _document.RemoveRow(false));
                GUILayout.FlexibleSpace();
            }
        }

        private void DrawSizePair(string caption, int size, Action add, Action remove)
        {
            GUILayout.Label(caption, GUILayout.ExpandWidth(false));
            using (new EditorGUI.DisabledScope(size <= RoguelikeRoomsValidation.MIN_SIZE))
            {
                if (GUILayout.Button("-", GUILayout.Width(22f)))
                    _pendingAction = () => Resize(remove);
            }

            using (new EditorGUI.DisabledScope(size >= RoguelikeRoomsValidation.MAX_SIZE))
            {
                if (GUILayout.Button("+", GUILayout.Width(22f)))
                    _pendingAction = () => Resize(add);
            }
        }

        private void Resize(Action change)
        {
            Undo.RecordObject(_document, "Resize room");
            change();
        }

        private void DrawPalette()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(PALETTE_WIDTH)))
            {
                foreach (RoguelikeRoomSymbolStyles.Style style in RoguelikeRoomSymbolStyles.ALL)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        Rect swatch = GUILayoutUtility.GetRect(20f, 20f, GUILayout.Width(20f), GUILayout.Height(20f));
                        _cellsDrawer.DrawCell(swatch, style.Symbol, true);
                        if (GUILayout.Toggle(_brush == style.Symbol, style.Caption, "Button", GUILayout.Height(20f)))
                            _brush = style.Symbol;
                    }
                }

                EditorGUILayout.LabelField("Left button paints,", EditorStyles.miniLabel);
                EditorGUILayout.LabelField("right button picks a symbol.", EditorStyles.miniLabel);
            }
        }

        private void DrawGrid()
        {
            float availableWidth = position.width - LIST_WIDTH - PALETTE_WIDTH - PADDING;
            float cellSize = Mathf.Clamp(Mathf.Floor(availableWidth / _document.Width), MIN_CELL_SIZE, MAX_CELL_SIZE);
            float width = cellSize * _document.Width;
            float height = cellSize * _document.Height;
            Rect grid = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));

            HandleGridInput(grid, cellSize);
            if (Event.current.type == EventType.Repaint)
                _cellsDrawer.DrawCells(grid, _document.Rows, cellSize, true);
        }

        private void HandleGridInput(Rect grid, float cellSize)
        {
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            Event current = Event.current;
            switch (current.GetTypeForControl(controlId))
            {
                case EventType.MouseDown when grid.Contains(current.mousePosition):
                    if (current.button == LEFT_BUTTON)
                    {
                        // One stroke is one undo step.
                        Undo.IncrementCurrentGroup();
                        _strokeUndoGroup = Undo.GetCurrentGroup();
                        GUIUtility.hotControl = controlId;
                        GUIUtility.keyboardControl = 0;
                        Paint(grid, cellSize, current.mousePosition);
                        current.Use();
                    }
                    else if (current.button == RIGHT_BUTTON && TryGetCell(grid, cellSize, current.mousePosition, out int row, out int column))
                    {
                        _brush = _document.Rows[row][column];
                        current.Use();
                    }

                    break;

                case EventType.MouseDrag when GUIUtility.hotControl == controlId:
                    Paint(grid, cellSize, current.mousePosition);
                    current.Use();
                    break;

                case EventType.MouseUp when GUIUtility.hotControl == controlId:
                    GUIUtility.hotControl = 0;
                    Undo.CollapseUndoOperations(_strokeUndoGroup);
                    current.Use();
                    break;
            }
        }

        private void Paint(Rect grid, float cellSize, Vector2 mousePosition)
        {
            if (!TryGetCell(grid, cellSize, mousePosition, out int row, out int column) || _document.Rows[row][column] == _brush)
                return;

            Undo.RecordObject(_document, "Paint room");
            _document.SetCell(row, column, _brush);
        }

        private bool TryGetCell(Rect grid, float cellSize, Vector2 mousePosition, out int row, out int column)
        {
            row = Mathf.FloorToInt((mousePosition.y - grid.y) / cellSize);
            column = Mathf.FloorToInt((mousePosition.x - grid.x) / cellSize);
            return row >= 0 && row < _document.Height && column >= 0 && column < _document.Width;
        }

        private void DrawIssues()
        {
            if (_issues.Count == 0)
            {
                EditorGUILayout.HelpBox("The room is valid.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox(string.Join("\n", _issues), MessageType.Warning);
        }

        private void DrawPreview()
        {
            _isPreviewOpen = EditorGUILayout.Foldout(_isPreviewOpen, "Rotations and mirrored versions: " + _variants.Count, true);
            if (!_isPreviewOpen)
                return;

            // Every variant takes a square, so rotated rooms stay aligned.
            float side = Mathf.Max(_document.Width, _document.Height) * PREVIEW_CELL_SIZE;
            float availableWidth = position.width - LIST_WIDTH - PADDING;
            int columns = Mathf.Max(1, Mathf.FloorToInt(availableWidth / (side + PREVIEW_GAP)));
            int lines = (_variants.Count + columns - 1) / columns;
            Rect area = GUILayoutUtility.GetRect(columns * (side + PREVIEW_GAP), lines * (side + PREVIEW_GAP), GUILayout.ExpandWidth(false));
            if (Event.current.type != EventType.Repaint)
                return;

            for (int i = 0; i < _variants.Count; i++)
            {
                float x = area.x + i % columns * (side + PREVIEW_GAP);
                float y = area.y + i / columns * (side + PREVIEW_GAP);
                _cellsDrawer.DrawCells(new Rect(x, y, side, side), _variants[i], PREVIEW_CELL_SIZE, false);
            }
        }

        private void SelectWithConfirmation(string id)
        {
            if (ConfirmUnsavedChanges())
                Select(id);
        }

        private void Select(string id)
        {
            if (!_files.Exists(id))
            {
                ClearSelection();
                RefreshList();
                return;
            }

            _roomId = id;
            _nameInput = id;
            _savedText = _files.ReadText(id);
            _savedJson = null;
            RoguelikeRoomDef definition = _files.Parse(id, _savedText, out _parseError);
            if (definition != null)
            {
                _savedJson = RoguelikeRoomFiles.ToJson(definition);
                _document.Load(definition);
            }

            // Undo must not bring cells of the previous room into this one.
            Undo.ClearUndo(_document);
            GUIUtility.keyboardControl = 0;
            RefreshState();
        }

        private void ClearSelection()
        {
            _roomId = null;
            _savedText = null;
            _savedJson = null;
            _parseError = null;
            hasUnsavedChanges = false;
            if (_document != null)
                Undo.ClearUndo(_document);
        }

        /// <summary>
        /// Returns false when the user wants to stay on the current room.
        /// </summary>
        private bool ConfirmUnsavedChanges()
        {
            RefreshState();
            if (!hasUnsavedChanges)
                return true;

            int answer = EditorUtility.DisplayDialogComplex(
                WINDOW_TITLE, "Room '" + _roomId + "' has unsaved changes.", "Save", "Cancel", "Discard");
            switch (answer)
            {
                case 0:
                    return Save();
                case 2:
                    Select(_roomId);
                    return true;
                default:
                    return false;
            }
        }

        private bool Save()
        {
            if (!IsEditable)
                return false;

            bool isChangedOutside = !_files.Exists(_roomId) || _files.ReadText(_roomId) != _savedText;
            if (isChangedOutside && !EditorUtility.DisplayDialog(
                WINDOW_TITLE, "The file of room '" + _roomId + "' was changed or deleted outside this window. Overwrite it?", "Overwrite", "Cancel"))
                return false;

            string json = RoguelikeRoomFiles.ToJson(_document.ToDefinition(_roomId));
            _files.Write(_roomId, json);
            _savedText = json;
            _savedJson = json;
            RefreshState();
            RefreshList();
            return true;
        }

        private void RevertRoom()
        {
            if (EditorUtility.DisplayDialog(WINDOW_TITLE, "Discard all unsaved changes of room '" + _roomId + "'?", "Discard", "Cancel"))
                Select(_roomId);
        }

        private void CreateRoom()
        {
            string id = _nameInput?.Trim();
            if (IsNewIdAllowed(id) && ConfirmUnsavedChanges())
                WriteNewRoom(id, BuildNewRoom(_newRoomType));
        }

        private void CopyRoom()
        {
            string id = _nameInput?.Trim();
            if (IsNewIdAllowed(id) && ConfirmUnsavedChanges() && IsEditable)
                WriteNewRoom(id, _document.ToDefinition(id));
        }

        private void WriteNewRoom(string id, RoguelikeRoomDef definition)
        {
            _files.Write(id, RoguelikeRoomFiles.ToJson(definition));
            RefreshList();
            Select(id);
        }

        private void RenameRoom()
        {
            string id = _nameInput?.Trim();
            if (!IsNewIdAllowed(id))
                return;

            string error = _files.Rename(_roomId, id);
            if (error != null)
            {
                ShowError(error);
                return;
            }

            // Unsaved cells stay in the window, only the file name has changed.
            _roomId = id;
            RefreshList();
        }

        private void DeleteRoom()
        {
            if (!EditorUtility.DisplayDialog(WINDOW_TITLE, "Move room '" + _roomId + "' to the system trash?", "Delete", "Cancel"))
                return;

            if (!_files.MoveToTrash(_roomId))
            {
                ShowError("Room '" + _roomId + "' was not deleted.");
                return;
            }

            ClearSelection();
            RefreshList();
        }

        private bool IsNewIdAllowed(string id)
        {
            string error = _files.CheckNewId(id);
            if (error == null)
                return true;

            ShowError(error);
            return false;
        }

        private static void ShowError(string message)
        {
            EditorUtility.DisplayDialog(WINDOW_TITLE, message, "OK");
        }

        private static RoguelikeRoomDef BuildNewRoom(RoguelikeRoomType type)
        {
            bool isCorridor = type == RoguelikeRoomType.Corridor;
            bool isSecret = type == RoguelikeRoomType.Secret;
            int height = isCorridor ? NEW_CORRIDOR_HEIGHT : isSecret ? NEW_SECRET_ROOM_SIZE : NEW_ROOM_SIZE;
            int width = isSecret ? NEW_SECRET_ROOM_SIZE : NEW_ROOM_SIZE;
            int last = width - 1;
            int middle = width / 2;
            int middleRow = height / 2;
            char passage = isCorridor || isSecret ? RoguelikeRoomSymbols.REQUIRED_PASSAGE : RoguelikeRoomSymbols.POSSIBLE_PASSAGE;
            List<string> rows = new List<string>();
            for (int row = 0; row < height; row++)
            {
                char[] cells = new char[width];
                for (int column = 0; column < width; column++)
                {
                    bool isBorder = row == 0 || row == height - 1 || column == 0 || column == last;
                    bool isPassage = isSecret
                        ? row == height - 1 && column == middle
                        : row == middleRow || (column == middle && !isCorridor);
                    cells[column] = !isBorder
                        ? RoguelikeRoomSymbols.FLOOR
                        : isPassage ? passage : RoguelikeRoomSymbols.WALL;
                }

                if (row == middleRow && type == RoguelikeRoomType.Start)
                    cells[middle] = RoguelikeRoomSymbols.ENTRANCE;
                else if (row == middleRow && type == RoguelikeRoomType.Final)
                    cells[middle] = RoguelikeRoomSymbols.DESCENT;
                else if (row == middleRow && type == RoguelikeRoomType.Quest)
                    cells[middle] = RoguelikeRoomSymbols.QUEST;
                else if (isSecret && row == 1 && middle > 1)
                    cells[1] = RoguelikeRoomSymbols.CHEST;

                rows.Add(new string(cells));
            }

            return new RoguelikeRoomDef { Type = type, Rows = rows };
        }

        private void RefreshList()
        {
            _entries.Clear();
            List<string> issues = new List<string>();
            foreach (string id in _files.GetIds())
            {
                RoguelikeRoomDef definition = _files.Parse(id, _files.ReadText(id), out _);
                issues.Clear();
                if (definition != null)
                    RoguelikeRoomsValidation.CheckRoom(definition, issues);

                _entries.Add(new RoomEntry
                {
                    Id = id,
                    Type = definition?.Type ?? RoguelikeRoomType.None,
                    IsBroken = definition == null,
                    HasIssues = definition == null || issues.Count > 0,
                });
            }

            Repaint();
        }

        private sealed class RoomEntry
        {
            public string Id;
            public RoguelikeRoomType Type;
            public bool IsBroken;
            public bool HasIssues;
        }
    }
}
