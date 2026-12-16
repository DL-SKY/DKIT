using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Loot of the player's own wreck. Reads the active hangar ship and does not write the profile.
    /// </summary>
    public sealed class SpacePlayerLootNode : ISpaceLootNode<SpacePlayerShipState>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly SpaceStateManager _state;

        public SpacePlayerLootNode(SpaceDefinitionsManager definitions, SpaceStateManager state)
        {
            _definitions = definitions;
            _state = state;
        }

        public List<SpaceCargoStack> Generate(SpacePlayerShipState ship)
        {
            if (_definitions == null || _state == null || ship == null)
                return new List<SpaceCargoStack>();

            return new List<SpaceCargoStack>();
        }
    }
}
