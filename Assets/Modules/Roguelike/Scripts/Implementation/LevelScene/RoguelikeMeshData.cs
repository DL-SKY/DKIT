using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Quads grouped by texture. Every texture becomes a submesh with its own material.
    /// </summary>
    public sealed class RoguelikeMeshData
    {
        // Keeps texture samples off the edge of a neighbour variant in the strip.
        private const float UV_INSET = 0.001f;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly Dictionary<Texture2D, List<int>> _triangles = new Dictionary<Texture2D, List<int>>();

        public bool IsEmpty => _vertices.Count == 0;

        public int GetQuadCount(Texture2D texture)
        {
            return _triangles.TryGetValue(texture, out List<int> indices) ? indices.Count / 6 : 0;
        }

        /// <summary>Quad with a whole tile on it.</summary>
        public void AddQuad(
            Texture2D texture,
            Vector3 center,
            Vector3 right,
            Vector3 up,
            int variant,
            Color bottomColor,
            Color topColor)
        {
            AddQuad(texture, center, right, up, variant, bottomColor, topColor, Vector2.one);
        }

        /// <param name="right">From the left edge to the right one, as seen from the front.</param>
        /// <param name="up">From the bottom edge to the top one.</param>
        /// <param name="variant">Tile of the texture strip.</param>
        /// <param name="bottomColor">RGB multiplies the texture, alpha is own light that ignores darkness.</param>
        /// <param name="tilePart">Shown part of the tile, counted from its bottom left corner. Keeps pixels of small quads the same size.</param>
        public void AddQuad(
            Texture2D texture,
            Vector3 center,
            Vector3 right,
            Vector3 up,
            int variant,
            Color bottomColor,
            Color topColor,
            Vector2 tilePart)
        {
            int first = _vertices.Count;
            Vector3 halfRight = right * 0.5f;
            Vector3 halfUp = up * 0.5f;
            _vertices.Add(center - halfRight - halfUp);
            _vertices.Add(center - halfRight + halfUp);
            _vertices.Add(center + halfRight + halfUp);
            _vertices.Add(center + halfRight - halfUp);

            Vector3 normal = Vector3.Cross(up, right).normalized;
            for (int i = 0; i < 4; i++)
                _normals.Add(normal);

            int variantCount = RoguelikeLevelStyle.GetTileCount(texture);
            float left = (variant + UV_INSET) / variantCount;
            float rightEdge = (variant + tilePart.x - UV_INSET) / variantCount;
            float topEdge = tilePart.y - UV_INSET;
            _uvs.Add(new Vector2(left, UV_INSET));
            _uvs.Add(new Vector2(left, topEdge));
            _uvs.Add(new Vector2(rightEdge, topEdge));
            _uvs.Add(new Vector2(rightEdge, UV_INSET));

            _colors.Add(bottomColor);
            _colors.Add(topColor);
            _colors.Add(topColor);
            _colors.Add(bottomColor);

            if (!_triangles.TryGetValue(texture, out List<int> indices))
            {
                indices = new List<int>();
                _triangles.Add(texture, indices);
            }

            indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        /// <param name="textures">Gets textures of the submeshes, in their order.</param>
        public Mesh ToMesh(string name, List<Texture2D> textures)
        {
            Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetColors(_colors);
            mesh.subMeshCount = _triangles.Count;
            foreach (KeyValuePair<Texture2D, List<int>> pair in _triangles)
            {
                mesh.SetTriangles(pair.Value, textures.Count);
                textures.Add(pair.Key);
            }

            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
