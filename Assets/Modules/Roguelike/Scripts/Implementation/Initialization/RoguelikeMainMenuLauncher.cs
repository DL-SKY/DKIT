using System.Collections.Generic;
using Modules.Initializer.Scripts.Tasks;
using Modules.Windows.Scripts.Implementation.Roguelike;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Returns the player to the main menu.
    /// </summary>
    public sealed class RoguelikeMainMenuLauncher : RoguelikeSceneLauncher
    {
        protected override string SceneName => RoguelikeSceneNames.MAIN_MENU;

        protected override void AddTasks(List<TaskBase> tasks)
        {
            tasks.Add(new RoguelikeLoadSceneTask(TASK_WEIGHT, SceneName, _coroutineHolder));
            tasks.Add(new RoguelikeCameraInitTask(TASK_WEIGHT, _definitions));
        }

        protected override TaskBase CreateOpenViewTask()
        {
            return new RoguelikeOpenViewTask<MainMenuView, MainMenuViewModel>(0, MainMenuView.Path, _windowsManager, _viewModelFactory);
        }
    }
}
