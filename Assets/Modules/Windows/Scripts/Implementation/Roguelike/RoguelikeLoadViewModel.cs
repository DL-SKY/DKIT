using Modules.Initializer.Scripts.Core;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Settings;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeLoadViewModel : ViewModelBase
    {
        public const string ON_CHANGE_PROGRESS = "ON_CHANGE_PROGRESS";
        public const string ON_CHANGE_ERROR = "ON_CHANGE_ERROR";

        public float Progress { get; private set; }

        /// <summary>Why the loading has stopped for good. Null while it goes on.</summary>
        public string ErrorText { get; private set; }

        private IProgressable _progressableHolder;

        public void Init(IProgressable progressableHolder)
        {
            _progressableHolder = progressableHolder;
            Progress = 0.0f;
            Subscribe();
        }

        public void ShowError(string text)
        {
            ErrorText = text;
            SendOnChange(ON_CHANGE_ERROR);
        }

        protected override Options CreateOptions()
        {
            return new Options(canCloseOnEsc: false, hideInHistory: false, sortingLayer: SortingOrderLayer.PRELOADER);
        }

        private void Subscribe()
        {
            if (_progressableHolder != null)
                _progressableHolder.OnProgressChange += OnProgressChangeHandler;
        }

        private void Unsubscribe()
        {
            if (_progressableHolder != null)
                _progressableHolder.OnProgressChange -= OnProgressChangeHandler;
        }

        private void OnProgressChangeHandler(int currentValue, int maxValue)
        {
            Progress = maxValue > 0 ? currentValue * 1.0f / maxValue : 0.0f;
            SendOnChange(ON_CHANGE_PROGRESS);
        }

        public override void Dispose()
        {
            Unsubscribe();
        }
    }
}
