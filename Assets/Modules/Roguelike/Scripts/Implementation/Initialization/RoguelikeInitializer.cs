using System.Collections.Generic;
using Modules.Initializer.Scripts.Core;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Utils.Scripts.Components;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Modules.Windows.Scripts.Managers;
using UnityEngine;
using Zenject;
using Zenject.Scripts.Factories;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Startup for the Roguelike scene. Does not run Adventure, Match3 or Space init tasks.
    /// </summary>
    public sealed class RoguelikeInitializer : MonoBehaviour
    {
        private const int TASK_WEIGHT = 10;
        private const float FULL_BAR_PAUSE_SECONDS = 0.25f;

        private InitializeTasker _tasker;

        private void Start()
        {
            var container = ProjectContext.Instance.Container;
            var windowsManager = container.Resolve<WindowsManager>();
            var viewModelFactory = container.Resolve<ViewModelFactory>();
            var definitions = container.Resolve<RoguelikeDefinitionsManager>();
            var state = container.Resolve<RoguelikeStateManager>();
            var updater = container.Resolve<Updater>();
            var loaderViewModel = viewModelFactory.Create<RoguelikeLoadViewModel>();

            var tasks = new List<TaskBase>
            {
                new RoguelikeDefinitionsInitTask(TASK_WEIGHT, definitions),
                new RoguelikeStateInitTask(TASK_WEIGHT, state),
                new RoguelikeCameraInitTask(TASK_WEIGHT, definitions),
                new PauseTask(updater, FULL_BAR_PAUSE_SECONDS, 0),
                new RoguelikeOpenMainViewTask(0, windowsManager, viewModelFactory),
                new CloseViewTask(windowsManager, loaderViewModel, 0),
            };

            _tasker = new InitializeTasker(tasks);
            loaderViewModel.Init(_tasker);
            windowsManager.OpenView<RoguelikeLoadView, RoguelikeLoadViewModel>(RoguelikeLoadView.Path, loaderViewModel);
            _tasker.Run(OnCompleted, OnFailed);
        }

        private void OnCompleted()
        {
            UnityEngine.Debug.Log("[Roguelike] Initialization complete.");
        }

        private void OnFailed(int errorCode)
        {
            UnityEngine.Debug.LogError($"[Roguelike] Initialization failed with error {errorCode}.");
        }

        private void OnDestroy()
        {
            _tasker?.Dispose();
            _tasker = null;
        }
    }
}
