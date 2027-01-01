using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Rooms
{
    /// <summary>
    /// Colors and captions of room symbols in the editor.
    /// </summary>
    public static class RoguelikeRoomSymbolStyles
    {
        public static readonly IReadOnlyList<Style> ALL = new[]
        {
            new Style(RoguelikeRoomSymbols.WALL, "Wall", new Color(0.35f, 0.35f, 0.38f)),
            new Style(RoguelikeRoomSymbols.FLOOR, "Floor", new Color(0.78f, 0.74f, 0.66f)),
            new Style(RoguelikeRoomSymbols.REQUIRED_PASSAGE, "Required passage", new Color(0.25f, 0.65f, 0.35f)),
            new Style(RoguelikeRoomSymbols.POSSIBLE_PASSAGE, "Possible passage", new Color(0.62f, 0.85f, 0.55f)),
            new Style(RoguelikeRoomSymbols.SECRET_WALL, "Secret wall", new Color(0.55f, 0.4f, 0.75f)),
            new Style(RoguelikeRoomSymbols.TRAP, "Trap place", new Color(0.95f, 0.6f, 0.2f)),
            new Style(RoguelikeRoomSymbols.ENEMY, "Enemy place", new Color(0.88f, 0.35f, 0.3f)),
            new Style(RoguelikeRoomSymbols.ITEM, "Item place", new Color(0.95f, 0.85f, 0.3f)),
            new Style(RoguelikeRoomSymbols.CHEST, "Chest place", new Color(0.62f, 0.42f, 0.2f)),
            new Style(RoguelikeRoomSymbols.NPC, "NPC place", new Color(0.35f, 0.75f, 0.85f)),
            new Style(RoguelikeRoomSymbols.QUEST, "Quest goal", new Color(0.95f, 0.75f, 0.2f)),
            new Style(RoguelikeRoomSymbols.ENTRANCE, "Entrance and exit", new Color(0.4f, 0.55f, 0.95f)),
            new Style(RoguelikeRoomSymbols.DESCENT, "Way to next level", new Color(0.9f, 0.5f, 0.8f)),
            new Style(RoguelikeRoomSymbols.VOID, "Void", new Color(0.12f, 0.12f, 0.13f)),
        };

        private static readonly Color UNKNOWN_COLOR = Color.magenta;

        public static Color GetColor(char symbol)
        {
            foreach (Style style in ALL)
            {
                if (style.Symbol == symbol)
                    return style.Color;
            }

            return UNKNOWN_COLOR;
        }

        public readonly struct Style
        {
            public readonly char Symbol;
            public readonly string Caption;
            public readonly Color Color;

            public Style(char symbol, string caption, Color color)
            {
                Symbol = symbol;
                Caption = caption;
                Color = color;
            }
        }
    }
}
