using System;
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

            bool isOpen = false;
            TViewModel model = default;
            try
            {
                model = _viewModelFactory.Create<TViewModel>();
                _windowsManager.OpenView<TView, TViewModel>(_viewPath, model);
                isOpen = true;
            }
            catch (Exception exception)
            {
                // Without a result the task queue never ends and the loader stays on the screen.
                UnityEngine.Debug.LogError($"[Roguelike] View '{_viewPath}' was not opened: {exception}");
                model?.Dispose();
            }

            // Outside of the try block: the next tasks run inside Complete.
            if (isOpen)
                Complete();
            else
                Fail(RoguelikeInitErrorCodes.VIEW);
        }
    }
}
