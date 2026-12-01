using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Removes whatever consumable a fitted module holds.
    /// </summary>
    public sealed class ClearSpaceSlotItemStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _shipId;
        private readonly int _slotIndex;

        public ClearSpaceSlotItemStateAction(SpaceDefinitionsManager definitions, string shipId, int slotIndex)
        {
            _definitions = definitions;
            _shipId = shipId;
            _slotIndex = slotIndex;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (!SpaceSlotItemAction.TrySlot(state, _definitions, _shipId, _slotIndex, out var slot, out var error))
                return error;

            if (SpaceSlotLoad.IsEmpty(slot))
                return StateActionValidationResult.Fail("Fitted module holds nothing.", 993);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            SpaceSlotItemAction.TrySlot(state, _definitions, _shipId, _slotIndex, out var slot, out _);
            SpaceSlotLoad.Clear(slot);
        }
    }
}
