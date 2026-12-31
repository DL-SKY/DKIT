using System;
using Modules.Roguelike.Scripts.Implementation.Characters;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeItemCellView : MonoBehaviour
    {
        // Units. The place of the caption at the bottom and the gap above the picture then.
        private const float CAPTION_HEIGHT = 36f;
        private const float CAPTIONED_ICON_TOP = 10f;

        private const string UNKNOWN_MARK = "?";
        private const string CURSED_MARK = "<color=#FF5A4D>!</color>";

        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _countText;
        [SerializeField] private TMP_Text _captionText;
        [SerializeField] private GameObject _selection;

        private string _uid;

        public event Action<string> Clicked;

        public void Show(RoguelikeItemInfo item, bool isSelected)
        {
            _uid = item.Uid;
            Sprite sprite = string.IsNullOrEmpty(item.Sprite) ? null : Resources.Load<Sprite>(item.Sprite);
            _icon.sprite = sprite;
            _icon.enabled = sprite != null;
            // An item without a picture must still be seen.
            _countText.text = item.Count > 1 ? item.Count.ToString() : item.Uid != null && sprite == null ? UNKNOWN_MARK : GetMark(item.Mark);
            _captionText.text = item.Caption ?? string.Empty;
            FitIcon(!string.IsNullOrEmpty(item.Caption));
            _selection.SetActive(isSelected);
            _button.interactable = item.Uid != null;
        }

        private static string GetMark(RoguelikeItemMark mark)
        {
            switch (mark)
            {
                case RoguelikeItemMark.Unknown:
                    return UNKNOWN_MARK;
                case RoguelikeItemMark.Cursed:
                    return CURSED_MARK;
                default:
                    return string.Empty;
            }
        }

        // The picture must not cover the caption. Without one the gaps are equal on all sides.
        private void FitIcon(bool hasCaption)
        {
            RectTransform icon = _icon.rectTransform;
            float gap = icon.offsetMin.x;
            icon.offsetMin = new Vector2(gap, hasCaption ? CAPTION_HEIGHT : gap);
            icon.offsetMax = new Vector2(-gap, hasCaption ? -CAPTIONED_ICON_TOP : -gap);
        }

        private void Awake()
        {
            _button.onClick.AddListener(() => Clicked?.Invoke(_uid));
        }
    }
}
