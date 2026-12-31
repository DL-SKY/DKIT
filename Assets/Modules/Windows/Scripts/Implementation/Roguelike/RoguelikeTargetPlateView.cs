using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Raid;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Health of the target and the chance to hit it, over its head. The states of the target are above the bar.
    /// Its pivot is in the middle of the lower edge, its anchors are in the lower left corner of the 3D window.
    /// </summary>
    public sealed class RoguelikeTargetPlateView : MonoBehaviour
    {
        private const float FRAME_GAP = 16f;
        private const float OBSTACLE_GAP = 8f;

        // At this distance from the side of an obstacle the plate begins to go down, so it does not jump when the camera turns.
        private const float OBSTACLE_SLOPE = 48f;

        [SerializeField] private RectTransform _frame;
        [Tooltip("Panels at the top of the 3D window. The plate goes below them.")]
        [SerializeField] private RectTransform[] _obstacles;
        [SerializeField] private RoguelikeBarView _bar;
        [SerializeField] private TMP_Text _hitPercentText;

        [Header("Above the bar")]
        [SerializeField] private GameObject _signsRow;
        [SerializeField] private Image[] _signIcons;
        [Tooltip("One for every icon.")]
        [SerializeField] private TMP_Text[] _signCounts;
        [SerializeField] private GameObject _noteRow;
        [SerializeField] private Image _noteIcon;
        [SerializeField] private TMP_Text _noteText;

        private readonly List<Rect> _obstacleRects = new List<Rect>();
        private IReadOnlyList<RoguelikeSign> _shownSigns;

        public void Show(RoguelikeTarget target)
        {
            _bar.Show(target.Health, target.MaxHealth, $"{target.Health}/{target.MaxHealth}");
            _hitPercentText.text = target.HitPercent + (target.IsHitUnsure ? "%?" : "%");
        }

        /// <param name="mark">Null hides the plate.</param>
        public void Place(RoguelikeTargetMark? mark)
        {
            gameObject.SetActive(mark.HasValue);
            if (!mark.HasValue)
                return;

            ShowSigns(mark.Value.Signs);
            ShowNote(mark.Value.Note);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_frame, mark.Value.ScreenPoint, null, out Vector2 point);
            _obstacleRects.Clear();
            foreach (RectTransform obstacle in _obstacles)
                _obstacleRects.Add(GetRectInFrame(obstacle));

            // The empty row of signs counts too: the bar must not move when a sign or a damage number appears.
            RectTransform plate = (RectTransform)transform;
            plate.anchoredPosition = FindPlace(
                point - _frame.rect.min, plate.rect.size, _frame.rect.size, _obstacleRects);
        }

        /// <summary>
        /// Keeps the plate inside the frame and below the obstacles. All points are from the lower left corner of the frame.
        /// </summary>
        /// <param name="head">Where the middle of the lower edge should be.</param>
        /// <returns>Middle of the lower edge.</returns>
        public static Vector2 FindPlace(Vector2 head, Vector2 size, Vector2 frame, IReadOnlyList<Rect> obstacles)
        {
            float half = size.x * 0.5f;
            float x = Mathf.Clamp(head.x, half + FRAME_GAP, frame.x - half - FRAME_GAP);
            float top = Mathf.Min(head.y + size.y, frame.y - FRAME_GAP);
            foreach (Rect obstacle in obstacles)
            {
                float distance = Mathf.Max(obstacle.xMin - (x + half), x - half - obstacle.xMax);
                float limit = Mathf.Min(top, obstacle.yMin - OBSTACLE_GAP);
                top = Mathf.Lerp(limit, top, distance / OBSTACLE_SLOPE);
            }

            // Whole units: the pixels of the pictures must not tremble.
            return new Vector2(Mathf.Round(x), Mathf.Round(top - size.y));
        }

        private Rect GetRectInFrame(RectTransform panel)
        {
            Vector2 min = (Vector2)_frame.InverseTransformPoint(panel.TransformPoint(panel.rect.min)) - _frame.rect.min;
            return new Rect(min, panel.rect.size);
        }

        private void ShowSigns(IReadOnlyList<RoguelikeSign> signs)
        {
            // It is called every frame, the list changes only with the signs.
            if (ReferenceEquals(_shownSigns, signs))
                return;

            _shownSigns = signs;
            for (int i = 0; i < _signIcons.Length; i++)
            {
                bool isUsed = i < signs.Count;
                _signIcons[i].gameObject.SetActive(isUsed);
                _signCounts[i].gameObject.SetActive(isUsed && signs[i].TurnsLeft.HasValue);
                if (!isUsed)
                    continue;

                _signIcons[i].sprite = Resources.Load<Sprite>(signs[i].Sprite ?? string.Empty);
                _signCounts[i].text = signs[i].TurnsLeft?.ToString() ?? string.Empty;
            }
        }

        private void ShowNote(RoguelikeHeadNote? note)
        {
            _signsRow.SetActive(!note.HasValue);
            _noteRow.SetActive(note.HasValue);
            if (!note.HasValue)
                return;

            _noteIcon.gameObject.SetActive(note.Value.Icon != null);
            _noteIcon.sprite = note.Value.Icon;
            _noteText.gameObject.SetActive(note.Value.Text.Length > 0);
            _noteText.text = note.Value.Text;
            _noteText.color = note.Value.Color;
        }
    }
}
