using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Sends darkness and light spots to the level shader. Unity lights are not used.
    /// </summary>
    public static class RoguelikeLevelLighting
    {
        /// <summary>Same value as in RoguelikeLevel.shader.</summary>
        private const int MAX_LIGHTS = 4;

        private static readonly int DARKNESS_ID = Shader.PropertyToID("_RoguelikeDarkness");
        private static readonly int DISTANCES_ID = Shader.PropertyToID("_RoguelikeDistances");
        private static readonly int STEPS_ID = Shader.PropertyToID("_RoguelikeSteps");
        private static readonly int LIGHT_POSITIONS_ID = Shader.PropertyToID("_RoguelikeLightPositions");
        private static readonly int LIGHT_COLORS_ID = Shader.PropertyToID("_RoguelikeLightColors");
        private static readonly int LIGHT_AREAS_ID = Shader.PropertyToID("_RoguelikeLightAreas");

        public static void Apply(RoguelikeLevel level, RoguelikeStyleLight light, bool isLastLevel = false)
        {
            RoguelikeStyleLightDef settings = light.Settings;
            // The project uses linear color space, and Unity does not convert global shader colors.
            Shader.SetGlobalColor(DARKNESS_ID, light.Darkness.linear);
            Shader.SetGlobalVector(DISTANCES_ID, new Vector4(
                settings.BrightDistance * RoguelikeLevelGeometry.CELL_SIZE,
                settings.DarkDistance * RoguelikeLevelGeometry.CELL_SIZE));
            Shader.SetGlobalVector(STEPS_ID, new Vector4(
                settings.Steps, settings.Dithering, settings.DitherPixelSize));

            // Unused slots stay zero: the arrays keep their size after the first call.
            Vector4[] positions = new Vector4[MAX_LIGHTS];
            Vector4[] colors = new Vector4[MAX_LIGHTS];
            Vector4[] areas = new Vector4[MAX_LIGHTS];
            int count = 0;
            AddLights(level.FindCells(RoguelikeRoomSymbols.ENTRANCE), light.Entrance);
            // The last way down looks like a way out, so it takes the light of the entrance.
            AddLights(level.FindCells(RoguelikeRoomSymbols.DESCENT), isLastLevel ? light.Entrance : light.Descent);
            Shader.SetGlobalVectorArray(LIGHT_POSITIONS_ID, positions);
            Shader.SetGlobalVectorArray(LIGHT_COLORS_ID, colors);
            Shader.SetGlobalVectorArray(LIGHT_AREAS_ID, areas);

            void AddLights(List<Vector2Int> cells, Color color)
            {
                foreach (Vector2Int cell in cells)
                {
                    if (count == MAX_LIGHTS)
                        return;

                    Vector3 position = RoguelikeLevelGeometry.GetFloorCenter(cell) + Vector3.up * (RoguelikeLevelGeometry.WALL_HEIGHT * 0.5f);
                    float radius = settings.SpotRadius * RoguelikeLevelGeometry.CELL_SIZE;
                    positions[count] = new Vector4(position.x, position.y, position.z, radius);
                    colors[count] = color.linear * settings.SpotPower;
                    areas[count] = GetArea(level, cell);
                    count++;
                }
            }
        }

        // Light must not pass through walls and closed doors. The area ends in the middle of border cells,
        // where doors are. X and Y are the smallest world X and Z, Z and W are the largest.
        private static Vector4 GetArea(RoguelikeLevel level, Vector2Int cell)
        {
            foreach (RoguelikeLevelRoom room in level.Rooms)
            {
                RectInt bounds = room.Bounds;
                if (!bounds.Contains(cell))
                    continue;

                Vector3 topLeft = RoguelikeLevelGeometry.GetFloorCenter(bounds.min);
                Vector3 bottomRight = RoguelikeLevelGeometry.GetFloorCenter(bounds.max - Vector2Int.one);
                return new Vector4(topLeft.x, bottomRight.z, bottomRight.x, topLeft.z);
            }

            return Vector4.zero;
        }
    }
}
