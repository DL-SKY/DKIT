using UnityEngine;

namespace Modules.Windows.Scripts.Components
{
    /// <summary>
    /// Keeps the rect inside the safe area, also when the screen changes while the window is open.
    /// Its parent must cover the whole screen or be inside another SafeAreaRect: then the rect takes all of the parent.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaRect : MonoBehaviour
    {
        private RectTransform _rect;
        private Vector2Int _screenSize;
        private Rect _safeArea;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            // The holder of windows is already inside the safe area, the second offset would be extra.
            if (transform.parent != null && transform.parent.GetComponentInParent<SafeAreaRect>(true) != null)
            {
                _rect.anchorMin = Vector2.zero;
                _rect.anchorMax = Vector2.one;
                enabled = false;
                return;
            }

            ApplyOffset();
        }

        private void Update()
        {
            if (_screenSize.x != Screen.width || _screenSize.y != Screen.height || _safeArea != Screen.safeArea)
                ApplyOffset();
        }

        private void ApplyOffset()
        {
            _screenSize = new Vector2Int(Screen.width, Screen.height);
            _safeArea = Screen.safeArea;
            // A minimized game may have no screen, the last place is kept.
            if (_screenSize.x <= 0 || _screenSize.y <= 0)
                return;

            var anchorMin = _safeArea.position;
            var anchorMax = _safeArea.position + _safeArea.size;

            anchorMin.x /= _screenSize.x;
            anchorMin.y /= _screenSize.y;
            anchorMax.x /= _screenSize.x;
            anchorMax.y /= _screenSize.y;

            _rect.anchorMin = anchorMin;
            _rect.anchorMax = anchorMax;
        }
    }
}
