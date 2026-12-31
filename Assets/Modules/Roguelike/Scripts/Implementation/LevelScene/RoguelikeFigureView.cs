using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Flat picture that stands on the floor, always faces the camera and has a shadow. Enemies, things and chests are made of it.
    /// </summary>
    public sealed class RoguelikeFigureView : MonoBehaviour
    {
        private const float SHADOW_HEIGHT = 0.01f;

        private RoguelikePicture _picture;

        public Vector2 Size { get; private set; }

        public Transform Body => _picture.transform;

        public Renderer BodyRenderer => _picture.Renderer;

        /// <param name="shadow">Null for a figure without a shadow.</param>
        public static RoguelikeFigureView Create(
            Transform parent,
            string figureName,
            Texture2D texture,
            Texture2D shadow,
            Mesh mesh,
            Material material,
            Material shadowMaterial,
            float pixelsPerUnit)
        {
            RoguelikeFigureView figure = new GameObject(figureName).AddComponent<RoguelikeFigureView>();
            figure.transform.SetParent(parent, false);
            figure.Build(texture, shadow, mesh, material, shadowMaterial, pixelsPerUnit);
            return figure;
        }

        /// <summary>Another picture of the same width in place of the old one.</summary>
        public void Show(Texture2D texture)
        {
            _picture.Show(texture);
            Size = new Vector2(Size.x, Size.x * texture.height / texture.width);
            Body.localScale = new Vector3(Size.x, Size.y, 1f);
        }

        /// <summary>Only around the vertical axis: a look up or down must not tilt the picture.</summary>
        public void Face(Vector3 cameraForward)
        {
            cameraForward.y = 0f;
            if (cameraForward != Vector3.zero)
                transform.rotation = Quaternion.LookRotation(cameraForward);
        }

        private void Build(Texture2D texture, Texture2D shadow, Mesh mesh, Material material, Material shadowMaterial, float pixelsPerUnit)
        {
            Size = new Vector2(texture.width, texture.height) / pixelsPerUnit;
            _picture = CreateQuad("Body", texture, mesh, material);
            Body.localScale = new Vector3(Size.x, Size.y, 1f);
            if (shadow == null)
                return;

            Transform shadowQuad = CreateQuad("Shadow", shadow, mesh, shadowMaterial).transform;
            shadowQuad.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowQuad.localScale = new Vector3(Size.x, Size.x * 0.5f, 1f);
            shadowQuad.localPosition = new Vector3(0f, SHADOW_HEIGHT, -Size.x * 0.25f);
        }

        private RoguelikePicture CreateQuad(string quadName, Texture2D texture, Mesh mesh, Material material)
        {
            GameObject quad = new GameObject(quadName);
            quad.transform.SetParent(transform, false);
            return RoguelikePicture.Add(quad, texture, mesh, material);
        }
    }
}
