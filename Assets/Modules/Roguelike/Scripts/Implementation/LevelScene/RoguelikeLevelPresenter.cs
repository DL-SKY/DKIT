using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Shows the saved level on the current scene. New and loaded raids go the same way.
    /// </summary>
    public sealed class RoguelikeLevelPresenter
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeDefinitionsManager _definitions;

        private RoguelikeLevelRoot _root;

        /// <summary>Level on the scene. Null until the first successful <see cref="TryShow"/>.</summary>
        public RoguelikeLevel Level { get; private set; }

        public RoguelikeLevelPresenter(RoguelikeStateManager stateManager, RoguelikeDefinitionsManager definitions)
        {
            _stateManager = stateManager;
            _definitions = definitions;
        }

        public bool TryShow()
        {
            RoguelikeLevelState state = _stateManager.State?.Raid?.Level;
            if (!RoguelikeLevelStateMapper.IsUsable(state))
            {
                UnityEngine.Debug.LogError("[Roguelike] There is no saved level to show.");
                return false;
            }

            RoguelikeLevelStyle style = LoadStyle(state.LevelId);
            if (style == null)
                return false;

            RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(state);
            List<Vector2Int> entrances = level.FindCells(RoguelikeRoomSymbols.ENTRANCE);
            Camera camera = Camera.main;
            if (entrances.Count == 0 || camera == null)
            {
                UnityEngine.Debug.LogError("[Roguelike] The level has no entrance or the scene has no main camera.");
                return false;
            }

            if (_root != null)
                Object.Destroy(_root.gameObject);

            Level = level;
            _root = RoguelikeLevelRoot.Create(level, style);
            RoguelikeLevelLighting.Apply(level, style.Light);
            RoguelikeCameraFrame.Attach(camera);
            PlaceCamera(entrances[0], GetOpenDirection(entrances[0]));
            return true;
        }

        // The map comes from the save and only the look comes from the definitions.
        // A lost level or style must not lock the player out of a started raid.
        private RoguelikeLevelStyle LoadStyle(string levelId)
        {
            string styleId = null;
            if (levelId != null && _definitions.Levels.TryGetValue(levelId, out RoguelikeLevelDef level))
                styleId = level.Style;

            RoguelikeLevelStyle style = TryLoadStyle(styleId);
            if (style != null || styleId == RoguelikeLevelStyleDef.DEFAULT_ID)
                return style;

            UnityEngine.Debug.LogError($"[Roguelike] Level '{levelId}' is shown in the style '{RoguelikeLevelStyleDef.DEFAULT_ID}'.");
            return TryLoadStyle(RoguelikeLevelStyleDef.DEFAULT_ID);
        }

        private RoguelikeLevelStyle TryLoadStyle(string styleId)
        {
            if (styleId == null || !_definitions.Styles.TryGetValue(styleId, out RoguelikeLevelStyleDef definition))
            {
                UnityEngine.Debug.LogError($"[Roguelike] Style '{styleId}' was not found.");
                return null;
            }

            List<string> issues = new List<string>();
            RoguelikeLevelStyle style = RoguelikeLevelStyleLoader.Load(definition, issues);
            if (style == null)
                UnityEngine.Debug.LogError("[Roguelike] " + string.Join("\n", issues));

            return style;
        }

        public void PlaceCamera(Vector2Int cell, Vector2Int facing)
        {
            Pose pose = RoguelikeLevelGeometry.GetEyePose(cell, facing);
            Camera.main.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        /// <summary>Direction with the longest free line, so the first look is not into a wall.</summary>
        public Vector2Int GetOpenDirection(Vector2Int cell)
        {
            Vector2Int best = RoguelikeGridPaths.DIRECTIONS[0];
            int bestLength = -1;
            foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
            {
                int length = 0;
                while (Level.IsWalkable(cell + direction * (length + 1), false))
                    length++;

                if (length <= bestLength)
                    continue;

                bestLength = length;
                best = direction;
            }

            return best;
        }
    }
}
