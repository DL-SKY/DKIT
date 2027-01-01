using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Remembers that the raid quest briefing has been shown. A restart must not open it again.
    /// </summary>
    public sealed class ShowRoguelikeQuestBriefingStateAction : StateActionBase<RoguelikeProfile>
    {
        public override StateChangeSource Source => StateChangeSource.Profile;

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid != null
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail("There is no raid.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Raid.IsQuestBriefingShown = true;
        }
    }
}
