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
        private int? _pointerId;

        /// <summary>Movement in screen pixels since the last call.</summary>
        public event Action<Vector2> Dragged;
        public event Action Released;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_pointerId.HasValue)
                _pointerId = eventData.pointerId;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            // There is nothing to click here, so the movement starts without a jump.
            eventData.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
                Dragged?.Invoke(eventData.delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
                Release();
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
