using System.Collections.Generic;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Implementation.Roguelike;
using Zenject;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Prepares a raid and shows it on the gameplay scene.
    /// </summary>
    public sealed class RoguelikeGameplayLauncher : RoguelikeSceneLauncher
    {
        [Inject] private readonly RoguelikeRaidPreparation _raidPreparation;
        [Inject] private readonly RoguelikeLevelPresenter _levelPresenter;

        private string _characterId;

        protected override string SceneName => RoguelikeSceneNames.GAMEPLAY;

        /// <param name="characterId">Who goes down when there is no raid to continue.</param>
        public void Launch(ViewModelBase previousView, string characterId)
        {
            _characterId = characterId;
            Launch(previousView);
        }

        protected override void AddTasks(List<TaskBase> tasks)
        {
            tasks.Add(new RoguelikeRaidInitTask(TASK_WEIGHT, _raidPreparation, _characterId));
            tasks.Add(new RoguelikeLoadSceneTask(TASK_WEIGHT, SceneName, _coroutineHolder));
            tasks.Add(new RoguelikeCameraInitTask(TASK_WEIGHT, _definitions));
            tasks.Add(new RoguelikeShowLevelTask(TASK_WEIGHT, _levelPresenter));
        }

        protected override TaskBase CreateOpenViewTask()
        {
            return new RoguelikeOpenViewTask<GameplayView, GameplayViewModel>(0, GameplayView.Path, _windowsManager, _viewModelFactory);
        }
    }
}
