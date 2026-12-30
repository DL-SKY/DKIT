using System;
using Modules.Windows.Scripts.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeActionButtonView : MonoBehaviour
    {
        [SerializeField] private PressButton _button;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _countText;

        [Tooltip("Out of the canvas group of the button: a disabled button must show it brightly.")]
        [SerializeField] private TMP_Text _turnsText;

        [Tooltip("Dark layer under the turns.")]
        [SerializeField] private GameObject _shade;

        private string _id;

        public event Action<string> Tapped;
        public event Action<string> LongPressed;

        public void Show(RoguelikeActionInfo info)
        {
            if (_id != info.Id)
                _button.Cancel();

            _id = info.Id;
            Sprite sprite = string.IsNullOrEmpty(info.Sprite) ? null : Resources.Load<Sprite>(info.Sprite);
            _icon.sprite = sprite;
            _icon.enabled = sprite != null;
            _countText.text = info.Count?.ToString() ?? string.Empty;
            _turnsText.text = info.TurnsLeft > 0 ? info.TurnsLeft.ToString() : string.Empty;
            _shade.SetActive(info.TurnsLeft > 0);
            _button.IsInteractable = info.CanUse;
        }

        private void Awake()
        {
            _button.Tapped += () => Tapped?.Invoke(_id);
            _button.LongPressed += () => LongPressed?.Invoke(_id);
        }
    }
}
