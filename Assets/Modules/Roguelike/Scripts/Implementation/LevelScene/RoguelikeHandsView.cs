using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Shows held items in front of the camera and moves them with attacks, a covering shield and steps. The look around does not move them on the screen.
    /// </summary>
    public sealed class RoguelikeHandsView : MonoBehaviour
    {
        // Prefabs are set up for this window. In another one the items keep their distance to its edges.
        public const float DESIGN_ASPECT = 0.9f;
        public const float DESIGN_FIELD_OF_VIEW = 60f;

        private const float ATTACK_SECONDS = 0.3f;

        // The blow is fast and the way back is slow.
        private const float ATTACK_PEAK = 0.35f;
        private const float GUARD_RAISE_SECONDS = 0.12f;
        private const float GUARD_HOLD_SECONDS = 0.16f;
        private const float GUARD_RETURN_SECONDS = 0.16f;
        private const float GUARD_SECONDS = GUARD_RAISE_SECONDS + GUARD_HOLD_SECONDS + GUARD_RETURN_SECONDS;
        private const float STEP_SECONDS = 0.25f;
        private const float STEP_DROP = 0.025f;
        private const float STEP_SWAY = 0.012f;

        private readonly List<RoguelikeHeldItemView> _views = new List<RoguelikeHeldItemView>();
        private List<RoguelikeHeldItem> _items = new List<RoguelikeHeldItem>();
        private Camera _camera;
        private readonly List<string> _uids = new List<string>();
        private float _aspect;
        private string _attackUid;
        private float _attackTime = ATTACK_SECONDS;
        private string _guardUid;
        private float _guardTime = GUARD_SECONDS;
        private float _stepTime = STEP_SECONDS;
        private float _stepSide = 1f;

        public static RoguelikeHandsView Attach(Camera camera)
        {
            RoguelikeHandsView view = camera.GetComponentInChildren<RoguelikeHandsView>();
            if (view != null)
                return view;

            view = new GameObject("Hands").AddComponent<RoguelikeHandsView>();
            view.transform.SetParent(camera.transform, false);
            view._camera = camera;
            return view;
        }

        public void Show(List<RoguelikeHeldItem> items)
        {
            foreach (RoguelikeHeldItemView view in _views)
                Destroy(view.gameObject);

            _views.Clear();
            _uids.Clear();
            _items = items;
            _aspect = _camera.aspect;
            foreach (RoguelikeHeldItem item in items)
            {
                RoguelikeHeldItemView prefab = LoadPrefab(item.Item);
                if (prefab == null)
                {
                    UnityEngine.Debug.LogError($"[Roguelike] Hand prefab of '{item.Item.Id}' was not found or is not complete.");
                    continue;
                }

                RoguelikeHeldItemView view = Instantiate(prefab, transform, false);
                view.Place(item.Side == RoguelikeSlotSide.Left, GetEdgeShift(view.transform.localPosition.z, _camera.fieldOfView, _aspect));
                _views.Add(view);
                _uids.Add(item.Uid);
            }

            Animate();
        }

        /// <summary>Null when the prefab cannot be shown.</summary>
        public static RoguelikeHeldItemView LoadPrefab(RoguelikeItemDef item)
        {
            RoguelikeHeldItemView prefab = string.IsNullOrEmpty(item.HandPrefab) ? null : Resources.Load<RoguelikeHeldItemView>(item.HandPrefab);
            return prefab != null && prefab.IsComplete ? prefab : null;
        }

        /// <param name="weaponUid">Null for bare hands: nothing moves.</param>
        public void PlayAttack(string weaponUid)
        {
            StopGuard();
            _attackUid = weaponUid;
            _attackTime = 0f;
        }

        /// <param name="itemUid">The shield that covers. Null: nothing moves.</param>
        public void PlayGuard(string itemUid)
        {
            StopAttack();
            _guardUid = itemUid;
            _guardTime = 0f;
        }

        public void PlayStep()
        {
            _stepTime = 0f;
            _stepSide = -_stepSide;
        }

        private void LateUpdate()
        {
            if (!Mathf.Approximately(_aspect, _camera.aspect))
                Show(_items);

            if (_attackTime >= ATTACK_SECONDS && _guardTime >= GUARD_SECONDS && _stepTime >= STEP_SECONDS)
                return;

            _attackTime = Mathf.Min(_attackTime + Time.deltaTime, ATTACK_SECONDS);
            _guardTime = Mathf.Min(_guardTime + Time.deltaTime, GUARD_SECONDS);
            _stepTime = Mathf.Min(_stepTime + Time.deltaTime, STEP_SECONDS);
            Animate();
        }

        private void Animate()
        {
            float part = _attackTime / ATTACK_SECONDS;
            float attack = part < ATTACK_PEAK ? part / ATTACK_PEAK : (1f - part) / (1f - ATTACK_PEAK);
            attack = Mathf.SmoothStep(0f, 1f, attack);
            float guard = GetGuardStrength();
            float step = Mathf.Sin(_stepTime / STEP_SECONDS * Mathf.PI);
            // All the items go to the same side, so it is not a part of their own movement: the left one is mirrored.
            transform.localPosition = new Vector3(_stepSide * STEP_SWAY, -STEP_DROP, 0f) * step;
            for (int i = 0; i < _views.Count; i++)
            {
                _views[i].Animate(
                    _uids[i] == _attackUid ? attack : 0f,
                    _uids[i] == _guardUid ? guard : 0f);
            }
        }

        // Raise, hold for a fraction of a second, then return.
        private float GetGuardStrength()
        {
            if (_guardTime < GUARD_RAISE_SECONDS)
                return Mathf.SmoothStep(0f, 1f, _guardTime / GUARD_RAISE_SECONDS);

            if (_guardTime < GUARD_RAISE_SECONDS + GUARD_HOLD_SECONDS)
                return 1f;

            float back = (_guardTime - GUARD_RAISE_SECONDS - GUARD_HOLD_SECONDS) / GUARD_RETURN_SECONDS;
            return Mathf.SmoothStep(1f, 0f, back);
        }

        private void StopAttack()
        {
            _attackUid = null;
            _attackTime = ATTACK_SECONDS;
        }

        private void StopGuard()
        {
            _guardUid = null;
            _guardTime = GUARD_SECONDS;
        }

        /// <summary>How far the right bottom corner of the window is from the corner of the window of prefabs.</summary>
        public static Vector2 GetEdgeShift(float depth, float fieldOfView, float aspect)
        {
            float height = depth * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            float designHeight = depth * Mathf.Tan(DESIGN_FIELD_OF_VIEW * 0.5f * Mathf.Deg2Rad);
            return new Vector2(height * aspect - designHeight * DESIGN_ASPECT, designHeight - height);
        }
    }
}
