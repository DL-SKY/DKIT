using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Keeps the 3D view between the top of the safe area and the panel of controls. The height of the panel is constant.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RoguelikeCameraFrame : MonoBehaviour
    {
        /// <summary>Height of the panel from the bottom of the safe area in canvas units, the same as in the prefab of GameplayView.</summary>
        public const float CONTROLS_HEIGHT = 800f;

        // Reference size of the canvas of windows. It is scaled to fit the whole screen.
        private const float CANVAS_WIDTH = 1080f;
        private const float CANVAS_HEIGHT = 2160f;

        // The angle in the settings is for this window. A narrower one keeps the side view, otherwise enemies
        // on neighbour lines go out of the frame. It shows more of the floor and the ceiling instead.
        private const float DESIGN_ASPECT = RoguelikeHandsView.DESIGN_ASPECT;
        private const float BACKDROP_DEPTH_OFFSET = -1f;

        private Camera _camera;
        private float _fieldOfView;
        private Vector2Int _screenSize;
        private Rect _safeArea;

        public static void Attach(Camera camera)
        {
            if (camera.GetComponent<RoguelikeCameraFrame>() == null)
                camera.gameObject.AddComponent<RoguelikeCameraFrame>();
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _fieldOfView = _camera.fieldOfView;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            CreateBackdrop();
            Refresh();
        }

        private void Update()
        {
            if (_screenSize.x != Screen.width || _screenSize.y != Screen.height || _safeArea != Screen.safeArea)
                Refresh();
        }

        private void Refresh()
        {
            _screenSize = new Vector2Int(Screen.width, Screen.height);
            _safeArea = Screen.safeArea;
            Rect viewport = GetViewport(_screenSize, _safeArea);
            _camera.rect = viewport;
            _camera.fieldOfView = GetFieldOfView(_fieldOfView, viewport.width * _screenSize.x / (viewport.height * _screenSize.y));
        }

        /// <summary>Viewport of the camera in parts of the screen.</summary>
        public static Rect GetViewport(Vector2Int screenSize, Rect safeArea)
        {
            float scale = Mathf.Min(screenSize.x / CANVAS_WIDTH, screenSize.y / CANVAS_HEIGHT);
            // Whole pixels, under the edge of the panel: no gap between them.
            float bottom = Mathf.Floor(safeArea.y + CONTROLS_HEIGHT * scale);
            return new Rect(
                safeArea.x / screenSize.x,
                bottom / screenSize.y,
                safeArea.width / screenSize.x,
                (safeArea.yMax - bottom) / screenSize.y);
        }

        /// <summary>Vertical angle of the camera in a window with this aspect.</summary>
        public static float GetFieldOfView(float designFieldOfView, float aspect)
        {
            if (aspect >= DESIGN_ASPECT)
                return designFieldOfView;

            float tangent = Mathf.Tan(designFieldOfView * 0.5f * Mathf.Deg2Rad) * DESIGN_ASPECT / aspect;
            return 2f * Mathf.Atan(tangent) * Mathf.Rad2Deg;
        }

        // A camera clears only its own window, the rest of the screen would keep old frames.
        private void CreateBackdrop()
        {
            Camera backdrop = new GameObject("Backdrop Camera").AddComponent<Camera>();
            backdrop.transform.SetParent(transform, false);
            backdrop.depth = _camera.depth + BACKDROP_DEPTH_OFFSET;
            backdrop.cullingMask = 0;
            backdrop.clearFlags = CameraClearFlags.SolidColor;
            backdrop.backgroundColor = Color.black;
        }
    }
}
