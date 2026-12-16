using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Loot of a body that is neither the player ship nor a non-player character. A container uses this node.
    /// </summary>
    public sealed class SpaceDefaultLootNode : ISpaceLootNode<SpaceObjectDef>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly SpaceStateManager _state;

        public SpaceDefaultLootNode(SpaceDefinitionsManager definitions, SpaceStateManager state)
        {
            _definitions = definitions;
            _state = state;
        }

        public List<SpaceCargoStack> Generate(SpaceObjectDef body)
        {
            if (_definitions == null || _state == null || body == null)
                return new List<SpaceCargoStack>();

            return new List<SpaceCargoStack>();
        }
    }
}
