using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Asks before an action that cannot be undone. The confirm button waits for the timer.
    /// </summary>
    public sealed class RoguelikeConfirmView : ViewBase<RoguelikeConfirmViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeConfirmView";

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private TMP_Text _confirmText;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private TMP_Text _cancelText;
        [SerializeField] private ButtonTimerView _confirmTimer;

        protected override void InitImplementation()
        {
            _titleText.text = _viewModel.Title;
            _text.text = _viewModel.Text;
            _confirmText.text = _viewModel.ConfirmTitle;
            _cancelText.text = _viewModel.CancelTitle;
            _confirmTimer.Init(_viewModel.ConfirmTimer);
        }

        protected override void Subscribe()
        {
            _confirmButton.onClick.AddListener(_viewModel.Confirm);
            _cancelButton.onClick.AddListener(_viewModel.Close);
        }

        protected override void Unsubscribe()
        {
            _confirmButton.onClick.RemoveListener(_viewModel.Confirm);
            _cancelButton.onClick.RemoveListener(_viewModel.Close);
        }
    }
}
