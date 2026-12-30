using Modules.Roguelike.Scripts.Implementation.Definitions;
using TMPro;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// One enemy on the scene: a flat picture that faces the camera, a shadow and a short text above.
    /// </summary>
    public sealed class RoguelikeEnemyView : MonoBehaviour
    {
        // The same pixel size as on the walls.
        public const float PIXELS_PER_UNIT = 24f;

        private const float MOVE_SECONDS = 0.22f;
        private const float HOP_HEIGHT = 0.12f;
        private const float BREATH_SPEED = 3f;
        private const float BREATH_SIZE = 0.04f;
        private const float LUNGE_DISTANCE = 0.7f;
        private const float SHAKE_DISTANCE = 0.12f;
        private const float SHAKE_COUNT = 3f;
        private const float TEXT_HEIGHT = 0.75f;
        private const float TEXT_RISE = 0.35f;
        private const float TEXT_SIZE = 4f;
        private const float TEXT_ROOM = 0.6f;
        private const float MARK_GAP = 0.06f;
        private const float MARK_SIZE = 2.6f;
        private const float MARK_ROOM = 0.45f;
        private const float MARK_SHIFT = -0.15f;

        // Two lines: the arrow and the chance to hit.
        private const float TARGET_ROOM = 0.62f;

        private static readonly int FLASH_ID = Shader.PropertyToID("_Flash");

        private MaterialPropertyBlock _properties;
        private RoguelikeFigureView _figure;
        private TextMeshPro _text;
        private TextMeshPro _mark;
        private TextMeshPro _target;
        private RoguelikeEnemyAnimation _animation;
        private float _breathShift;
        private Vector3 _fromPoint;
        private float _moveTime = MOVE_SECONDS;

        public RoguelikeEnemyMood Mood { get; set; }

        public Vector2Int Cell { get; private set; }

        /// <summary>Where shots fly to and from.</summary>
        public Vector3 Middle => transform.position + Vector3.up * (_figure.Size.y * 0.5f);

        public bool IsMoving => _moveTime < MOVE_SECONDS;

        public static RoguelikeEnemyView Create(Transform parent, string viewName, Texture2D texture, Texture2D shadow, Mesh mesh, Material material)
        {
            RoguelikeFigureView figure = RoguelikeFigureView.Create(parent, viewName, texture, shadow, mesh, material, PIXELS_PER_UNIT);
            RoguelikeEnemyView view = figure.gameObject.AddComponent<RoguelikeEnemyView>();
            view.Build(figure);
            return view;
        }

        public void PlaceAt(Vector2Int cell)
        {
            Cell = cell;
            _moveTime = MOVE_SECONDS;
            transform.localPosition = RoguelikeLevelGeometry.GetFloorCenter(cell);
        }

        /// <summary>The way of several enemies is shown at the same time, so it is not an animation of an event.</summary>
        public void MoveTo(Vector2Int cell)
        {
            _fromPoint = transform.localPosition;
            _fromPoint.y = 0f;
            Cell = cell;
            _moveTime = 0f;
        }

        private void Update()
        {
            if (!IsMoving)
                return;

            _moveTime = Mathf.Min(_moveTime + Time.deltaTime, MOVE_SECONDS);
            float part = _moveTime / MOVE_SECONDS;
            transform.localPosition = Vector3.Lerp(_fromPoint, RoguelikeLevelGeometry.GetFloorCenter(Cell), part)
                + Vector3.up * (Mathf.Sin(part * Mathf.PI) * HOP_HEIGHT);
        }

        /// <param name="part">Progress of the animation from 0 to 1.</param>
        public void Animate(RoguelikeEnemyAnimation animation, float part)
        {
            _animation = animation;
            float wave = Mathf.Sin(part * Mathf.PI);
            float height = 1f;
            float shift = 0f;
            float forward = 0f;
            float flash = 0f;
            switch (animation)
            {
                case RoguelikeEnemyAnimation.Attack:
                    forward = wave * LUNGE_DISTANCE;
                    break;
                case RoguelikeEnemyAnimation.Hit:
                    shift = Mathf.Sin(part * Mathf.PI * 2f * SHAKE_COUNT) * SHAKE_DISTANCE * (1f - part);
                    flash = 1f - part;
                    break;
                case RoguelikeEnemyAnimation.Death:
                    height = 1f - part;
                    break;
                case RoguelikeEnemyAnimation.WakeUp:
                    height = 1f + wave * 0.25f;
                    break;
            }

            // The local z looks away from the camera.
            _figure.Body.localPosition = new Vector3(shift, 0f, -forward);
            _figure.Body.localScale = new Vector3(_figure.Size.x, _figure.Size.y * height, 1f);
            _properties.SetFloat(FLASH_ID, flash);
            _figure.BodyRenderer.SetPropertyBlock(_properties);
            // The ceiling must not cut the text of a tall enemy.
            float textHeight = Mathf.Min(_figure.Size.y * TEXT_HEIGHT + part * TEXT_RISE, RoguelikeLevelGeometry.WALL_HEIGHT - TEXT_ROOM);
            _text.transform.localPosition = Vector3.up * textHeight + Vector3.back * 0.1f;
        }

        public void ShowText(string text, Color color)
        {
            _text.text = text;
            _text.color = color;
            // All of them are over the head.
            _mark.enabled = false;
            _target.enabled = false;
        }

        /// <summary>Signs that stay above the enemy between turns.</summary>
        /// <param name="hitPercent">Chance to hit the current target. Null for other enemies.</param>
        /// <param name="scale">Makes the chance of a far enemy readable.</param>
        public void ShowMark(string text, int? hitPercent, float scale = 1f)
        {
            _mark.text = text;
            _target.text = hitPercent.HasValue ? $"▼\n{hitPercent}%" : string.Empty;
            // A tall enemy almost touches the ceiling, so its signs are over the head and not above it.
            float room = hitPercent.HasValue ? TARGET_ROOM * scale : 0f;
            float height = Mathf.Min(_figure.Size.y + MARK_GAP, RoguelikeLevelGeometry.WALL_HEIGHT - MARK_ROOM - room);
            _target.transform.localScale = Vector3.one * scale;
            _target.transform.localPosition = new Vector3(0f, height, MARK_SHIFT);
            _mark.transform.localPosition = new Vector3(0f, height + room, MARK_SHIFT);
        }

        /// <param name="minSize">The least size of the touch zone in pixels: a far enemy is smaller than a finger. Zero for the picture itself.</param>
        /// <param name="distance">From the point to the middle of the picture, in pixels.</param>
        public bool IsUnder(Vector2 screenPoint, Camera camera, float minSize, out float distance)
        {
            Vector3 side = transform.right * (_figure.Size.x * 0.5f);
            Vector3 low = camera.WorldToScreenPoint(transform.position - side);
            Vector3 high = camera.WorldToScreenPoint(transform.position + side + Vector3.up * _figure.Size.y);
            Vector2 offset = screenPoint - (Vector2)(low + high) * 0.5f;
            distance = offset.magnitude;
            return low.z > 0f
                && Mathf.Abs(offset.x) <= Mathf.Max(high.x - low.x, minSize) * 0.5f
                && Mathf.Abs(offset.y) <= Mathf.Max(high.y - low.y, minSize) * 0.5f;
        }

        public void Stop()
        {
            Animate(RoguelikeEnemyAnimation.None, 0f);
            _text.text = string.Empty;
            _mark.enabled = true;
            _target.enabled = true;
        }

        public void Face(Vector3 cameraForward)
        {
            _figure.Face(cameraForward);
            if (_animation != RoguelikeEnemyAnimation.None)
                return;

            float speed = Mood == RoguelikeEnemyMood.Asleep ? BREATH_SPEED * 0.5f : BREATH_SPEED;
            float breath = Mathf.Sin(Time.time * speed + _breathShift) * BREATH_SIZE;
            _figure.Body.localScale = new Vector3(_figure.Size.x * (1f - breath), _figure.Size.y * (1f + breath), 1f);
        }

        private void Build(RoguelikeFigureView figure)
        {
            _figure = figure;
            _breathShift = Random.value * Mathf.PI * 2f;
            _properties = new MaterialPropertyBlock();
            _figure.BodyRenderer.GetPropertyBlock(_properties);

            _text = CreateText("Text", TEXT_SIZE);
            _mark = CreateText("Mark", MARK_SIZE);
            _target = CreateText("Target", MARK_SIZE);
            ShowMark(string.Empty, null);
            Stop();
        }

        private TextMeshPro CreateText(string textName, float size)
        {
            TextMeshPro text = new GameObject(textName).AddComponent<TextMeshPro>();
            text.transform.SetParent(transform, false);
            text.alignment = TextAlignmentOptions.Bottom;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.pivot = new Vector2(0.5f, 0f);
            text.rectTransform.sizeDelta = new Vector2(RoguelikeLevelGeometry.CELL_SIZE, 0.5f);
            return text;
        }
    }
}
