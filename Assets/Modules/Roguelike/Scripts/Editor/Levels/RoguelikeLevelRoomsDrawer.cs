using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEditor;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Levels
{
    /// <summary>
    /// Draws all rooms as toggles grouped by type.
    /// </summary>
    public sealed class RoguelikeLevelRoomsDrawer
    {
        private const float TYPE_WIDTH = 80f;
        private const float TOGGLE_WIDTH = 110f;
        private const float LINE_HEIGHT = 20f;
        private const string UNKNOWN_TYPE_CAPTION = "Missing";

        /// <param name="onChanged">Gets the room id and whether the room is allowed now.</param>
        public void Draw(
            IReadOnlyDictionary<string, RoguelikeRoomDef> rooms,
            IReadOnlyCollection<string> allowedIds,
            float width,
            Action<string, bool> onChanged)
        {
            foreach (IGrouping<RoguelikeRoomType, RoguelikeRoomDef> group in rooms.Values.GroupBy(room => room.Type).OrderBy(group => group.Key))
                DrawGroup(group.Key.ToString(), group.Select(room => room.Id), allowedIds, width, onChanged);

            // Listed rooms without a file, shown to be turned off.
            List<string> unknownIds = allowedIds.Where(id => id == null || !rooms.ContainsKey(id)).Distinct().ToList();
            if (unknownIds.Count > 0)
                DrawGroup(UNKNOWN_TYPE_CAPTION, unknownIds, allowedIds, width, onChanged);
        }

        private static void DrawGroup(
            string caption,
            IEnumerable<string> ids,
            IReadOnlyCollection<string> allowedIds,
            float width,
            Action<string, bool> onChanged)
        {
            List<string> sortedIds = ids.OrderBy(id => id, StringComparer.Ordinal).ToList();
            int columns = Mathf.Max(1, Mathf.FloorToInt((width - TYPE_WIDTH) / TOGGLE_WIDTH));
            int lines = (sortedIds.Count + columns - 1) / columns;
            Rect area = GUILayoutUtility.GetRect(TYPE_WIDTH + TOGGLE_WIDTH, lines * LINE_HEIGHT);
            GUI.Label(new Rect(area.x, area.y, TYPE_WIDTH, LINE_HEIGHT), caption, EditorStyles.boldLabel);
            for (int i = 0; i < sortedIds.Count; i++)
            {
                Rect rect = new Rect(
                    area.x + TYPE_WIDTH + i % columns * TOGGLE_WIDTH, area.y + i / columns * LINE_HEIGHT, TOGGLE_WIDTH, LINE_HEIGHT);
                bool isAllowed = allowedIds.Contains(sortedIds[i]);
                if (EditorGUI.ToggleLeft(rect, sortedIds[i] ?? string.Empty, isAllowed) != isAllowed)
                    onChanged(sortedIds[i], !isAllowed);
            }
        }
    }
}
