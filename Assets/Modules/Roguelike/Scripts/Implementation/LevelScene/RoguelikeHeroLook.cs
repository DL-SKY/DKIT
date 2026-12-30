using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Small look around on top of the look direction of the hero. It changes only the picture:
    /// steps still go along the direction of the hero, and nothing is saved.
    /// </summary>
    public sealed class RoguelikeHeroLook
    {
        private readonly RoguelikeCameraSettingsDef _settings;

        // X - to the right, Y - up, in degrees.
        private Vector2 _angles;
        private Vector2 _releasedAngles;
        private float _returnTime;
        private bool _isHeld;

        public Quaternion Rotation => Quaternion.Euler(-_angles.y, _angles.x, 0f);

        public RoguelikeHeroLook(RoguelikeCameraSettingsDef settings)
        {
            _settings = settings;
        }

        /// <param name="screenWidths">Drag in widths of the screen: both axes have the same speed.</param>
        public void Drag(Vector2 screenWidths)
        {
            _isHeld = true;
            Vector2 angles = _angles + screenWidths * _settings.LookDegreesPerScreenWidth;
            _angles = new Vector2(
                Mathf.Clamp(angles.x, -_settings.LookYawLimit, _settings.LookYawLimit),
                Mathf.Clamp(angles.y, -_settings.LookPitchLimit, _settings.LookPitchLimit));
        }

        public void Release()
        {
            _isHeld = false;
            _releasedAngles = _angles;
            _returnTime = 0f;
        }

        /// <summary>Turns the view back after the release.</summary>
        public void Tick(float deltaTime)
        {
            if (_isHeld || _angles == Vector2.zero)
                return;

            _returnTime += deltaTime;
            float part = _settings.LookReturnSeconds > 0f ? Mathf.Clamp01(_returnTime / _settings.LookReturnSeconds) : 1f;
            _angles = Vector2.Lerp(_releasedAngles, Vector2.zero, Mathf.SmoothStep(0f, 1f, part));
        }
    }
}
