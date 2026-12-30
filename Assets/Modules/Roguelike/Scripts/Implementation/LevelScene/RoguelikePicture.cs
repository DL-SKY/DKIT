using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Shows a texture on a quad with a shared material.
    /// Keeps a reference to the texture: a property block does not, and Unity unloads the texture after a change of the scene.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class RoguelikePicture : MonoBehaviour
    {
        private static readonly int MAIN_TEX_ID = Shader.PropertyToID("_MainTex");

        [SerializeField] private Texture2D _texture;

        public Renderer Renderer { get; private set; }

        public static RoguelikePicture Add(GameObject quad, Texture2D texture, Mesh mesh, Material material)
        {
            RoguelikePicture picture = quad.AddComponent<RoguelikePicture>();
            quad.GetComponent<MeshFilter>().sharedMesh = mesh;
            picture.Renderer = quad.GetComponent<MeshRenderer>();
            picture.Renderer.sharedMaterial = material;
            picture.Show(texture);
            return picture;
        }

        public void Show(Texture2D texture)
        {
            _texture = texture;
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetTexture(MAIN_TEX_ID, texture);
            Renderer.SetPropertyBlock(properties);
        }
    }
}
