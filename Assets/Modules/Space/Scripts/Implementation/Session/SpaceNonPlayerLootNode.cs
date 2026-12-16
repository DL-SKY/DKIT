using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Loot of a non-player wreck. The character supplies the hull and the fit. The profile is the player, read only.
    /// Weapon magazines on the gun entities are not copied.
    /// </summary>
    public sealed class SpaceNonPlayerLootNode : ISpaceLootNode<SpaceNonPlayerCharacterDef>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly SpaceStateManager _state;

        public SpaceNonPlayerLootNode(SpaceDefinitionsManager definitions, SpaceStateManager state)
        {
            _definitions = definitions;
            _state = state;
        }

        public List<SpaceCargoStack> Generate(SpaceNonPlayerCharacterDef nonPlayer)
        {
            if (_definitions == null || _state == null || nonPlayer == null || string.IsNullOrEmpty(nonPlayer.Id))
                return new List<SpaceCargoStack>();

            return new List<SpaceCargoStack>();
        }
    }
}
