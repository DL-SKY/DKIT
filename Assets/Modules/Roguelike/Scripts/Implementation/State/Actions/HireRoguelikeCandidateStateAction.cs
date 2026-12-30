using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// A candidate becomes a character of the player.
    /// </summary>
    public sealed class HireRoguelikeCandidateStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly string _candidateId;
        private readonly int _maxCharacters;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public HireRoguelikeCandidateStateAction(string candidateId, int maxCharacters)
        {
            _candidateId = candidateId;
            _maxCharacters = maxCharacters;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (state.Characters.Count >= _maxCharacters)
                return StateActionValidationResult.Fail("There is no place for one more character.");

            return state.FindCandidate(_candidateId) == null
                ? StateActionValidationResult.Fail($"Candidate '{_candidateId}' was not found.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeCharacterState candidate = state.FindCandidate(_candidateId);
            state.Candidates.Remove(candidate);
            state.Characters.Add(candidate);
        }
    }
}
