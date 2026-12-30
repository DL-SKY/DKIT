using System.Linq;
using Modules.Windows.Scripts.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeInfoView : ViewBase<RoguelikeInfoViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeInfoView";

        private const float ICON_SIZE = 170f;
        private const float SIGNS_ROOM = 140f;

        [SerializeField] private RawImage _icon;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _closeButton;
        [SerializeField] private RectTransform _panel;

        [Tooltip("Icons of an enemy between its picture and the text. Without them the window is shorter.")]
        [SerializeField] private RoguelikeActionRowView _signs;

        protected override void InitImplementation()
        {
            // Enemies have textures and not sprites, a texture is loaded from both.
            Texture2D texture = string.IsNullOrEmpty(_viewModel.Sprite) ? null : Resources.Load<Texture2D>(_viewModel.Sprite);
            _icon.texture = texture;
            _icon.enabled = texture != null;
            if (texture != null)
                _icon.rectTransform.sizeDelta = new Vector2(texture.width, texture.height) * (ICON_SIZE / Mathf.Max(texture.width, texture.height));

            _titleText.text = _viewModel.Title;
            _text.text = _viewModel.Text;

            bool hasSigns = _viewModel.Signs.Count > 0;
            _signs.gameObject.SetActive(hasSigns);
            if (!hasSigns)
                return;

            _panel.sizeDelta += new Vector2(0f, SIGNS_ROOM);
            _text.rectTransform.anchoredPosition -= new Vector2(0f, SIGNS_ROOM);
            _signs.Show(_viewModel.Signs.Select(RoguelikeActionInfo.FromSign).ToList());
            // A short row stands in the middle.
            RectTransform row = (RectTransform)_signs.transform;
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
    }
}
