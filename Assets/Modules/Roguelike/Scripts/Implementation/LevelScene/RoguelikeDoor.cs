using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Door that goes up into the ceiling. It works for the built-in door and for a prefab of a style.
    /// </summary>
    public sealed class RoguelikeDoor : MonoBehaviour
    {
        // Shorter than a half of a step: the door must be open before the camera goes through it.
        private const float MOVE_SECONDS = 0.1f;

        private float _targetHeight;
        private float _seconds = MOVE_SECONDS;

        /// <summary>For something heavier than a door.</summary>
        public void OpenSlowly(float seconds)
        {
            _seconds = seconds;
            SetOpen(true);
        }

        public void SetOpen(bool isOpen)
        {
            _targetHeight = isOpen ? RoguelikeLevelGeometry.WALL_HEIGHT : 0f;
            enabled = true;
        }

        private void Update()
        {
            Vector3 position = transform.localPosition;
            position.y = Mathf.MoveTowards(position.y, _targetHeight, RoguelikeLevelGeometry.WALL_HEIGHT / _seconds * Time.deltaTime);
            transform.localPosition = position;

            // A resting door needs no updates.
            if (Mathf.Approximately(position.y, _targetHeight))
                enabled = false;
        }
    }
}
