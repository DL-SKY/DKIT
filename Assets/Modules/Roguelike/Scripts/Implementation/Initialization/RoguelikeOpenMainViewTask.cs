using Modules.Initializer.Scripts.Tasks;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Modules.Windows.Scripts.Managers;
using UnityEngine;
using Zenject.Scripts.Factories;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Opens the empty main window while the loader is still on top.
    /// </summary>
    public sealed class RoguelikeOpenMainViewTask : TaskBase
    {
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;

        public RoguelikeOpenMainViewTask(int weight, WindowsManager windowsManager, ViewModelFactory viewModelFactory) : base(weight)
        {
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
        }

        public override void Run()
        {
            if (Resources.Load<RoguelikeMainView>(RoguelikeMainView.Path) == null)
            {
                UnityEngine.Debug.LogError("[Roguelike] Main view prefab was not found.");
                Fail(RoguelikeInitErrorCodes.MAIN_VIEW);
                return;
            }

            var viewModel = _viewModelFactory.Create<RoguelikeMainViewModel>();
            _windowsManager.OpenView<RoguelikeMainView, RoguelikeMainViewModel>(RoguelikeMainView.Path, viewModel);
            Complete();
        }
    }
}
