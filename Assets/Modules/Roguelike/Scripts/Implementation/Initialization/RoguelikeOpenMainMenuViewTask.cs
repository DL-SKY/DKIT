using Modules.Initializer.Scripts.Tasks;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Modules.Windows.Scripts.Managers;
using UnityEngine;
using Zenject.Scripts.Factories;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Opens the main menu window while the loader is still on top.
    /// </summary>
    public sealed class RoguelikeOpenMainMenuViewTask : TaskBase
    {
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;

        public RoguelikeOpenMainMenuViewTask(int weight, WindowsManager windowsManager, ViewModelFactory viewModelFactory) : base(weight)
        {
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
        }

        public override void Run()
        {
            if (Resources.Load<MainMenuView>(MainMenuView.Path) == null)
            {
                UnityEngine.Debug.LogError("[Roguelike] Main menu view prefab was not found.");
                Fail(RoguelikeInitErrorCodes.MAIN_MENU_VIEW);
                return;
            }

            var viewModel = _viewModelFactory.Create<MainMenuViewModel>();
            _windowsManager.OpenView<MainMenuView, MainMenuViewModel>(MainMenuView.Path, viewModel);
            Complete();
        }
    }
}
