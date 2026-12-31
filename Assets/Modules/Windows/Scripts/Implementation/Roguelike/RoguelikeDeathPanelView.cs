using System;
using Modules.Localization.Scripts.Components;
using Modules.Roguelike.Scripts.Implementation.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// The screen of a dead hero. It appears after the last hit and takes no taps before it is seen.
    /// </summary>
    public sealed class RoguelikeDeathPanelView : MonoBehaviour
    {
        private const float DELAY_SECONDS = 0.8f;
        private const float FADE_SECONDS = 0.4f;

        // Units of the canvas in one pixel of the art.
        private const int PIXEL_SIZE = 4;

        // Four full rows: seven worn items, the backpack, the perks and the things that make it bigger.
        private const int CELL_COUNT = 32;

        [Tooltip("It blocks the controls of the raid at once, even while it is not seen.")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _heroText;
        [SerializeField] private RawImage _killerIcon;
        [SerializeField] private TMP_Text _killerCaptionText;
        [SerializeField] private TMP_Text _killerNameText;
        [SerializeField] private RoguelikeItemGridView _items;
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private TMP_Text _depthText;
        [SerializeField] private TMP_Text _turnText;
        [SerializeField] private TMP_Text _killText;
        [SerializeField] private Button _menuButton;

        [Header("Constant texts")]
        [SerializeField] private LocalizationText _titleText;
        [SerializeField] private LocalizationText _lostText;
        [SerializeField] private LocalizationText _depthCaptionText;
        [SerializeField] private LocalizationText _turnCaptionText;
        [SerializeField] private LocalizationText _killCaptionText;
        [SerializeField] private LocalizationText _menuText;

        private RoguelikeDeathInfo _info;
        private float _time;

        public event Action MenuClicked;

        /// <param name="info">Null hides the screen.</param>
        public void Show(RoguelikeDeathInfo info)
        {
            gameObject.SetActive(info != null);
            if (info == null || _info == info)
                return;

            _info = info;
            _time = 0f;
            _group.alpha = 0f;
            _titleText.SetText(RoguelikeTextKeys.DEATH_TITLE);
            _lostText.SetText(RoguelikeTextKeys.DEATH_LOST);
            _depthCaptionText.SetText(RoguelikeTextKeys.DEATH_DEPTH);
            _turnCaptionText.SetText(RoguelikeTextKeys.DEATH_TURNS);
            _killCaptionText.SetText(RoguelikeTextKeys.DEATH_KILLS);
            _menuText.SetText(RoguelikeTextKeys.COMMON_TO_MENU);
            _heroText.text = info.Hero;
            _killerCaptionText.text = info.KillerCaption;
            _killerNameText.text = info.KillerName;
            ShowKiller(info.KillerSprite);
            _items.Show(info.Items, CELL_COUNT, null);
            _goldText.text = info.Gold.ToString();
            _depthText.text = info.Depth.ToString();
            _turnText.text = info.TurnCount.ToString();
            _killText.text = info.KillCount.ToString();
        }

        private void Awake()
        {
            _menuButton.onClick.AddListener(OnMenuClicked);
        }

        private void Update()
        {
            if (_group.alpha >= 1f)
                return;

            _time += Time.deltaTime;
            _group.alpha = Mathf.Clamp01((_time - DELAY_SECONDS) / FADE_SECONDS);
        }

        // Enemies are of different sizes, and a whole number of units keeps their pixels even.
        private void ShowKiller(string path)
        {
            Texture2D texture = string.IsNullOrEmpty(path) ? null : Resources.Load<Texture2D>(path);
            _killerIcon.texture = texture;
            _killerIcon.enabled = texture != null;
            if (texture != null)
                _killerIcon.rectTransform.sizeDelta = new Vector2(texture.width, texture.height) * PIXEL_SIZE;
        }

        private void OnMenuClicked()
        {
            // A tap meant for the raid must not close the screen.
            if (_group.alpha >= 1f)
                MenuClicked?.Invoke();
        }
    }
}
