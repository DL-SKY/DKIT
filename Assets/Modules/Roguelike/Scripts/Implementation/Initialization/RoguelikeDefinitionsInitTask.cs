using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Windows.Scripts.Components;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    public sealed class RoguelikeDefinitionsInitTask : TaskBase
    {
        private readonly RoguelikeDefinitionsManager _definitionsManager;

        public RoguelikeDefinitionsInitTask(int weight, RoguelikeDefinitionsManager definitionsManager) : base(weight)
        {
            _definitionsManager = definitionsManager;
        }

        public override void Run()
        {
            _definitionsManager.Init();
            if (!_definitionsManager.IsReady)
            {
                UnityEngine.Debug.LogError("[Roguelike] Definitions catalog has no usable camera settings or rules.");
                Fail(RoguelikeInitErrorCodes.DEFINITIONS);
                return;
            }

            PressButton.LongPressSeconds = _definitionsManager.Rules.LongPressMs / 1000f;
            Complete();
        }
    }
}
