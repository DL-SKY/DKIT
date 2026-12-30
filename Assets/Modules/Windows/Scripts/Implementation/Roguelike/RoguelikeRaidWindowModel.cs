using System;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Managers;
using Modules.Windows.Scripts.Settings;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Window over the raid or the main menu. The one who has opened it learns when it is closed.
    /// </summary>
    public abstract class RoguelikeRaidWindowModel : ViewModelBase
    {
        private readonly WindowsManager _windowsManager;

        /// <summary>Called only when the player closes the window, not when the scene goes away.</summary>
        public event Action Closed;

        protected RoguelikeRaidWindowModel(WindowsManager windowsManager)
        {
            _windowsManager = windowsManager;
        }

        public void Close()
        {
            _windowsManager.CloseView(ViewHandle);
            Closed?.Invoke();
        }

        protected override Options CreateOptions()
        {
            return new Options(canCloseOnEsc: false, hideInHistory: false, sortingLayer: SortingOrderLayer.COMMON);
        }

        public override void Dispose()
        {
        }
    }
}
