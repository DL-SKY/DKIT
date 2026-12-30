using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Puts a new raid with its first level into the profile. A raid in progress is replaced only on request.
    /// </summary>
    public sealed class StartRoguelikeRaidStateAction : StateActionBase<RoguelikeProfile>
    {
        private const int FIRST_DEPTH = 1;

        private readonly RoguelikeLevelState _level;
        private readonly bool _canReplace;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public StartRoguelikeRaidStateAction(RoguelikeLevelState level, bool canReplace = false)
        {
            _level = level;
            _canReplace = canReplace;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (state.Raid != null && !_canReplace)
                return StateActionValidationResult.Fail("A raid is already in progress.");

            if (!RoguelikeLevelStateMapper.IsUsable(_level))
                return StateActionValidationResult.Fail("The level of the new raid is not usable.");

            return StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Raid = new RoguelikeRaidState
            {
                Depth = FIRST_DEPTH,
                Level = _level,
                Hero = RoguelikeHeroRules.CreateAtEntrance(RoguelikeLevelStateMapper.ToLevel(_level)),
            };
        }
    }
}
