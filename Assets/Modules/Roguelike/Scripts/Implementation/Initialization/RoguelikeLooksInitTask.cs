using System;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Updates the characters of an old profile. Runs after the localization: their names are taken in the language of the game.
    /// </summary>
    public sealed class RoguelikeLooksInitTask : TaskBase
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeLookLogic _lookLogic;

        public RoguelikeLooksInitTask(int weight, RoguelikeStateManager stateManager, RoguelikeLookLogic lookLogic) : base(weight)
        {
            _stateManager = stateManager;
            _lookLogic = lookLogic;
        }

        public override void Run()
        {
            try
            {
                _stateManager.CompleteLooks(_lookLogic);
            }
            catch (Exception exception)
            {
                // The game can be played without portraits, and the next start tries again.
                UnityEngine.Debug.LogError($"[Roguelike] Looks of old characters were not completed: {exception}");
            }

            Complete();
        }
    }
}
