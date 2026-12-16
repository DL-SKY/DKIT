using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// One loot generator for a sector visit. The three nodes are created with it and reused for every wreck.
    /// Each node returns an empty list until drop rules exist. The profile is read only.
    /// </summary>
    public sealed class SpaceLootGenerator
    {
        private readonly ISpaceLootNode<SpacePlayerShipState> _player;
        private readonly ISpaceLootNode<SpaceNonPlayerCharacterDef> _nonPlayer;
        private readonly ISpaceLootNode<SpaceObjectDef> _default;

        public SpaceLootGenerator(SpaceDefinitionsManager definitions, SpaceStateManager state)
        {
            _player = new SpacePlayerLootNode(definitions, state);
            _nonPlayer = new SpaceNonPlayerLootNode(definitions, state);
            _default = new SpaceDefaultLootNode(definitions, state);
        }

        public List<SpaceCargoStack> GenerateForPlayer(SpacePlayerShipState ship)
        {
            return _player.Generate(ship);
        }

        public List<SpaceCargoStack> GenerateForNonPlayer(SpaceNonPlayerCharacterDef nonPlayer)
        {
            return _nonPlayer.Generate(nonPlayer);
        }

        public List<SpaceCargoStack> GenerateDefault(SpaceObjectDef body)
        {
            return _default.Generate(body);
        }
    }
}
