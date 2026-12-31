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
            if (_presenter.TryShow())
                Complete();
            else
                Fail(RoguelikeInitErrorCodes.LEVEL);
        }
    }
}
