using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Property of an item together with its definition.
    /// </summary>
    public readonly struct RoguelikeItemProperty
    {
        public readonly RoguelikePropertyState State;
        public readonly RoguelikePropertyDef Definition;

        public RoguelikeItemProperty(RoguelikePropertyState state, RoguelikePropertyDef definition)
        {
            State = state;
            Definition = definition;
        }
    }
}
