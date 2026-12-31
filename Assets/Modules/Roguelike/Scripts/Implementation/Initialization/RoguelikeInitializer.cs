using System;
using System.Collections.Generic;
using Modules.Initializer.Scripts.Core;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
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
    /// The last steps load the main menu scene and its window under the loader, so this object is destroyed before the queue ends.
    /// Do not dispose the tasker in OnDestroy: that would stop the remaining tasks.
    /// </summary>
    public sealed class RoguelikeInitializer : MonoBehaviour
    {
        private const int TASK_WEIGHT = 10;
        private const float FULL_BAR_PAUSE_SECONDS = 0.25f;

        // For the case when no language can be loaded.
        private const string FAILURE_TEXT = "The game did not start. Close it and open it again. Error {0}.";

        private InitializeTasker _tasker;
        private RoguelikeLocalization _localization;
        private RoguelikeLoadViewModel _loaderViewModel;

        private void Start()
        {
            var container = ProjectContext.Instance.Container;
            var windowsManager = container.Resolve<WindowsManager>();
            var viewModelFactory = container.Resolve<ViewModelFactory>();
            var definitions = container.Resolve<RoguelikeDefinitionsManager>();
            var state = container.Resolve<RoguelikeStateManager>();
            var updater = container.Resolve<Updater>();
            var coroutineHolder = container.Resolve<CoroutineHolder>();
            _localization = container.Resolve<RoguelikeLocalization>();
            _loaderViewModel = viewModelFactory.Create<RoguelikeLoadViewModel>();

            var tasks = new List<TaskBase>
            {
                new RoguelikeDefinitionsInitTask(TASK_WEIGHT, definitions),
                new RoguelikeStateInitTask(TASK_WEIGHT, state, container.Resolve<RoguelikeEquipmentRules>(), definitions),
                new RoguelikeLocalizationInitTask(TASK_WEIGHT, _localization),
                new RoguelikeLooksInitTask(0, state, container.Resolve<RoguelikeLookLogic>()),
                new RoguelikeLoadSceneTask(TASK_WEIGHT, RoguelikeSceneNames.MAIN_MENU, coroutineHolder),
                new RoguelikeCameraInitTask(TASK_WEIGHT, definitions),
                new PauseTask(updater, FULL_BAR_PAUSE_SECONDS, 0),
                new RoguelikeOpenViewTask<MainMenuView, MainMenuViewModel>(0, MainMenuView.Path, windowsManager, viewModelFactory),
                new CloseViewTask(windowsManager, _loaderViewModel, 0),
            };

            _tasker = new InitializeTasker(tasks);
            _loaderViewModel.Init(_tasker);
            windowsManager.OpenView<RoguelikeLoadView, RoguelikeLoadViewModel>(RoguelikeLoadView.Path, _loaderViewModel);
            _tasker.Run(OnCompleted, OnFailed);
        }

        private void OnCompleted()
        {
            FinishStartup();
            UnityEngine.Debug.Log("[Roguelike] Initialization complete.");
        }

        private void OnFailed(int errorCode)
        {
            FinishStartup();
            UnityEngine.Debug.LogError($"[Roguelike] Initialization failed with error {errorCode}.");
            // There is no menu to return to, so the loader stays and explains it.
            _loaderViewModel.ShowError(GetFailureText(errorCode));
        }

        private string GetFailureText(int errorCode)
        {
            try
            {
                // The queue may stop before the language is loaded.
                if (_localization.IsReady || _localization.TryInit())
                    return _localization.Get(RoguelikeTextKeys.LOAD_FAILED, errorCode);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] No language for the error text: {exception}");
            }

            return string.Format(FAILURE_TEXT, errorCode);
        }

        private void FinishStartup()
        {
            _tasker?.Dispose();
            _tasker = null;
        }
    }
}
