using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeCharacterCardView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private GameObject _selection;

        private string _id;

        public event Action<string> Clicked;

        public void Show(RoguelikeCharacterInfo character, bool isSelected)
        {
            _id = character.Id;
            Sprite sprite = string.IsNullOrEmpty(character.Sprite) ? null : Resources.Load<Sprite>(character.Sprite);
            _icon.sprite = sprite;
            _icon.enabled = sprite != null;
            _text.text = character.Text;
            _selection.SetActive(isSelected);
            _button.interactable = character.Id != null;
        }

        private void Awake()
        {
            _button.onClick.AddListener(() => Clicked?.Invoke(_id));
        }
    }
}
