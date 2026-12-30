using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// The hero comes home alive and keeps everything.
    /// </summary>
    public sealed class FinishRoguelikeRaidStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeRaidChoice _choice;

        public override StateChangeSource Source => StateChangeSource.Profile;

        /// <param name="choice">For the statistics. Null when the raid is broken and could not be opened.</param>
        public FinishRoguelikeRaidStateAction(RoguelikeRaidChoice choice)
        {
            _choice = choice;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid == null
                ? StateActionValidationResult.Fail("There is no raid to finish.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeStatisticsLogic.CountChoice(state.Raid, _choice);
            RoguelikeStatisticsLogic.Finish(state, null, _choice == null);
            state.Gold += state.Raid.Gold;
            // The one who has just come home is the first in the main menu.
            RoguelikeCharacterState character = state.FindCharacter(state.Raid.CharacterId);
            if (character != null)
            {
                state.Characters.Remove(character);
                state.Characters.Insert(0, character);
            }

            state.Raid = null;
            state.Candidates = null;
        }
    }
}
