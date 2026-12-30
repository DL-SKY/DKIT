using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Sends a character to a new raid with its first level. A raid in progress is replaced only on request.
    /// </summary>
    public sealed class StartRoguelikeRaidStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeRaidState _raid;
        private readonly bool _canReplace;

        public override StateChangeSource Source => StateChangeSource.Profile;

        /// <param name="raid">Ready to play: with the character, the level, the enemies and the living hero.</param>
        public StartRoguelikeRaidStateAction(RoguelikeRaidState raid, bool canReplace = false)
        {
            _raid = raid;
            _canReplace = canReplace;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (state.Raid != null && !_canReplace)
                return StateActionValidationResult.Fail("A raid is already in progress.");

            if (state.FindCharacter(_raid.CharacterId) == null)
                return StateActionValidationResult.Fail($"Character '{_raid.CharacterId}' was not found.");

            if (_raid.Hero == null || _raid.Hero.Health <= 0)
                return StateActionValidationResult.Fail("The hero must be alive.");

            if (_raid.Enemies == null)
                return StateActionValidationResult.Fail("The new raid has no list of enemies.");

            return RoguelikeLevelStateMapper.IsUsable(_raid.Level)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail("The level of the new raid is not usable.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Raid = _raid;
            RoguelikeStatisticsLogic.Start(state);
        }
    }
}
