using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Loads assets of a style and checks them. The game and the definition test use the same checks.
    /// </summary>
    public static class RoguelikeLevelStyleLoader
    {
        /// <summary>Returns null when the style has any problem. The problems are added to the list.</summary>
        public static RoguelikeLevelStyle Load(RoguelikeLevelStyleDef definition, List<string> issues)
        {
            int oldIssueCount = issues.Count;
            string prefix = "Style '" + definition.Id + "': ";
            Dictionary<char, RoguelikeStyleCell> cells = new Dictionary<char, RoguelikeStyleCell>();
            foreach (KeyValuePair<string, RoguelikeStyleCellDef> pair in definition.Cells)
            {
                string cellPrefix = prefix + "symbol '" + pair.Key + "': ";
                if (pair.Key.Length != 1 || !IsAllowed(pair.Key[0]))
                {
                    issues.Add(cellPrefix + "it cannot have its own look.");
                    continue;
                }

                if (pair.Value == null)
                {
                    issues.Add(cellPrefix + "it is empty.");
                    continue;
                }

                bool isHole = pair.Key[0] == RoguelikeRoomSymbols.ENTRANCE || pair.Key[0] == RoguelikeRoomSymbols.DESCENT;
                if (!isHole && !string.IsNullOrEmpty(pair.Value.LadderTexture))
                    issues.Add(cellPrefix + "only the way out and the way down may have a ladder.");

                cells.Add(pair.Key[0], LoadCell(pair.Value, cellPrefix, issues));
            }

            cells.TryGetValue(RoguelikeRoomSymbols.WALL, out RoguelikeStyleCell wall);
            if (wall?.Texture == null)
                issues.Add(prefix + "the wall '" + RoguelikeRoomSymbols.WALL + "' has no texture.");
            else if (wall.Object != null || wall.CeilingTexture != null)
                issues.Add(prefix + "the wall '" + RoguelikeRoomSymbols.WALL + "' may have only a texture.");

            cells.TryGetValue(RoguelikeRoomSymbols.FLOOR, out RoguelikeStyleCell floor);
            if (floor?.Texture == null || floor.CeilingTexture == null)
                issues.Add(prefix + "the floor '" + RoguelikeRoomSymbols.FLOOR + "' needs a floor and a ceiling texture.");

            RoguelikeStyleLight light = LoadLight(definition.Light, prefix, issues);
            return issues.Count == oldIssueCount ? new RoguelikeLevelStyle(cells, light) : null;
        }

        // A secret wall must not differ from a wall. Void and possible passages are never shown.
        private static bool IsAllowed(char symbol)
        {
            return symbol == RoguelikeRoomSymbols.WALL
                || symbol == RoguelikeRoomSymbols.REQUIRED_PASSAGE
                || RoguelikeRoomSymbols.IsFloor(symbol);
        }

        private static RoguelikeStyleCell LoadCell(RoguelikeStyleCellDef cell, string prefix, List<string> issues)
        {
            return new RoguelikeStyleCell(
                LoadTexture(cell.Texture, prefix, issues),
                LoadTexture(cell.CeilingTexture, prefix, issues),
                LoadAsset<GameObject>(cell.Object, prefix, issues),
                LoadTexture(cell.LadderTexture, prefix, issues));
        }

        private static Texture2D LoadTexture(string path, string prefix, List<string> issues)
        {
            Texture2D texture = LoadAsset<Texture2D>(path, prefix, issues);
            if (texture != null && texture.width % texture.height != 0)
                issues.Add(prefix + "texture '" + path + "' is not a strip of square tiles.");

            return texture;
        }

        private static T LoadAsset<T>(string path, string prefix, List<string> issues) where T : Object
        {
            if (string.IsNullOrEmpty(path))
                return null;

            T asset = Resources.Load<T>(path);
            if (asset == null)
                issues.Add(prefix + typeof(T).Name + " '" + path + "' was not found in Resources.");

            return asset;
        }

        private static RoguelikeStyleLight LoadLight(RoguelikeStyleLightDef light, string prefix, List<string> issues)
        {
            if (light.BrightDistance < 0f || light.DarkDistance <= light.BrightDistance)
                issues.Add(prefix + "DarkDistance must be greater than BrightDistance, and both not negative.");

            if (light.Steps < 1 || light.DitherPixelSize < 1)
                issues.Add(prefix + "Steps and DitherPixelSize must be at least 1.");

            if (light.Dithering < 0f || light.Dithering > 1f)
                issues.Add(prefix + "Dithering must be between 0 and 1.");

            if (light.SpotRadius <= 0f || light.SpotPower < 0f)
                issues.Add(prefix + "SpotRadius must be greater than zero, and SpotPower not negative.");

            return new RoguelikeStyleLight(
                light,
                ParseColor(light.DarknessColor, nameof(light.DarknessColor), prefix, issues),
                ParseColor(light.EntranceColor, nameof(light.EntranceColor), prefix, issues),
                ParseColor(light.DescentColor, nameof(light.DescentColor), prefix, issues));
        }

        private static Color ParseColor(string text, string field, string prefix, List<string> issues)
        {
            if (!ColorUtility.TryParseHtmlString(text, out Color color))
                issues.Add(prefix + field + " '" + text + "' is not a color.");

            return color;
        }
    }
}
