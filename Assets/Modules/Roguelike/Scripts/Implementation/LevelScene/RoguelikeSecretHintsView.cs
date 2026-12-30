using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// A faint band of light that runs over a secret wall close to the hero and in the frame.
    /// The look and the times are in the material, they are read every frame and can be tuned in Play.
    /// </summary>
    public sealed class RoguelikeSecretHintsView : MonoBehaviour
    {
        // It is in Resources, so its shader gets into a build.
        public const string MATERIAL_PATH = "Styles/Roguelike/SecretShine";

        private const int MAX_DISTANCE = 3;
        private const float FIRST_PAUSE_SECONDS = 1f;

        private static readonly int PROGRESS_ID = Shader.PropertyToID("_Progress");
        private static readonly int TEXELS_ID = Shader.PropertyToID("_Texels");
        private static readonly int RUN_SECONDS_ID = Shader.PropertyToID("_RunSeconds");
        private static readonly int PERIOD_SECONDS_ID = Shader.PropertyToID("_PeriodSeconds");

        private readonly List<Renderer> _shines = new List<Renderer>();
        private RoguelikeLevel _level;
        private Camera _camera;
        private Mesh _mesh;
        private Material _material;
        private MaterialPropertyBlock _properties;
        private float _time;
        private bool _isWallSeen;

        /// <param name="wallTexture">The band goes by pixels of this texture.</param>
        public void Init(RoguelikeLevel level, Camera viewCamera, Mesh mesh, Texture2D wallTexture)
        {
            _camera = viewCamera;
            _mesh = mesh;
            _material = Resources.Load<Material>(MATERIAL_PATH);
            _properties = new MaterialPropertyBlock();
            _properties.SetFloat(TEXELS_ID, wallTexture.height);
            Show(level);
        }

        /// <summary>Places the bands again, for example after a wall has opened.</summary>
        public void Show(RoguelikeLevel level)
        {
            _level = level;
            foreach (Renderer shine in _shines)
                Destroy(shine.gameObject);

            _shines.Clear();
            foreach (Vector2Int cell in _level.FindCells(RoguelikeRoomSymbols.SECRET_WALL))
            {
                foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
                {
                    if (_level.IsWalkable(cell + direction, false))
                        AddShine(cell, direction);
                }
            }
        }

        private void Update()
        {
            bool isWallSeen = false;
            foreach (Renderer shine in _shines)
                isWallSeen |= IsInSight(shine.transform);

            // The pause starts again when the hero comes to a wall.
            if (isWallSeen && !_isWallSeen)
                _time = -FIRST_PAUSE_SECONDS;
            else
                _time += Time.deltaTime;

            _isWallSeen = isWallSeen;
            float runSeconds = _material.GetFloat(RUN_SECONDS_ID);
            if (_time >= Mathf.Max(_material.GetFloat(PERIOD_SECONDS_ID), runSeconds))
                _time = 0f;

            bool isRunning = isWallSeen && _time >= 0f && _time < runSeconds;
            _properties.SetFloat(PROGRESS_ID, _time / runSeconds);
            foreach (Renderer shine in _shines)
            {
                // Between the runs nothing is drawn: the wall must not differ from the others.
                shine.enabled = isRunning && IsInSight(shine.transform);
                if (shine.enabled)
                    shine.SetPropertyBlock(_properties);
            }
        }

        // The band looks away from the wall, so the camera must be on its open side. The walls between hide it by themselves.
        private bool IsInSight(Transform shine)
        {
            Vector3 toShine = shine.position - _camera.transform.position;
            toShine.y = 0f;
            if (toShine.magnitude > (MAX_DISTANCE + 1) * RoguelikeLevelGeometry.CELL_SIZE || Vector3.Dot(toShine, shine.forward) <= 0f)
                return false;

            Vector3 point = _camera.WorldToViewportPoint(shine.position);
            return point.z > 0f && point.x > 0f && point.x < 1f;
        }

        private void AddShine(Vector2Int cell, Vector2Int direction)
        {
            GameObject shine = new GameObject($"Secret {cell.x},{cell.y}");
            shine.transform.SetParent(transform, false);
            Vector3 outward = RoguelikeLevelGeometry.GetDirection(direction);
            shine.transform.localPosition = RoguelikeLevelGeometry.GetFloorCenter(cell)
                + outward * (RoguelikeLevelGeometry.CELL_SIZE * 0.5f);
            shine.transform.localRotation = Quaternion.LookRotation(-outward);
            shine.transform.localScale = new Vector3(RoguelikeLevelGeometry.CELL_SIZE, RoguelikeLevelGeometry.WALL_HEIGHT, 1f);
            shine.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer shineRenderer = shine.AddComponent<MeshRenderer>();
            shineRenderer.sharedMaterial = _material;
            shineRenderer.enabled = false;
            _shines.Add(shineRenderer);
        }
    }
}
