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

        [SerializeField] private RawImage _icon;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _closeButton;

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
        }

        protected override void Subscribe()
        {
            _closeButton.onClick.AddListener(_viewModel.Close);
        }

        protected override void Unsubscribe()
        {
            _closeButton.onClick.RemoveListener(_viewModel.Close);
        }
    }
}
