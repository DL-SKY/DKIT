using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Returns the raid that was in the profile before a new one, when the new one could not be saved.
    /// </summary>
    public sealed class RestoreRoguelikeRaidStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeRaidState _raid;
        private readonly double? _secondsToNextRaid;

        public override StateChangeSource Source => StateChangeSource.Profile;

        /// <param name="raid">Null when there was no raid.</param>
        /// <param name="secondsToNextRaid">What the last report had before the new raid.</param>
        public RestoreRoguelikeRaidStateAction(RoguelikeRaidState raid, double? secondsToNextRaid)
        {
            _raid = raid;
            _secondsToNextRaid = secondsToNextRaid;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Raid = _raid;
            if (state.Reports.Count > 0)
                state.Reports[state.Reports.Count - 1].SecondsToNextRaid = _secondsToNextRaid;
        }
    }
}
