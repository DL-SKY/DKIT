using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// The player takes one of the offered rewards for a new level.
    /// </summary>
    public sealed class ChooseRoguelikeRewardStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeRewardLogic _logic;
        private readonly string _option;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public ChooseRoguelikeRewardStateAction(RoguelikeRewardLogic logic, string option)
        {
            _logic = logic;
            _option = option;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid?.Hero != null && RoguelikeRewardLogic.CanChoose(state.FindCharacter(state.Raid.CharacterId), _option)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail($"Reward '{_option}' is not offered.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            _logic.Choose(state.Raid, state.FindCharacter(state.Raid.CharacterId), _option);
        }
    }
}
