using System.Linq;
using Modules.Localization.Scripts.Components;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Windows.Scripts.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeInfoView : ViewBase<RoguelikeInfoViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeInfoView";

        private const float ICON_SIZE = 160f;
        private const float ICON_ROOM = 208f;
        private const float SIGNS_ROOM = 140f;
        private const float READABLE_SIZE = 38f;
        private const float MAX_TEXT_ROOM = 560f;

        [SerializeField] private RawImage _icon;

        [Tooltip("Dark cell under the icon. Without an icon the window is shorter.")]
        [SerializeField] private GameObject _iconFrame;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _closeButton;
        [SerializeField] private LocalizationText _closeText;
        [SerializeField] private RectTransform _panel;

        [Tooltip("Icons of an enemy between its picture and the text. Without them the window is shorter.")]
        [SerializeField] private RoguelikeActionRowView _signs;

        protected override void InitImplementation()
        {
            // Enemies have textures and not sprites, a texture is loaded from both.
            Texture2D texture = string.IsNullOrEmpty(_viewModel.Sprite) ? null : Resources.Load<Texture2D>(_viewModel.Sprite);
            _icon.texture = texture;
            _iconFrame.SetActive(texture != null);
            if (texture != null)
                _icon.rectTransform.sizeDelta = new Vector2(texture.width, texture.height) * (ICON_SIZE / Mathf.Max(texture.width, texture.height));

            _closeText.SetText(RoguelikeTextKeys.COMMON_CONTINUE);
            _titleText.text = _viewModel.Title;
            _text.text = _viewModel.Text;
            FitLongText();

            bool hasSigns = _viewModel.Signs.Count > 0;
            _signs.gameObject.SetActive(hasSigns);
            RectTransform row = (RectTransform)_signs.transform;
            if (texture == null)
            {
                AddRoom(-ICON_ROOM);
                row.anchoredPosition += new Vector2(0f, ICON_ROOM);
            }

            if (!hasSigns)
                return;

            AddRoom(SIGNS_ROOM);
            _signs.Show(_viewModel.Signs.Select(RoguelikeActionInfo.FromSign).ToList());
            // A short row stands in the middle.
            row.sizeDelta = new Vector2(Mathf.Min(row.sizeDelta.x, _signs.ContentWidth), row.sizeDelta.y);
        }

        protected override void Subscribe()
        {
            _closeButton.onClick.AddListener(_viewModel.Close);
            _signs.Tapped += _viewModel.ShowSign;
            _signs.LongPressed += _viewModel.ShowSign;
        }

        protected override void Unsubscribe()
        {
            _closeButton.onClick.RemoveListener(_viewModel.Close);
            _signs.Tapped -= _viewModel.ShowSign;
            _signs.LongPressed -= _viewModel.ShowSign;
        }

        // A long text makes the window higher before its letters become too small.
        private void FitLongText()
        {
            Vector2 size = _text.rectTransform.rect.size;
            _text.enableAutoSizing = false;
            _text.fontSize = READABLE_SIZE;
            float room = Mathf.Clamp(_text.GetPreferredValues(_text.text, size.x, float.PositiveInfinity).y - size.y, 0f, MAX_TEXT_ROOM);
            _text.enableAutoSizing = true;
            _text.rectTransform.sizeDelta += new Vector2(0f, room);
            _panel.sizeDelta += new Vector2(0f, room);
        }

        // Makes the window higher and moves the text down.
        private void AddRoom(float height)
        {
            _panel.sizeDelta += new Vector2(0f, height);
            _text.rectTransform.anchoredPosition -= new Vector2(0f, height);
        }
    }
}
