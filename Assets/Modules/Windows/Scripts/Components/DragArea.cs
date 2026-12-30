using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Modules.Windows.Scripts.Components
{
    /// <summary>
    /// Tells how a finger or a mouse moves over the object while it is pressed. Needs a raycast target.
    /// </summary>
    public sealed class DragArea : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        // Parts of the screen width. A finger always moves a little.
        private const float TAP_DISTANCE = 0.02f;

        private int? _pointerId;
        private float _distance;
        private Vector2 _pressPoint;
        private float _pressTime;
        private bool _isLongDone;

        /// <summary>Movement in screen pixels since the last call.</summary>
        public event Action<Vector2> Dragged;
        public event Action Released;

        /// <summary>A short press almost without movement. Goes after <see cref="Released"/>.</summary>
        public event Action<Vector2> Tapped;

        /// <summary>A finger is held almost without movement. It is not a tap any more, but it may still move.</summary>
        public event Action<Vector2> LongPressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId.HasValue)
                return;

            _pointerId = eventData.pointerId;
            _distance = 0f;
            _pressTime = Time.unscaledTime;
            _pressPoint = eventData.position;
            _isLongDone = false;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            // Taps are found here and not by the event system, so the movement starts without a jump.
            eventData.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_pointerId != eventData.pointerId)
                return;

            _distance += eventData.delta.magnitude;
            Dragged?.Invoke(eventData.delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerId != eventData.pointerId)
                return;

            Release();
            if (!_isLongDone && IsStill)
                Tapped?.Invoke(eventData.position);
        }

        private bool IsStill => _distance <= Screen.width * TAP_DISTANCE;

        private void Update()
        {
            if (!_pointerId.HasValue || _isLongDone || !IsStill || Time.unscaledTime - _pressTime < PressButton.LONG_PRESS_SECONDS)
                return;

            _isLongDone = true;
            LongPressed?.Invoke(_pressPoint);
        }

        private void OnDisable()
        {
            Release();
        }

        // The game may lose focus without a pointer event.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                Release();
        }

        private void Release()
        {
            if (!_pointerId.HasValue)
                return;

            _pointerId = null;
            Released?.Invoke();
        }
    }
}
