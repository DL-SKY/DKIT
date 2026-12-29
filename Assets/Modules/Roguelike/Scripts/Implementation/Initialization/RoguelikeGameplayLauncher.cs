using System.Collections.Generic;
using Modules.Initializer.Scripts.Core;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Utils.Scripts.Components;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Modules.Windows.Scripts.Managers;
using Zenject;
using Zenject.Scripts.Factories;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Moves the player from a menu window to the gameplay scene and its window under the loader.
    /// </summary>
    public sealed class RoguelikeGameplayLauncher
    {
        private const int TASK_WEIGHT = 10;
        private const float FULL_BAR_PAUSE_SECONDS = 0.25f;

        [Inject] private readonly WindowsManager _windowsManager;
        [Inject] private readonly ViewModelFactory _viewModelFactory;
        [Inject] private readonly RoguelikeDefinitionsManager _definitions;
        [Inject] private readonly RoguelikeRaidStarter _raidStarter;
        [Inject] private readonly RoguelikeLevelPresenter _levelPresenter;
        [Inject] private readonly Updater _updater;
        [Inject] private readonly CoroutineHolder _coroutineHolder;

        private InitializeTasker _tasker;
        private RoguelikeLoadViewModel _loaderViewModel;

        /// <param name="previousView">Closed after the gameplay window is open. Stays open when the raid or the scene does not load.</param>
        public void Launch(ViewModelBase previousView)
        {
            if (_tasker != null)
                return;

            _loaderViewModel = _viewModelFactory.Create<RoguelikeLoadViewModel>();
            var tasks = new List<TaskBase>
            {
                new RoguelikeRaidInitTask(TASK_WEIGHT, _raidStarter),
                new RoguelikeLoadSceneTask(TASK_WEIGHT, RoguelikeSceneNames.GAMEPLAY, _coroutineHolder),
                new RoguelikeCameraInitTask(TASK_WEIGHT, _definitions),
                new RoguelikeShowLevelTask(TASK_WEIGHT, _levelPresenter),
                new PauseTask(_updater, FULL_BAR_PAUSE_SECONDS, 0),
                new RoguelikeOpenViewTask<GameplayView, GameplayViewModel>(0, GameplayView.Path, _windowsManager, _viewModelFactory),
                new CloseViewTask(_windowsManager, previousView, 0),
            };

            _tasker = new InitializeTasker(tasks);
            _loaderViewModel.Init(_tasker);
            _windowsManager.OpenView<RoguelikeLoadView, RoguelikeLoadViewModel>(RoguelikeLoadView.Path, _loaderViewModel);
            _tasker.Run(OnCompleted, OnFailed);
        }

        private void OnCompleted()
        {
            Finish();
            UnityEngine.Debug.Log("[Roguelike] Gameplay scene is ready.");
        }

        private void OnFailed(int errorCode)
        {
            Finish();
            UnityEngine.Debug.LogError($"[Roguelike] Gameplay launch failed with error {errorCode}.");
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
