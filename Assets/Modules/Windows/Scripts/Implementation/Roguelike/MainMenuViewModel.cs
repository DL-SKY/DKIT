using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Settings;
using Zenject;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class MainMenuViewModel : ViewModelBase
    {
        [Inject] private readonly RoguelikeGameplayLauncher _gameplayLauncher;

        protected override Options CreateOptions()
        {
            return new Options(canCloseOnEsc: false, hideInHistory: false, sortingLayer: SortingOrderLayer.COMMON);
        }

        public void Play()
        {
            _gameplayLauncher.Launch(this);
        }

        public override void Dispose()
        {
        }
    }
}
