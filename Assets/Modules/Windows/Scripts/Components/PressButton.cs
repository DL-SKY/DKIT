using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Components
{
    /// <summary>
    /// A short tap does the action, a long one asks for information. Inside a scroll a drag cancels both.
    /// </summary>
    public sealed class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        private const float PRESSED_ALPHA = 0.7f;
        private const float DISABLED_ALPHA = 0.4f;

        [SerializeField] private CanvasGroup _group;

        [Tooltip("Optional. With a pressed sprite the button changes the picture instead of fading.")]
        [SerializeField] private Image _background;
        [SerializeField] private Sprite _pressedSprite;

        private int? _pointerId;

        // The finger that may still become a tap. It outlives the release, because the click comes after it.
        private int? _tapPointerId;
        private float _time;
        private bool _isLongDone;
        private bool _isInteractable = true;

        public event Action Tapped;

        /// <summary>Works on a disabled button too: the information tells why it is disabled.</summary>
        public event Action LongPressed;

        /// <summary>Common for all buttons and for <see cref="DragArea"/>. The game sets it at the start from its settings.</summary>
        public static float LongPressSeconds { get; set; } = 0.4f;

        public bool IsInteractable
        {
            get => _isInteractable;
            set
            {
                _isInteractable = value;
                UpdateView();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId.HasValue)
                return;

            _pointerId = eventData.pointerId;
            _tapPointerId = eventData.pointerId;
            _time = 0f;
            _isLongDone = false;
            UpdateView();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release(eventData.pointerId);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release(eventData.pointerId);
        }

        // It comes after the pointer is up, and does not come after a drag of the scroll.
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_tapPointerId != eventData.pointerId)
                return;

            _tapPointerId = null;
            if (_isInteractable)
                Tapped?.Invoke();
        }

        /// <summary>Forgets the current press: the button means another thing now.</summary>
        public void Cancel()
        {
            _tapPointerId = null;
            Release(_pointerId);
        }

        private void Update()
        {
            if (!_pointerId.HasValue || _isLongDone)
                return;

            _time += Time.unscaledDeltaTime;
            if (_time < LongPressSeconds)
                return;

            _isLongDone = true;
            _tapPointerId = null;
            LongPressed?.Invoke();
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
            UpdateView();
        }

        private void UpdateView()
        {
            bool isPressed = _isInteractable && _pointerId.HasValue;
            bool hasPressedSprite = _background != null && _pressedSprite != null;
            if (hasPressedSprite)
                _background.overrideSprite = isPressed ? _pressedSprite : null;

            _group.alpha = !_isInteractable ? DISABLED_ALPHA : isPressed && !hasPressedSprite ? PRESSED_ALPHA : 1f;
        }
    }
}
