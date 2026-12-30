using System;
using System.Collections.Generic;
using Modules.Initializer.Scripts.Core;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Utils.Scripts.Components;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Modules.Windows.Scripts.Managers;
using Zenject;
using Zenject.Scripts.Factories;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Moves the player to another scene and its window under the loader.
    /// </summary>
    public abstract class RoguelikeSceneLauncher
    {
        protected const int TASK_WEIGHT = 10;
        private const float FULL_BAR_PAUSE_SECONDS = 0.25f;

        [Inject] protected readonly WindowsManager _windowsManager;
        [Inject] protected readonly ViewModelFactory _viewModelFactory;
        [Inject] protected readonly RoguelikeDefinitionsManager _definitions;
        [Inject] private readonly Updater _updater;
        [Inject] protected readonly CoroutineHolder _coroutineHolder;

        private InitializeTasker _tasker;
        private RoguelikeLoadViewModel _loaderViewModel;

        /// <summary>Something was not loaded, the old window goes on.</summary>
        public event Action Failed;

        /// <summary>The scene is being changed: the old window is still alive, but it must not open anything.</summary>
        public bool IsLaunching => _tasker != null;

        protected abstract string SceneName { get; }

        /// <param name="previousView">Closed after the new window is open. Stays open when something does not load.</param>
        public void Launch(ViewModelBase previousView)
        {
            if (_tasker != null)
                return;

            _loaderViewModel = _viewModelFactory.Create<RoguelikeLoadViewModel>();
            List<TaskBase> tasks = new List<TaskBase>();
            AddTasks(tasks);
            tasks.Add(new PauseTask(_updater, FULL_BAR_PAUSE_SECONDS, 0));
            tasks.Add(CreateOpenViewTask());
            tasks.Add(new CloseViewTask(_windowsManager, previousView, 0));

            _tasker = new InitializeTasker(tasks);
            _loaderViewModel.Init(_tasker);
            _windowsManager.OpenView<RoguelikeLoadView, RoguelikeLoadViewModel>(RoguelikeLoadView.Path, _loaderViewModel);
            _tasker.Run(OnCompleted, OnFailed);
        }

        /// <summary>Everything between the loader and the new window.</summary>
        protected abstract void AddTasks(List<TaskBase> tasks);

        protected abstract TaskBase CreateOpenViewTask();

        private void OnCompleted()
        {
            Finish();
            UnityEngine.Debug.Log($"[Roguelike] {SceneName} is ready.");
        }

        private void OnFailed(int errorCode)
        {
            Finish();
            UnityEngine.Debug.LogError($"[Roguelike] {SceneName} failed to launch with error {errorCode}.");
            Failed?.Invoke();
        }

        private void Finish()
        {
            _windowsManager.CloseView(_loaderViewModel.ViewHandle);
            _loaderViewModel = null;
            _tasker.Dispose();
            _tasker = null;
        }
    }
}
