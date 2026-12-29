using System;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    public sealed class RoguelikeStateInitTask : TaskBase
    {
        private readonly RoguelikeStateManager _stateManager;

        public RoguelikeStateInitTask(int weight, RoguelikeStateManager stateManager) : base(weight)
        {
            _stateManager = stateManager;
        }

        public override void Run()
        {
            try
            {
                _stateManager.Init();
                _stateManager.Load();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Profile was not loaded: {exception.Message}");
                Fail(RoguelikeInitErrorCodes.STATE);
                return;
            }

            if (!_stateManager.IsReady)
            {
                Fail(RoguelikeInitErrorCodes.STATE);
                return;
            }

            UnityEngine.Debug.Log($"[Roguelike] Profile ready. Player {_stateManager.State.PlayerId}.");
            Complete();
        }
    }
}
