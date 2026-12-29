using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Components;
using UnityEngine;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeLoadView : ViewBase<RoguelikeLoadViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeLoadView";

        [SerializeField] private ProgressBar _progressBar;

        protected override void InitImplementation()
        {
            UpdateProgress();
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
        }

        private void UpdateProgress()
        {
            _progressBar.SetFillAmount(_viewModel.Progress);
        }
    }
}
