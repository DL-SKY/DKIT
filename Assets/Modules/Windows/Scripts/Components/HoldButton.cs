using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Modules.Windows.Scripts.Components
{
    /// <summary>
    /// Tells when a finger goes down on the object and when it leaves or goes up.
    /// </summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private int? _pointerId;

        public event Action Pressed;
        public event Action Released;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId.HasValue)
                return;

            _pointerId = eventData.pointerId;
            Pressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release(eventData.pointerId);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release(eventData.pointerId);
        }

        private void OnDisable()
        {
            Release(_pointerId);
        }

        // The game may lose focus without a pointer event.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                Release(_pointerId);
        }

        private void Release(int? pointerId)
        {
            if (!_pointerId.HasValue || _pointerId != pointerId)
                return;

            _pointerId = null;
            Released?.Invoke();
        }
    }
}
