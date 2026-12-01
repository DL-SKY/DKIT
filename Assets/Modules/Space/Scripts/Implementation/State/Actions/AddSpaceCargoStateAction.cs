using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Adds a stack into the ship cargo. Fills an existing cell of the same item up to <c>MaxStack</c>, then opens a new cell.
    /// A full hold accepts nothing.
    /// </summary>
    public sealed class AddSpaceCargoStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _shipId;
        private readonly SpaceCargoItemType _itemType;
        private readonly string _defId;
        private readonly int _count;

        public int Accepted;

        public AddSpaceCargoStateAction(SpaceDefinitionsManager definitions, string shipId, SpaceCargoItemType itemType, string defId, int count)
        {
            _definitions = definitions;
            _shipId = shipId;
            _itemType = itemType;
            _defId = defId;
            _count = count;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 971);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 972);

            var ship = Find(state, _shipId);
            if (ship == null)
                return StateActionValidationResult.Fail("Ship was not found in the hangar.", 973);

            if (_count <= 0)
                return StateActionValidationResult.Fail("Cargo count must be greater than zero.", 974);

            if (!SpaceCargo.Exists(_definitions, _itemType, _defId))
                return StateActionValidationResult.Fail("Cargo def was not found.", 975);

            if (SpaceCargo.Room(_definitions, state, ship, _itemType, _defId) <= 0)
                return StateActionValidationResult.Fail("Cargo has no free cell for this stack.", 976);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            var ship = Find(state, _shipId);
            SpaceCargo.TryAdd(ship, state, _definitions, _itemType, _defId, _count, out Accepted);
        }

        private static SpacePlayerShipState Find(SpaceProfile state, string shipId)
        {
            var ships = state?.Ships;
            if (ships == null || string.IsNullOrEmpty(shipId))
                return null;

            for (var i = 0; i < ships.Count; i++)
            {
                var ship = ships[i];
                if (ship != null && ship.Id == shipId)
                    return ship;
            }

            return null;
        }
    }
}
