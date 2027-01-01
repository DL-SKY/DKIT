using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Item in a hand: a flat picture in the 3D world in front of the camera. It is the root of a prefab, and the prefab has all the look.
    /// The root is the place of the grip relative to the camera, for the right hand. The picture inside has its own turn and size.
    /// The node between them belongs to animations, so they never change the look.
    /// </summary>
    public sealed class RoguelikeHeldItemView : MonoBehaviour
    {
        [Tooltip("Moved by animations only. It must stay at zero in the prefab.")]
        [SerializeField] private Transform _motion;
        [SerializeField] private SpriteRenderer _picture;

        [Header("Middle of an attack")]
        [SerializeField] private Vector3 _attackShift;
        [SerializeField] private Vector3 _attackAngles;

        [Header("Cover with a shield")]
        [SerializeField] private Vector3 _guardShift;
        [SerializeField] private Vector3 _guardAngles;

        public Sprite Sprite => _picture == null ? null : _picture.sprite;

        public bool IsComplete => _motion != null && _motion != transform && Sprite != null && _picture.transform.IsChildOf(_motion);

        /// <summary>Changes the root made by the prefab, so it is called once.</summary>
        /// <param name="shift">Moves the item to the edges of a window that is not like the one of the prefab.</param>
        public void Place(bool isLeft, Vector2 shift)
        {
            Vector3 position = transform.localPosition;
            position += (Vector3)shift;
            Vector3 scale = transform.localScale;
            if (isLeft)
            {
                position.x = -position.x;
                scale.x = -scale.x;
            }

            transform.localPosition = position;
            transform.localScale = scale;
        }

        /// <param name="attack">Strength of the attack pose from 0 to 1.</param>
        /// <param name="guard">Strength of the cover pose from 0 to 1.</param>
        public void Animate(float attack, float guard = 0f)
        {
            _motion.localPosition = _attackShift * attack + _guardShift * guard;
            _motion.localRotation = Quaternion.Euler(_attackAngles * attack + _guardAngles * guard);
        }
    }
}
