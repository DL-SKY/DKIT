using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Draws the known part of a level into a texture: one square of pixels for a cell. North is always at the top.
    /// </summary>
    public sealed class RoguelikeMapPainter : IDisposable
    {
        private const int CELL_PIXELS = 7;

        // Empty cells around the map: the edge pixels of a texture are repeated outside of it.
        private const int MARGIN = 1;

        private static readonly Color32 EMPTY = new Color32(0, 0, 0, 0);
        private static readonly Color32 FLOOR = new Color32(74, 80, 122, 255);
        private static readonly Color32 FLOOR_EDGE = new Color32(48, 52, 84, 255);
        private static readonly Color32 WALL = new Color32(150, 160, 156, 255);
        private static readonly Color32 DOOR = new Color32(168, 110, 58, 255);
        private static readonly Color32 ENTRANCE = new Color32(255, 158, 71, 255);
        private static readonly Color32 DESCENT = new Color32(89, 255, 191, 255);
        private static readonly Color32 ENEMY = new Color32(240, 70, 60, 255);
        private static readonly Color32 ITEM = new Color32(255, 220, 90, 255);
        private static readonly Color32 CHEST = new Color32(224, 146, 62, 255);
        private static readonly Color32 HERO = new Color32(255, 255, 255, 255);

        private static readonly string[] ARROW = { "..x..", ".xxx.", "xxxxx", "..x..", "..x.." };
        private static readonly string[] DOT = { ".....", ".xxx.", ".xxx.", ".xxx.", "....." };
        private static readonly string[] SMALL_DOT = { ".....", "..x..", ".xxx.", "..x..", "....." };
        private static readonly string[] BOX = { ".....", "xxxxx", "x.x.x", "xxxxx", "....." };

        private Texture2D _texture;
        private Color32[] _pixels;
        private int _width;
        private int _height;

        public Texture2D Texture => _texture;

        /// <summary>Center of the hero's cell in parts of the texture.</summary>
        public Vector2 HeroPoint { get; private set; }

        /// <summary>Size of one cell in parts of the texture.</summary>
        public Vector2 CellSize => new Vector2(1f / _width, 1f / _height);

        /// <summary>Number of cells with the margins.</summary>
        public Vector2Int Size => new Vector2Int(_width, _height);

        /// <param name="enemies">Only the ones the player may know about.</param>
        /// <param name="isLastLevel">The way down of this level leads home.</param>
        public void Paint(RoguelikeRaidState raid, RoguelikeLevelMap map, IReadOnlyList<RoguelikeEnemyState> enemies, bool isLastLevel)
        {
            RoguelikeLevel level = map.Level;
            Resize(level.Width + MARGIN * 2, level.Height + MARGIN * 2);
            for (int y = -MARGIN; y < level.Height + MARGIN; y++)
            {
                for (int x = -MARGIN; x < level.Width + MARGIN; x++)
                    PaintCell(raid.Level, map, new Vector2Int(x, y), isLastLevel);
            }

            // An empty chest is not worth a look.
            foreach (RoguelikeChestState chest in raid.Chests)
            {
                if (RoguelikeExploration.IsKnown(raid.Level, chest.Cell.ToVector()) && (!chest.IsOpen || chest.Items.Count > 0))
                    PaintGlyph(chest.Cell.ToVector(), BOX, 0, CHEST);
            }

            foreach (RoguelikeFloorItemState item in raid.FloorItems)
            {
                if (RoguelikeExploration.IsKnown(raid.Level, item.Cell.ToVector()))
                    PaintGlyph(item.Cell.ToVector(), SMALL_DOT, 0, ITEM);
            }

            foreach (RoguelikeEnemyState enemy in enemies)
                PaintGlyph(enemy.Cell.ToVector(), DOT, 0, ENEMY);

            Vector2Int hero = raid.Hero.Cell.ToVector();
            PaintGlyph(hero, ARROW, (int)raid.Hero.Facing, HERO);
            HeroPoint = new Vector2((hero.x + MARGIN + 0.5f) / _width, 1f - (hero.y + MARGIN + 0.5f) / _height);
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        public void Dispose()
        {
            if (_texture != null)
                UnityEngine.Object.Destroy(_texture);

            _texture = null;
        }

        private void PaintCell(RoguelikeLevelState state, RoguelikeLevelMap map, Vector2Int cell, bool isLastLevel)
        {
            if (!RoguelikeExploration.IsKnown(state, cell))
            {
                // A closed secret wall looks like any other wall here too.
                Fill(cell, !map.IsWalkable(cell) && HasKnownNeighbor(state, cell) ? WALL : EMPTY, null);
                return;
            }

            if (map.IsDoor(cell))
            {
                Fill(cell, DOOR, FLOOR_EDGE);
                return;
            }

            Fill(cell, FLOOR, FLOOR_EDGE);
            char symbol = map.Level.GetSymbol(cell);
            if (symbol == RoguelikeRoomSymbols.ENTRANCE)
                PaintGlyph(cell, ARROW, 0, ENTRANCE);
            else if (symbol == RoguelikeRoomSymbols.DESCENT)
                // The last way down leads home, so its arrow points up like the way out.
                PaintGlyph(cell, ARROW, isLastLevel ? 0 : 2, DESCENT);
        }

        private static bool HasKnownNeighbor(RoguelikeLevelState state, Vector2Int cell)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    if (RoguelikeExploration.IsKnown(state, cell + new Vector2Int(x, y)))
                        return true;
                }
            }

            return false;
        }

        private void Fill(Vector2Int cell, Color32 color, Color32? edge)
        {
            for (int y = 0; y < CELL_PIXELS; y++)
            {
                for (int x = 0; x < CELL_PIXELS; x++)
                    SetPixel(cell, x, y, edge.HasValue && (x == 0 || y == 0) ? edge.Value : color);
            }
        }

        /// <param name="quarters">Turns by 90 degrees clockwise.</param>
        private void PaintGlyph(Vector2Int cell, string[] glyph, int quarters, Color32 color)
        {
            int size = glyph.Length;
            int offset = (CELL_PIXELS - size) / 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (glyph[y][x] != 'x')
                        continue;

                    Vector2Int point = new Vector2Int(x, y);
                    for (int i = 0; i < quarters; i++)
                        point = new Vector2Int(size - 1 - point.y, point.x);

                    SetPixel(cell, point.x + offset, point.y + offset, color);
                }
            }
        }

        // Rows of the map go down and rows of a texture go up.
        private void SetPixel(Vector2Int cell, int x, int y, Color32 color)
        {
            int column = (cell.x + MARGIN) * CELL_PIXELS + x;
            int row = _height * CELL_PIXELS - 1 - ((cell.y + MARGIN) * CELL_PIXELS + y);
            _pixels[row * _width * CELL_PIXELS + column] = color;
        }

        private void Resize(int width, int height)
        {
            if (_texture != null && _width == width && _height == height)
                return;

            Dispose();
            _width = width;
            _height = height;
            _pixels = new Color32[width * height * CELL_PIXELS * CELL_PIXELS];
            _texture = new Texture2D(width * CELL_PIXELS, height * CELL_PIXELS, TextureFormat.RGBA32, false)
            {
                name = "Map",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
        }
    }
}
