using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Keeps the 3D view in a nearly square window at the top of the safe area. The place below is for controls.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RoguelikeCameraFrame : MonoBehaviour
    {
        // On the whole portrait screen the side view is too narrow to see enemies on neighbour lines.
        private const float ASPECT = 0.9f;
        private const float BACKDROP_DEPTH_OFFSET = -1f;

        private Camera _camera;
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
            _camera.rect = GetViewport(_screenSize, _safeArea);
        }

        /// <summary>Viewport of the camera in parts of the screen.</summary>
        public static Rect GetViewport(Vector2Int screenSize, Rect safeArea)
        {
            float height = Mathf.Min(safeArea.width / ASPECT, safeArea.height);
            return new Rect(
                safeArea.x / screenSize.x,
                (safeArea.yMax - height) / screenSize.y,
                safeArea.width / screenSize.x,
                height / screenSize.y);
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
