using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using TMPro;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// One enemy on the scene: a flat picture that faces the camera, a shadow and signs above the head.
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
        private const float TEXT_RISE = 0.35f;
        private const float TEXT_SIZE = 4.2f;
        private const float TEXT_ROOM = 0.6f;
        private const float TEXT_GAP = 0.05f;

        // At this distance the signs have their own size. Nearer and farther they stay almost the same on the screen.
        private const float SIGN_DISTANCE = 5f;
        private const float MIN_SIGN_SCALE = 0.46f;
        private const float MAX_SIGN_SCALE = 1.6f;
        private const float CEILING_GAP = 0.03f;

        // The level, the experience and the gold are written at the top of the frame.
        private const float FRAME_GAP = 0.22f;

        // To the camera: the picture must not cut the signs.
        private const float SIGN_SHIFT = 0.15f;

        private static readonly int FLASH_ID = Shader.PropertyToID("_Flash");

        private MaterialPropertyBlock _properties;
        private RoguelikeFigureView _figure;
        private TextMeshPro _text;
        private SpriteRenderer _textIcon;
        private RoguelikeSignRowView _signs;
        private RoguelikeEnemyAnimation _animation;
        private IReadOnlyList<RoguelikeSign> _shownSigns = new List<RoguelikeSign>();
        private float _signHeight;
        private float _textHeight;
        private float _breathShift;
        private RoguelikeHeadNote? _note;
        private Vector3 _fromPoint;
        private float _moveTime = MOVE_SECONDS;

        public RoguelikeEnemyMood Mood { get; set; }

        /// <summary>The hero sees it. Signs of a hidden enemy must not come out of a wall.</summary>
        public bool IsSeen { get; set; }

        /// <summary>Everything above the head of the target is shown by the window, see <see cref="FindMark"/>.</summary>
        public bool IsTarget { get; private set; }

        public Vector2Int Cell { get; private set; }

        /// <summary>Where shots fly to and from.</summary>
        public Vector3 Middle => transform.position + Vector3.up * (_figure.Size.y * 0.5f);

        public bool IsMoving => _moveTime < MOVE_SECONDS;

        /// <param name="signHeight">From the feet to the lowest sign, in pixels of the picture.</param>
        public static RoguelikeEnemyView Create(
            Transform parent, string viewName, Texture2D texture, int signHeight, Texture2D shadow, Mesh mesh, Material material, Material shadowMaterial)
        {
            RoguelikeFigureView figure = RoguelikeFigureView.Create(parent, viewName, texture, shadow, mesh, material, shadowMaterial, PIXELS_PER_UNIT);
            RoguelikeEnemyView view = figure.gameObject.AddComponent<RoguelikeEnemyView>();
            view._signHeight = signHeight / PIXELS_PER_UNIT;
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
            // The head goes up when the enemy stretches.
            _textHeight = _signHeight * Mathf.Max(height, 1f) + part * TEXT_RISE;
        }

        /// <param name="sprite">Icon before the text, or alone when the text is empty. A path in Resources, null when there is none.</param>
        public void ShowText(string text, Color color, string sprite = null)
        {
            Sprite icon = sprite == null ? null : Resources.Load<Sprite>(sprite);
            _note = new RoguelikeHeadNote(text, color, icon);
            _text.text = text;
            _text.color = color;
            float shift = text.Length > 0 ? _text.GetPreferredValues(text).x * 0.5f + RoguelikeSignRowView.ICON_SIZE * 0.5f + TEXT_GAP : 0f;
            RoguelikeSignRowView.ShowIcon(_textIcon, icon, -shift);
            UpdateVisibility();
        }

        /// <summary>Signs that stay above the enemy between turns.</summary>
        public void ShowMarks(IReadOnlyList<RoguelikeSign> signs, bool isTarget)
        {
            _shownSigns = signs;
            IsTarget = isTarget;
            _signs.Show(
                signs.Select(sign => Resources.Load<Sprite>(sign.Sprite ?? string.Empty)).ToList(),
                signs.Select(sign => sign.TurnsLeft).ToList());
            UpdateVisibility();
        }

        /// <summary>The state has ended in the middle of a turn. The rest of the signs change after it.</summary>
        public void HideSign(string id)
        {
            ShowMarks(_shownSigns.Where(sign => sign.Id != id).ToList(), IsTarget);
        }

        /// <summary>Null when the enemy is out of the frame.</summary>
        public RoguelikeTargetMark? FindMark(Camera camera)
        {
            Vector3 middle = camera.WorldToViewportPoint(Middle);
            if (middle.z <= 0f || middle.x < 0f || middle.x > 1f || middle.y < 0f || middle.y > 1f)
                return null;

            Vector3 point = transform.position + Vector3.up * _signHeight - transform.forward * SIGN_SHIFT;
            return new RoguelikeTargetMark(camera.WorldToScreenPoint(point), _shownSigns, _note);
        }

        // The text and the signs take the same place.
        private void UpdateVisibility()
        {
            _text.gameObject.SetActive(_note.HasValue && !IsTarget);
            _signs.gameObject.SetActive(!_note.HasValue && !IsTarget);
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
            _textIcon.sprite = null;
            _note = null;
            UpdateVisibility();
        }

        public void Face(Camera view)
        {
            _figure.Face(view.transform.forward);
            Vector3 eye = view.transform.position;
            float scale = Mathf.Clamp(Vector3.Distance(transform.position, eye) / SIGN_DISTANCE, MIN_SIGN_SCALE, MAX_SIGN_SCALE);
            // An event over a tall enemy must not go out of the frame. Looking up and down does not count.
            float depth = Vector3.Dot(transform.position - eye, transform.forward) - SIGN_SHIFT;
            float frameTop = eye.y + depth * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) - transform.position.y;
            float textHeight = Mathf.Min(_textHeight, frameTop - TEXT_ROOM * scale - FRAME_GAP);
            PlaceSign(_text.transform, eye, textHeight, scale, TEXT_ROOM);
            PlaceSign(_signs.transform, eye, _signHeight, scale, RoguelikeSignRowView.ICON_SIZE);
            if (_animation != RoguelikeEnemyAnimation.None)
                return;

            float speed = Mood == RoguelikeEnemyMood.Asleep ? BREATH_SPEED * 0.5f : BREATH_SPEED;
            float breath = Mathf.Sin(Time.time * speed + _breathShift) * BREATH_SIZE;
            _figure.Body.localScale = new Vector3(_figure.Size.x * (1f - breath), _figure.Size.y * (1f + breath), 1f);
        }

        // The head of a tall enemy is just under the ceiling. A sign that does not fit there comes closer to the eye
        // and gets smaller: on the screen it stays in the same place over the head, and the ceiling does not cut it.
        private void PlaceSign(Transform sign, Vector3 eye, float height, float scale, float room)
        {
            Vector3 point = transform.position + Vector3.up * height - transform.forward * SIGN_SHIFT;
            float top = point.y + room * scale - eye.y;
            float limit = RoguelikeLevelGeometry.WALL_HEIGHT - CEILING_GAP - eye.y;
            float part = IsSeen && top > limit ? limit / top : 1f;
            sign.position = Vector3.Lerp(eye, point, part);
            sign.localScale = Vector3.one * (scale * part);
        }

        private void Build(RoguelikeFigureView figure)
        {
            _figure = figure;
            _breathShift = Random.value * Mathf.PI * 2f;
            _properties = new MaterialPropertyBlock();
            _figure.BodyRenderer.GetPropertyBlock(_properties);

            _text = CreateText("Text", TEXT_SIZE);
            _textIcon = RoguelikeSignRowView.CreateIcon(_text.transform);
            _signs = RoguelikeSignRowView.Create(transform);
            ShowMarks(new List<RoguelikeSign>(), false);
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
