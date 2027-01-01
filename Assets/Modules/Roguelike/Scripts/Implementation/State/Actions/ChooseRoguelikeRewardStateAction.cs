using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// The player takes one of the offered rewards for a new level, in a raid or at home.
    /// </summary>
    public sealed class ChooseRoguelikeRewardStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeRewardLogic _logic;
        private readonly string _characterId;
        private readonly string _option;
        private readonly int _homeSeed;

        public override StateChangeSource Source => StateChangeSource.Profile;

        /// <param name="homeSeed">Not used for the character of the raid: the raid has its own random state.</param>
        public ChooseRoguelikeRewardStateAction(RoguelikeRewardLogic logic, string characterId, string option, int homeSeed)
        {
            _logic = logic;
            _characterId = characterId;
            _option = option;
            _homeSeed = homeSeed;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (IsInRaid(state) && state.Raid.Hero == null)
                return StateActionValidationResult.Fail("The hero is not placed yet.");

            return RoguelikeRewardLogic.CanChoose(state.FindCharacter(_characterId), _option)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail($"Reward '{_option}' is not offered.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeCharacterState character = state.FindCharacter(_characterId);
            if (!IsInRaid(state))
            {
                _logic.Choose(null, character, _option, new RoguelikeRandom(_homeSeed));
                return;
            }

            RoguelikeRandom random = RoguelikeRandom.FromState(state.Raid.RandomState);
            _logic.Choose(state.Raid, character, _option, random);
            state.Raid.RandomState = random.State;
        }

        private bool IsInRaid(RoguelikeProfile state)
        {
            return state.Raid?.CharacterId == _characterId;
        }
    }
}
