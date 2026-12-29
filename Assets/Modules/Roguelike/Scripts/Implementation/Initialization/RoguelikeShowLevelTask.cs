using System;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.LevelScene;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Builds the saved level on the gameplay scene.
    /// </summary>
    public sealed class RoguelikeShowLevelTask : TaskBase
    {
        private readonly RoguelikeLevelPresenter _presenter;

        public RoguelikeShowLevelTask(int weight, RoguelikeLevelPresenter presenter) : base(weight)
        {
            _presenter = presenter;
        }

        public override void Run()
        {
            bool isDone;
            try
            {
                isDone = _presenter.TryShow();
            }
            catch (Exception exception)
            {
                // Without a result the task queue never ends and the loader stays on the screen.
                UnityEngine.Debug.LogError($"[Roguelike] Level was not shown: {exception}");
                isDone = false;
            }

            // Outside of the try block: the next tasks run inside Complete.
            if (isDone)
                Complete();
            else
                Fail(RoguelikeInitErrorCodes.LEVEL);
        }
    }
}
