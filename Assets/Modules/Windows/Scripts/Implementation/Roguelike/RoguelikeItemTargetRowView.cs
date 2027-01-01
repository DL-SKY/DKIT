using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeItemTargetRowView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private RoguelikeItemCellView _cell;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _placeText;
        [SerializeField] private GameObject _selection;

        private string _uid;

        public event Action<string> Clicked;

        public void Show(RoguelikeItemTargetInfo target, bool isSelected)
        {
            _uid = target.Cell.Uid;
            // The frame is around the whole row.
            _cell.Show(target.Cell, false);
            _nameText.text = target.Name;
            _placeText.text = target.Place;
            _selection.SetActive(isSelected);
        }

        private void Awake()
        {
            _button.onClick.AddListener(() => Clicked?.Invoke(_uid));
            _cell.Clicked += uid => Clicked?.Invoke(uid);
        }
    }
}
