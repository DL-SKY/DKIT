using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Arrow or spell on its way. One object is used for all shots: they fly one by one.
    /// </summary>
    public sealed class RoguelikeShotView : MonoBehaviour
    {
        // The same pixel size as on the walls.
        private const float PIXELS_PER_UNIT = 24f;

        private RoguelikePicture _picture;
        private Vector3 _from;
        private Vector3 _to;
        private float _seconds;
        private float _time;

        public static RoguelikeShotView Create(Transform parent, Mesh mesh, Material material)
        {
            RoguelikeShotView view = new GameObject("Shot").AddComponent<RoguelikeShotView>();
            view.transform.SetParent(parent, false);
            view._picture = RoguelikePicture.Add(view.gameObject, Texture2D.whiteTexture, mesh, material);
            view.gameObject.SetActive(false);
            return view;
        }

        public void Fly(string texturePath, Vector3 from, Vector3 to, float seconds)
        {
            Texture2D texture = Resources.Load<Texture2D>(texturePath);
            if (texture == null)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Shot texture '{texturePath}' was not found.");
                return;
            }

            _picture.Show(texture);
            transform.localScale = new Vector3(texture.width, texture.height) / PIXELS_PER_UNIT;
            _from = from;
            _to = to;
            _seconds = seconds;
            _time = 0f;
            Place();
            gameObject.SetActive(true);
        }

        private void Update()
        {
            _time += Time.deltaTime;
            Place();
            if (_time >= _seconds)
                gameObject.SetActive(false);
        }

        private void Place()
        {
            transform.position = Vector3.Lerp(_from, _to, _time / _seconds);
            transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(_to - _from, Vector3.up) * GetSide());
        }

        // The picture has one side: it is turned to the hero both ways.
        private float GetSide()
        {
            Camera camera = Camera.main;
            return camera == null || Vector3.Dot(camera.transform.forward, _to - _from) >= 0f ? 1f : -1f;
        }
    }
}
