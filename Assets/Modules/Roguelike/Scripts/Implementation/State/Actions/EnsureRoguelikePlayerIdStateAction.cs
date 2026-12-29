using System;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Gives a new profile its player id. An existing id is kept.
    /// </summary>
    public sealed class EnsureRoguelikePlayerIdStateAction : StateActionBase<RoguelikeProfile>
    {
        public override StateChangeSource Source => StateChangeSource.Profile;

        public override void Execute(RoguelikeProfile state)
        {
            if (string.IsNullOrEmpty(state.PlayerId))
                state.PlayerId = Guid.NewGuid().ToString("N");
        }
    }
}
