using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    public sealed class RoguelikeStatusState
    {
        /// <summary>Id of a <see cref="RoguelikeStatusDef"/>.</summary>
        public string StatusId;

        public int TurnsLeft;

        /// <summary>It was put on in this turn and starts to work from the next one.</summary>
        public bool IsNew;
    }
}
