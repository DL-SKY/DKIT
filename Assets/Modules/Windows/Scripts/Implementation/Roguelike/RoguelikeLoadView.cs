using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Components;
using TMPro;
using UnityEngine;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeLoadView : ViewBase<RoguelikeLoadViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeLoadView";

        private const float ERROR_FONT_SIZE_MIN = 28f;
        private const float ERROR_FONT_SIZE_MAX = 56f;

        [SerializeField] private ProgressBar _progressBar;

        protected override void InitImplementation()
        {
            UpdateProgress();
            UpdateError();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChangeCustom += OnChangeCustomHandler;
        }

        protected override void Unsubscribe()
        {
            _viewModel.OnChangeCustom -= OnChangeCustomHandler;
        }

        private void OnChangeCustomHandler(string tag)
        {
            if (tag == RoguelikeLoadViewModel.ON_CHANGE_PROGRESS)
                UpdateProgress();
            else if (tag == RoguelikeLoadViewModel.ON_CHANGE_ERROR)
                UpdateError();
        }

        private void UpdateProgress()
        {
            _progressBar.SetFillAmount(_viewModel.Progress);
        }

        private void UpdateError()
        {
            if (_viewModel.ErrorText == null)
                return;

            // The only text of the window is the name of the game on the sign. The error is longer, so it gets smaller letters.
            TMP_Text sign = GetComponentInChildren<TMP_Text>(true);
            sign.enableAutoSizing = true;
            sign.fontSizeMin = ERROR_FONT_SIZE_MIN;
            sign.fontSizeMax = ERROR_FONT_SIZE_MAX;
            sign.textWrappingMode = TextWrappingModes.Normal;
            sign.text = _viewModel.ErrorText;
        }
    }
}
