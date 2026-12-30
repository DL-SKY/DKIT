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
    /// Shows the saved level on the current scene. New and loaded raids go the same way.
    /// </summary>
    public sealed class RoguelikeLevelPresenter
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeHeroLogic _heroLogic;

        private RoguelikeLevelRoot _root;
        private RoguelikeHeroMotion _heroMotion;
        private RoguelikeHeroLook _heroLook;

        /// <summary>The hero has acted or another level is shown.</summary>
        public event Action Changed;

        /// <summary>Level on the scene. Null until the first successful <see cref="TryShow"/>.</summary>
        public RoguelikeLevel Level { get; private set; }

        public RoguelikeLevelPresenter(
            RoguelikeStateManager stateManager,
            RoguelikeDefinitionsManager definitions,
            RoguelikeHeroLogic heroLogic)
        {
            _stateManager = stateManager;
            _definitions = definitions;
            _heroLogic = heroLogic;
        }

        public bool TryShow()
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            RoguelikeLevelState state = raid?.Level;
            if (!RoguelikeLevelStateMapper.IsUsable(state))
            {
                UnityEngine.Debug.LogError("[Roguelike] There is no saved level to show.");
                return false;
            }

            RoguelikeLevelStyle style = LoadStyle(state.LevelId);
            if (style == null)
                return false;

            RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(state);
            Camera camera = Camera.main;
            if (!RoguelikeHeroRules.IsPlaced(level, raid.Hero) || camera == null)
            {
                UnityEngine.Debug.LogError("[Roguelike] The hero is not on the level or the scene has no main camera.");
                return false;
            }

            if (_root != null)
            {
                // Destroyed at the end of the frame, but it must stop moving the camera now.
                _root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_root.gameObject);
            }

            Level = level;
            _root = RoguelikeLevelRoot.Create(level, style);
            RoguelikeLevelLighting.Apply(level, style.Light);
            RoguelikeCameraFrame.Attach(camera);
            _heroMotion = _root.gameObject.AddComponent<RoguelikeHeroMotion>();
            _heroLook = new RoguelikeHeroLook(_definitions.CameraSettings);
            _heroMotion.Init(_heroLogic, _root, camera.transform, _heroLook, raid.Hero);
            _heroMotion.Acted += () => Changed?.Invoke();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Ignored while no level is shown.</summary>
        public void SendCommand(RoguelikeHeroCommand command)
        {
            if (_heroMotion != null)
                _heroMotion.Send(command);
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

        /// <summary>Makes a step and keeps walking until <see cref="ReleaseStep"/> or a wall.</summary>
        public void HoldStep(RoguelikeHeroCommand step)
        {
            if (_heroMotion != null)
                _heroMotion.Hold(step);
        }

        public void ReleaseStep()
        {
            if (_heroMotion != null)
                _heroMotion.Release();
        }

        /// <param name="screenPixels">Movement of the pointer since the last call.</param>
        public void DragLook(Vector2 screenPixels)
        {
            _heroLook?.Drag(screenPixels / Screen.width);
        }

        public void ReleaseLook()
        {
            _heroLook?.Release();
        }

        /// <summary>For cheats: the camera returns to the hero with the next command or a look around.</summary>
        public void PlaceCamera(Vector2Int cell, Vector2Int facing)
        {
            Pose pose = RoguelikeLevelGeometry.GetEyePose(cell, facing);
            Camera.main.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
