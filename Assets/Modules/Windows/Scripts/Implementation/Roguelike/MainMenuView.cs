using Modules.Windows.Scripts.Base;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class MainMenuView : ViewBase<MainMenuViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/MainMenuView";

        [SerializeField] private Button _playButton;

        protected override void InitImplementation()
        {
        }

        protected override void Subscribe()
        {
            _playButton.onClick.AddListener(OnPlayButtonClick);
        }

        protected override void Unsubscribe()
        {
            _playButton.onClick.RemoveListener(OnPlayButtonClick);
        }

        private void OnPlayButtonClick()
        {
            _viewModel.Play();
        }
    }
}
