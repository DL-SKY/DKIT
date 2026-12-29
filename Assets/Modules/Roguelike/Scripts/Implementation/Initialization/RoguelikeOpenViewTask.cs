using Modules.Initializer.Scripts.Tasks;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Managers;
using UnityEngine;
using Zenject.Scripts.Factories;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Opens a window while the loader is still on top.
    /// </summary>
    public sealed class RoguelikeOpenViewTask<TView, TViewModel> : TaskBase
        where TView : ViewBase<TViewModel>
        where TViewModel : ViewModelBase
    {
        private readonly string _viewPath;
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;

        public RoguelikeOpenViewTask(int weight, string viewPath, WindowsManager windowsManager, ViewModelFactory viewModelFactory) : base(weight)
        {
            _viewPath = viewPath;
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
        }

        public override void Run()
        {
            if (Resources.Load<TView>(_viewPath) == null)
            {
                UnityEngine.Debug.LogError($"[Roguelike] View prefab '{_viewPath}' was not found.");
                Fail(RoguelikeInitErrorCodes.VIEW);
                return;
            }

            _windowsManager.OpenView<TView, TViewModel>(_viewPath, _viewModelFactory.Create<TViewModel>());
            Complete();
        }
    }
}
