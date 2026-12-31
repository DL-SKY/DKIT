using System;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    public sealed class RoguelikeStateInitTask : TaskBase
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeEquipmentRules _equipmentRules;

        public RoguelikeStateInitTask(int weight, RoguelikeStateManager stateManager, RoguelikeEquipmentRules equipmentRules) : base(weight)
        {
            _stateManager = stateManager;
            _equipmentRules = equipmentRules;
        }

        public override void Run()
        {
            try
            {
                _stateManager.Init();
                _stateManager.Load();
                if (_stateManager.IsReady)
                    _stateManager.TakeOffLostItems(_equipmentRules);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Profile was not loaded: {exception}");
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
