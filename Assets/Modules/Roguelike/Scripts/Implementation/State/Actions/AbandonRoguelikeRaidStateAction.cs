using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// The hero is left in the dungeon. The character, its things and the gold of the raid are lost.
    /// </summary>
    public sealed class AbandonRoguelikeRaidStateAction : StateActionBase<RoguelikeProfile>
    {
        /// <summary>Written to the report instead of an enemy: nobody has killed the hero.</summary>
        public const string KILLED_BY = "Abandoned";

        public override StateChangeSource Source => StateChangeSource.Profile;

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid == null
                ? StateActionValidationResult.Fail("There is no raid to abandon.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeStatisticsLogic.Finish(state, KILLED_BY);
            RoguelikeCharacterState character = state.FindCharacter(state.Raid.CharacterId);
            if (character != null)
                state.Characters.Remove(character);

            state.Raid = null;
            state.Candidates = null;
        }
    }
}
