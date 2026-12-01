using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Clears the module at one hull-slot index. Does not check whether the module def still exists.
    /// </summary>
    public sealed class RemoveSpaceModuleStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _shipId;
        private readonly int _slotIndex;

        public RemoveSpaceModuleStateAction(SpaceDefinitionsManager definitions, string shipId, int slotIndex)
        {
            _definitions = definitions;
            _shipId = shipId;
            _slotIndex = slotIndex;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 961);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 965);

            var ship = FindShip(state, _shipId);
            if (ship == null)
                return StateActionValidationResult.Fail("Ship was not found in the hangar.", 962);

            if (!TryGetSlot(ship, _slotIndex, out var slot) || !SpaceProfile.TryDefinedSlot(_definitions, ship, _slotIndex, out _))
                return StateActionValidationResult.Fail("Socket was not found.", 963);

            if (string.IsNullOrEmpty(slot.ModuleId))
                return StateActionValidationResult.Fail("Socket is already empty.", 964);

            if (!SpaceSlotLoad.IsEmpty(slot)
                && (!SpaceSlotLoad.TryCargoItem(_definitions, slot, out var itemType)
                    || SpaceCargo.Room(_definitions, state, ship, itemType, slot.ItemId) < slot.Count))
                return StateActionValidationResult.Fail("Cargo has no room for the module load.", 994);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            var ship = FindShip(state, _shipId);
            TryGetSlot(ship, _slotIndex, out var slot);
            if (!SpaceSlotLoad.IsEmpty(slot))
                SpaceSlotLoad.TryReturnToCargo(state, ship, _definitions, slot, slot.Count);

            slot.ModuleId = null;
            SpaceSlotLoad.Clear(slot);
        }

        private static SpacePlayerShipState FindShip(SpaceProfile state, string shipId)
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

        private static bool TryGetSlot(SpacePlayerShipState ship, int slotIndex, out SpacePlayerShipSlot slot)
        {
            slot = null;
            var slots = ship?.Slots;
            if (slots == null || slotIndex < 0 || slotIndex >= slots.Count)
                return false;

            slot = slots[slotIndex];
            return slot != null;
        }
    }
}
