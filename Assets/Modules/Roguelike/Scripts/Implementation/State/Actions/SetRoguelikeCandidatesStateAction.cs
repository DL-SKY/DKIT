using System.Collections.Generic;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Replaces the candidates of the main menu.
    /// </summary>
    public sealed class SetRoguelikeCandidatesStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly List<RoguelikeCharacterState> _candidates;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public SetRoguelikeCandidatesStateAction(List<RoguelikeCharacterState> candidates)
        {
            _candidates = candidates;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Candidates = _candidates;
        }
    }
}
