using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Shared lookup for slot-content actions. The fitted module must already be present.
    /// </summary>
    internal static class SpaceSlotItemAction
    {
        public static bool TrySlot(
            SpaceProfile state,
            SpaceDefinitionsManager definitions,
            string shipId,
            int slotIndex,
            out SpacePlayerShipSlot slot,
            out StateActionValidationResult error)
        {
            slot = null;
            if (state == null)
            {
                error = StateActionValidationResult.Fail("Space profile is not loaded.", 985);
                return false;
            }

            if (definitions == null)
            {
                error = StateActionValidationResult.Fail("Space definitions are not loaded.", 986);
                return false;
            }

            var ship = FindShip(state, shipId);
            if (ship == null)
            {
                error = StateActionValidationResult.Fail("Ship was not found in the hangar.", 987);
                return false;
            }

            if (!TryGetSlot(ship, slotIndex, out slot) || !SpaceProfile.TryDefinedSlot(definitions, ship, slotIndex, out _))
            {
                error = StateActionValidationResult.Fail("Socket was not found.", 988);
                return false;
            }

            if (string.IsNullOrEmpty(slot.ModuleId))
            {
                error = StateActionValidationResult.Fail("Socket has no fitted module.", 989);
                return false;
            }

            error = StateActionValidationResult.Ok;
            return true;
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
