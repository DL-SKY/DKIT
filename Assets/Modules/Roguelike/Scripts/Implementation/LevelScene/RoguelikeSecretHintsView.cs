using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// A crack that glows for a moment on a secret wall close to the hero and in the frame.
    /// </summary>
    public sealed class RoguelikeSecretHintsView : MonoBehaviour
    {
        // They are in Resources, so the shader gets into a build.
        private const string MATERIAL_PATH = "Styles/Roguelike/Creature";
        private const string TEXTURE_PATH = "Effects/Roguelike/SecretCrack";

        private const int MAX_DISTANCE = 3;
        private const float FIRST_PAUSE_SECONDS = 1f;
        private const float PAUSE_SECONDS = 4.5f;
        private const float GLOW_SECONDS = 0.9f;
        private const float GLOW_POWER = 0.5f;
        private const float WALL_GAP = 0.02f;

        private static readonly int MAIN_TEX_ID = Shader.PropertyToID("_MainTex");
        private static readonly int FLASH_ID = Shader.PropertyToID("_Flash");

        private readonly List<Renderer> _cracks = new List<Renderer>();
        private RoguelikeLevel _level;
        private Camera _camera;
        private Mesh _mesh;
        private Material _material;
        private Texture2D _texture;
        private MaterialPropertyBlock _properties;
        private float _time;
        private bool _isWallSeen;

        public void Init(RoguelikeLevel level, Camera viewCamera, Mesh mesh)
        {
            _camera = viewCamera;
            _mesh = mesh;
            _material = Resources.Load<Material>(MATERIAL_PATH);
            _texture = Resources.Load<Texture2D>(TEXTURE_PATH);
            _properties = new MaterialPropertyBlock();
            Show(level);
        }

        /// <summary>Places the cracks again, for example after a wall has opened.</summary>
        public void Show(RoguelikeLevel level)
        {
            _level = level;
            foreach (Renderer crack in _cracks)
                Destroy(crack.gameObject);

            _cracks.Clear();
            foreach (Vector2Int cell in _level.FindCells(RoguelikeRoomSymbols.SECRET_WALL))
            {
                foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
                {
                    if (_level.IsWalkable(cell + direction, false))
                        AddCrack(cell, direction);
                }
            }
        }

        private void Update()
        {
            bool isWallSeen = false;
            foreach (Renderer crack in _cracks)
                isWallSeen |= IsInSight(crack.transform);

            // The pause starts again when the hero comes to a wall.
            if (isWallSeen && !_isWallSeen)
                _time = -FIRST_PAUSE_SECONDS;

            _isWallSeen = isWallSeen;
            _time += Time.deltaTime;
            if (_time > GLOW_SECONDS)
                _time = -PAUSE_SECONDS;

            bool isGlowing = isWallSeen && _time >= 0f;
            float glow = Mathf.Sin(Mathf.Clamp01(_time / GLOW_SECONDS) * Mathf.PI);
            foreach (Renderer crack in _cracks)
            {
                crack.enabled = isGlowing && IsInSight(crack.transform);
                if (!crack.enabled)
                    continue;

                crack.GetPropertyBlock(_properties);
                _properties.SetFloat(FLASH_ID, glow * GLOW_POWER);
                crack.SetPropertyBlock(_properties);
            }
        }

        // The crack looks away from the wall, so the camera must be on its open side. The walls between hide it by themselves.
        private bool IsInSight(Transform crack)
        {
            Vector3 toCrack = crack.position - _camera.transform.position;
            toCrack.y = 0f;
            if (toCrack.magnitude > (MAX_DISTANCE + 1) * RoguelikeLevelGeometry.CELL_SIZE || Vector3.Dot(toCrack, crack.forward) <= 0f)
                return false;

            Vector3 point = _camera.WorldToViewportPoint(crack.position);
            return point.z > 0f && point.x > 0f && point.x < 1f;
        }

        private void AddCrack(Vector2Int cell, Vector2Int direction)
        {
            GameObject crack = new GameObject($"Secret {cell.x},{cell.y}");
            crack.transform.SetParent(transform, false);
            Vector3 outward = RoguelikeLevelGeometry.GetDirection(direction);
            crack.transform.localPosition = RoguelikeLevelGeometry.GetFloorCenter(cell)
                + outward * (RoguelikeLevelGeometry.CELL_SIZE * 0.5f + WALL_GAP);
            crack.transform.localRotation = Quaternion.LookRotation(-outward);
            crack.transform.localScale = new Vector3(RoguelikeLevelGeometry.CELL_SIZE, RoguelikeLevelGeometry.WALL_HEIGHT, 1f);
            crack.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer crackRenderer = crack.AddComponent<MeshRenderer>();
            crackRenderer.sharedMaterial = _material;
            crackRenderer.enabled = false;
            _properties.Clear();
            _properties.SetTexture(MAIN_TEX_ID, _texture);
            crackRenderer.SetPropertyBlock(_properties);
            _cracks.Add(crackRenderer);
        }
    }
}
