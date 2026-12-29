using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Removes the raid without any result. Used by cheats: the game has no way out of a raid yet.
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
