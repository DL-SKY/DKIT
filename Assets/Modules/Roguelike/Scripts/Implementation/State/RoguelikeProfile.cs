using Modules.State.Scripts.Interfaces;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    public sealed class RoguelikeProfile : IStateData
    {
        public string PlayerId;

        /// <summary>Null when no raid is in progress.</summary>
        public RoguelikeRaidState Raid;
    }
}
