using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeItemCellView : MonoBehaviour
    {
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
            _countText.text = item.Count > 1 ? item.Count.ToString() : item.Uid != null && sprite == null ? "?" : string.Empty;
            _captionText.text = item.Caption ?? string.Empty;
            _selection.SetActive(isSelected);
            _button.interactable = item.Uid != null;
        }

        private void Awake()
        {
            _button.onClick.AddListener(() => Clicked?.Invoke(_uid));
        }
    }
}
