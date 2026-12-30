using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Removes the raid without any result. Used only by cheats.
    /// </summary>
    public sealed class DropRoguelikeRaidStateAction : StateActionBase<RoguelikeProfile>
    {
        public override StateChangeSource Source => StateChangeSource.Profile;

        public override void Execute(RoguelikeProfile state)
        {
            state.Raid = null;
        }
    }
}
