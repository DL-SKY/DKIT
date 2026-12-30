using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Turns map cells into floor, ceiling and wall quads. Only faces seen from open cells are made.
    /// </summary>
    public sealed class RoguelikeLevelMeshBuilder
    {
        // Walls along one axis are darker, otherwise corners are lost: there are no real lights.
        private const float SIDE_WALL_SHADE = 0.72f;
        private const float SHAFT_SHADE = 0.55f;
        private const float CURB_HEIGHT = 0.4f;
        private const float CURB_WIDTH = 0.25f;

        // The sky is paler than the light it gives.
        private const float SKY_WHITENESS = 0.5f;

        private readonly RoguelikeLevel _level;
        private readonly RoguelikeLevelStyle _style;
        private readonly Color _sky;

        public RoguelikeLevelMeshBuilder(RoguelikeLevel level, RoguelikeLevelStyle style)
        {
            _level = level;
            _style = style;
            _sky = Color.Lerp(style.Light.Entrance, Color.white, SKY_WHITENESS);
            // Full alpha: the light above the way out is seen in any darkness.
            _sky.a = 1f;
        }

        public RoguelikeMeshData Build(IEnumerable<Vector2Int> cells)
        {
            RoguelikeMeshData data = new RoguelikeMeshData();
            foreach (Vector2Int cell in cells)
            {
                if (IsOpen(cell))
                    AddCell(data, cell);
            }

            return data;
        }

        /// <summary>The body of a closed secret wall: only the sides that are seen from open cells.</summary>
        public RoguelikeMeshData BuildSecretWall(Vector2Int cell)
        {
            RoguelikeMeshData data = new RoguelikeMeshData();
            Vector3 floor = RoguelikeLevelGeometry.GetFloorCenter(cell);
            Vector2 size = new Vector2(RoguelikeLevelGeometry.CELL_SIZE, RoguelikeLevelGeometry.WALL_HEIGHT);
            for (int i = 0; i < RoguelikeGridPaths.DIRECTIONS.Count; i++)
            {
                Vector2Int direction = RoguelikeGridPaths.DIRECTIONS[i];
                if (!IsOpen(cell + direction))
                    continue;

                Color color = Shade(direction.x != 0 ? SIDE_WALL_SHADE : 1f);
                Vector3 side = RoguelikeLevelGeometry.GetDirection(direction);
                AddWall(data, _style.WallTexture, floor + side * (size.x * 0.5f), -side, size, GetVariant(cell, 2 + i, _style.WallTexture), color, color);
            }

            return data;
        }

        private bool IsOpen(Vector2Int cell)
        {
            // A closed secret wall must look like any other wall.
            return _level.IsWalkable(cell, false);
        }

        private void AddCell(RoguelikeMeshData data, Vector2Int cell)
        {
            char symbol = _level.GetSymbol(cell);
            Vector3 floor = RoguelikeLevelGeometry.GetFloorCenter(cell);
            Vector3 ceiling = floor + Vector3.up * RoguelikeLevelGeometry.WALL_HEIGHT;
            Vector3 right = Vector3.right * RoguelikeLevelGeometry.CELL_SIZE;
            Vector3 forward = Vector3.forward * RoguelikeLevelGeometry.CELL_SIZE;

            // An object of the style replaces the built-in way out and way down.
            Texture2D floorTexture = _style.GetFloorTexture(symbol);
            Texture2D ceilingTexture = _style.GetCeilingTexture(symbol);
            bool hasObject = _style.GetObject(symbol) != null;
            if (symbol == RoguelikeRoomSymbols.DESCENT && !hasObject)
                AddWayDown(data, cell, floor);
            else
                data.AddQuad(floorTexture, floor, right, forward, GetVariant(cell, 0, floorTexture), Shade(1f), Shade(1f));

            if (symbol == RoguelikeRoomSymbols.ENTRANCE && !hasObject)
                AddWayOut(data, cell, ceiling);
            else
                data.AddQuad(ceilingTexture, ceiling, right, -forward, GetVariant(cell, 1, ceilingTexture), Shade(1f), Shade(1f));

            for (int i = 0; i < RoguelikeGridPaths.DIRECTIONS.Count; i++)
            {
                Vector2Int direction = RoguelikeGridPaths.DIRECTIONS[i];
                if (IsOpen(cell + direction))
                    continue;

                Color color = Shade(direction.x != 0 ? SIDE_WALL_SHADE : 1f);
                Vector3 side = RoguelikeLevelGeometry.GetDirection(direction);
                Vector2 size = new Vector2(RoguelikeLevelGeometry.CELL_SIZE, RoguelikeLevelGeometry.WALL_HEIGHT);
                AddWall(data, _style.WallTexture, floor + side * (size.x * 0.5f), side, size, GetVariant(cell, 2 + i, _style.WallTexture), color, color);
            }
        }

        // The way out goes up and the way down goes into the floor: both stay clear of a camera in the same cell.
        private void AddWayOut(RoguelikeMeshData data, Vector2Int cell, Vector3 ceiling)
        {
            const float SIZE = RoguelikeLevelGeometry.CELL_SIZE;
            Texture2D texture = _style.GetShaftTexture(RoguelikeRoomSymbols.ENTRANCE);
            AddWalls(data, texture, cell, ceiling, SIZE, RoguelikeLevelGeometry.SHAFT_DEPTH, false, Shade(SHAFT_SHADE), _sky);
            Vector3 end = ceiling + Vector3.up * RoguelikeLevelGeometry.SHAFT_DEPTH;
            data.AddQuad(texture, end, Vector3.right * SIZE, Vector3.back * SIZE, 0, _sky, _sky);
        }

        // The curb makes the hole visible from afar, a hole alone is hidden by the low view.
        private void AddWayDown(RoguelikeMeshData data, Vector2Int cell, Vector3 floor)
        {
            const float SIZE = RoguelikeLevelGeometry.CELL_SIZE;
            const float HOLE_SIZE = SIZE - CURB_WIDTH * 2f;
            Texture2D texture = _style.GetShaftTexture(RoguelikeRoomSymbols.DESCENT);
            Color black = Shade(0f);
            Color light = Shade(1f);

            AddWalls(data, texture, cell, floor, SIZE, CURB_HEIGHT, true, light, light);
            AddWalls(data, texture, cell, floor, HOLE_SIZE, CURB_HEIGHT, false, Shade(SIDE_WALL_SHADE), light);

            Vector3 end = floor + Vector3.down * RoguelikeLevelGeometry.SHAFT_DEPTH;
            AddWalls(data, texture, cell, end, HOLE_SIZE, RoguelikeLevelGeometry.SHAFT_DEPTH, false, black, Shade(SIDE_WALL_SHADE));
            data.AddQuad(texture, end, Vector3.right * SIZE, Vector3.forward * SIZE, 0, black, black);

            // Two sides are shorter, so the corners do not overlap.
            Vector3 top = floor + Vector3.up * CURB_HEIGHT;
            float offset = (SIZE - CURB_WIDTH) * 0.5f;
            AddCurbTop(data, texture, cell, top + Vector3.forward * offset, new Vector2(SIZE, CURB_WIDTH));
            AddCurbTop(data, texture, cell, top + Vector3.back * offset, new Vector2(SIZE, CURB_WIDTH));
            AddCurbTop(data, texture, cell, top + Vector3.right * offset, new Vector2(CURB_WIDTH, HOLE_SIZE));
            AddCurbTop(data, texture, cell, top + Vector3.left * offset, new Vector2(CURB_WIDTH, HOLE_SIZE));
        }

        private void AddCurbTop(RoguelikeMeshData data, Texture2D texture, Vector2Int cell, Vector3 center, Vector2 size)
        {
            data.AddQuad(
                texture,
                center,
                Vector3.right * size.x,
                Vector3.forward * size.y,
                GetVariant(cell, 10, texture),
                Shade(1f),
                Shade(1f),
                size / RoguelikeLevelGeometry.CELL_SIZE);
        }

        /// <summary>Four walls of a square box, seen either from inside or from outside.</summary>
        private void AddWalls(
            RoguelikeMeshData data,
            Texture2D texture,
            Vector2Int cell,
            Vector3 bottomCenter,
            float size,
            float height,
            bool isOutside,
            Color bottomColor,
            Color topColor)
        {
            for (int i = 0; i < RoguelikeGridPaths.DIRECTIONS.Count; i++)
            {
                Vector3 side = RoguelikeLevelGeometry.GetDirection(RoguelikeGridPaths.DIRECTIONS[i]);
                AddWall(
                    data,
                    texture,
                    bottomCenter + side * (size * 0.5f),
                    isOutside ? -side : side,
                    new Vector2(size, height),
                    GetVariant(cell, 6 + i, texture),
                    bottomColor,
                    topColor);
            }
        }

        /// <param name="lookDirection">Where a viewer of the wall looks.</param>
        private void AddWall(
            RoguelikeMeshData data,
            Texture2D texture,
            Vector3 bottom,
            Vector3 lookDirection,
            Vector2 size,
            int variant,
            Color bottomColor,
            Color topColor)
        {
            Vector3 right = Vector3.Cross(Vector3.up, lookDirection) * size.x;
            Vector3 up = Vector3.up * size.y;
            Vector2 tilePart = new Vector2(size.x / RoguelikeLevelGeometry.CELL_SIZE, size.y / RoguelikeLevelGeometry.WALL_HEIGHT);
            data.AddQuad(texture, bottom + up * 0.5f, right, up, variant, bottomColor, topColor, tilePart);
        }

        // The same cell always looks the same, whatever order the cells are built in.
        private static int GetVariant(Vector2Int cell, int salt, Texture2D texture)
        {
            unchecked
            {
                uint hash = (uint)(cell.x * 73856093) ^ (uint)(cell.y * 19349663) ^ (uint)(salt * 83492791);
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                return (int)((hash ^ (hash >> 16)) % (uint)RoguelikeLevelStyle.GetTileCount(texture));
            }
        }

        private static Color Shade(float value)
        {
            return new Color(value, value, value, 0f);
        }
    }
}
