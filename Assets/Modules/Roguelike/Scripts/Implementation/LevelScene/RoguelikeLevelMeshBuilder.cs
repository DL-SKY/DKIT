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

        // The ladder stands in a corner, out of the circle the camera makes when the hero turns.
        // Offsets are from the center of the cell to the corner, at the floor.
        private const float LADDER_OFFSET = 0.74f;
        private const float LADDER_LEAN = 0.2f;
        private const float LADDER_HALF_WIDTH = 0.22f;
        private const float LADDER_NARROWING = 0.02f;
        private const float RAIL_THICKNESS = 0.09f;
        private const float RUNG_THICKNESS = 0.07f;
        private const float RUNG_STEP = 0.3f;
        private const float RUNG_OVERHANG = 0.08f;
        private const float RUNG_TILT = 0.025f;
        private const float STICK_PIECE = 0.5f;
        private const float WAY_OUT_LADDER_TOP = RoguelikeLevelGeometry.WALL_HEIGHT + 0.3f;
        private const float WAY_DOWN_LADDER_TOP = RoguelikeLevelGeometry.CELL_SIZE * 0.5f;

        // The sky is paler than the light it gives.
        private const float SKY_WHITENESS = 0.5f;

        private readonly RoguelikeLevel _level;
        private readonly RoguelikeLevelStyle _style;
        private readonly Color _sky;
        private readonly bool _isLastLevel;

        public RoguelikeLevelMeshBuilder(RoguelikeLevel level, RoguelikeLevelStyle style, bool isLastLevel = false)
        {
            _level = level;
            _style = style;
            _isLastLevel = isLastLevel;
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
            // The last way down is the way home: a hole in the ceiling and a ladder, like an old entrance.
            bool isHomeExit = _isLastLevel && symbol == RoguelikeRoomSymbols.DESCENT;
            if (symbol == RoguelikeRoomSymbols.DESCENT && !hasObject && !isHomeExit)
                AddWayDown(data, cell, floor);
            else
                data.AddQuad(floorTexture, floor, right, forward, GetVariant(cell, 0, floorTexture), Shade(1f), Shade(1f));

            if ((symbol == RoguelikeRoomSymbols.ENTRANCE || isHomeExit) && !hasObject)
                AddWayOut(data, cell, ceiling, isHomeExit);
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
        private void AddWayOut(RoguelikeMeshData data, Vector2Int cell, Vector3 ceiling, bool hasLadder)
        {
            const float SIZE = RoguelikeLevelGeometry.CELL_SIZE;
            Texture2D texture = _style.GetShaftTexture(RoguelikeRoomSymbols.ENTRANCE);
            AddWalls(data, texture, cell, ceiling, SIZE, RoguelikeLevelGeometry.SHAFT_DEPTH, false, Shade(SHAFT_SHADE), _sky);
            Vector3 end = ceiling + Vector3.up * RoguelikeLevelGeometry.SHAFT_DEPTH;
            data.AddQuad(texture, end, Vector3.right * SIZE, Vector3.back * SIZE, 0, _sky, _sky);
            // Spawn holes have no ladder: the hero cannot climb home from them.
            if (hasLadder)
                AddLadder(data, cell, RoguelikeRoomSymbols.ENTRANCE, 0f, WAY_OUT_LADDER_TOP);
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
            AddLadder(data, cell, RoguelikeRoomSymbols.DESCENT, -RoguelikeLevelGeometry.SHAFT_DEPTH, WAY_DOWN_LADDER_TOP);
        }

        /// <summary>Two rails and rungs put through them. Leans on the corner of the hole.</summary>
        private void AddLadder(RoguelikeMeshData data, Vector2Int cell, char symbol, float bottom, float top)
        {
            Texture2D texture = _style.GetLadderTexture(symbol);
            if (texture == null)
                return;

            Vector3 floor = RoguelikeLevelGeometry.GetFloorCenter(cell);
            Vector3 outward = GetLadderCorner(cell);
            Vector3 side = Vector3.Cross(Vector3.up, outward);
            int salt = 20;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 from = GetPoint(bottom, sign * GetHalfWidth(bottom));
                Vector3 to = GetPoint(top, sign * GetHalfWidth(top));
                AddStick(data, texture, cell, floor, from, to, RAIL_THICKNESS, outward, salt++);
            }

            int index = 0;
            for (float height = bottom + RUNG_STEP; height < top - RUNG_STEP * 0.3f; height += RUNG_STEP, index++)
            {
                // Sticks are not straight: every rung is tilted in its own way.
                float tilt = (index % 3 - 1) * RUNG_TILT;
                float half = GetHalfWidth(height) + RUNG_OVERHANG;
                Vector3 from = GetPoint(height - tilt, -half);
                Vector3 to = GetPoint(height + tilt, half);
                AddStick(data, texture, cell, floor, from, to, RUNG_THICKNESS, outward, salt++);
            }

            Vector3 GetPoint(float height, float shift)
            {
                return floor + outward * (LADDER_OFFSET + LADDER_LEAN * height) + side * shift + Vector3.up * height;
            }

            float GetHalfWidth(float height)
            {
                return LADDER_HALF_WIDTH - LADDER_NARROWING * height;
            }
        }

        // The corner with more walls around it: there the ladder is out of the way.
        private Vector3 GetLadderCorner(Vector2Int cell)
        {
            Vector2Int best = Vector2Int.one;
            int bestWalls = -1;
            for (int y = -1; y <= 1; y += 2)
            {
                for (int x = -1; x <= 1; x += 2)
                {
                    int walls = (IsOpen(cell + new Vector2Int(x, 0)) ? 0 : 1) + (IsOpen(cell + new Vector2Int(0, y)) ? 0 : 1);
                    if (walls <= bestWalls)
                        continue;

                    best = new Vector2Int(x, y);
                    bestWalls = walls;
                }
            }

            return RoguelikeLevelGeometry.GetDirection(best).normalized;
        }

        /// <summary>A square stick made of short pieces, so that it can grow dark below the floor.</summary>
        private static void AddStick(
            RoguelikeMeshData data,
            Texture2D texture,
            Vector2Int cell,
            Vector3 floor,
            Vector3 from,
            Vector3 to,
            float thickness,
            Vector3 outward,
            int salt)
        {
            Vector3 along = (to - from).normalized;
            Vector3 across = Vector3.Cross(along, outward).normalized;
            Vector3 depth = Vector3.Cross(across, along);
            int count = Mathf.CeilToInt(Vector3.Distance(from, to) / STICK_PIECE);
            Vector3 piece = (to - from) / count;
            int variant = GetVariant(cell, salt, texture);
            Vector2 tilePart = new Vector2(thickness, piece.magnitude) / RoguelikeLevelGeometry.CELL_SIZE;
            for (int i = 0; i < count; i++)
            {
                Vector3 start = from + piece * i;
                AddSide(start, across);
                AddSide(start, -across);
                AddSide(start, depth);
                AddSide(start, -depth);
            }

            AddEnd(from, -along);
            AddEnd(to, along);

            void AddSide(Vector3 start, Vector3 normal)
            {
                data.AddQuad(
                    texture,
                    start + piece * 0.5f + normal * (thickness * 0.5f),
                    Vector3.Cross(normal, along) * thickness,
                    piece,
                    variant,
                    GetColor(start, normal),
                    GetColor(start + piece, normal),
                    tilePart);
            }

            void AddEnd(Vector3 center, Vector3 normal)
            {
                Color color = GetColor(center, normal);
                data.AddQuad(
                    texture,
                    center,
                    Vector3.Cross(normal, depth) * thickness,
                    depth * thickness,
                    variant,
                    color,
                    color,
                    Vector2.one * (thickness / RoguelikeLevelGeometry.CELL_SIZE));
            }

            // Below the floor the light fades like on the walls of the hole.
            Color GetColor(Vector3 point, Vector3 normal)
            {
                float side = Mathf.Lerp(SIDE_WALL_SHADE, 1f, Mathf.Max(normal.y, Mathf.Abs(Vector3.Dot(normal, outward))));
                return Shade(side * Mathf.Clamp01(1f + (point.y - floor.y) / RoguelikeLevelGeometry.SHAFT_DEPTH));
            }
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
