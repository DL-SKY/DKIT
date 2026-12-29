using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Rooms
{
    /// <summary>
    /// Draws a symbol matrix as colored cells.
    /// </summary>
    public sealed class RoguelikeCellsDrawer
    {
        private const float CELL_GAP = 1f;

        private GUIStyle _symbolStyle;

        public void DrawCells(Rect area, IReadOnlyList<string> rows, float cellSize, bool hasText)
        {
            for (int row = 0; row < rows.Count; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    float size = cellSize - CELL_GAP;
                    DrawCell(new Rect(area.x + column * cellSize, area.y + row * cellSize, size, size), rows[row][column], hasText);
                }
            }
        }

        public void DrawCell(Rect rect, char symbol, bool hasText)
        {
            EditorGUI.DrawRect(rect, RoguelikeRoomSymbolStyles.GetColor(symbol));
            if (hasText)
                GUI.Label(rect, symbol.ToString(), GetSymbolStyle());
        }

        // Editor styles are available only inside OnGUI, so the style is created on first use.
        private GUIStyle GetSymbolStyle()
        {
            if (_symbolStyle != null)
                return _symbolStyle;

            _symbolStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset() };
            _symbolStyle.normal.textColor = Color.black;
            _symbolStyle.hover.textColor = Color.black;
            return _symbolStyle;
        }
    }
}
