using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Sets how many of the current consumable a fitted module holds. Zero removes it.
    /// </summary>
    public sealed class SetSpaceSlotItemCountStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _shipId;
        private readonly int _slotIndex;
        private readonly int _count;

        public SetSpaceSlotItemCountStateAction(SpaceDefinitionsManager definitions, string shipId, int slotIndex, int count)
        {
            _definitions = definitions;
            _shipId = shipId;
            _slotIndex = slotIndex;
            _count = count;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (!SpaceSlotItemAction.TrySlot(state, _definitions, _shipId, _slotIndex, out var slot, out var error))
                return error;

            if (_count < 0)
                return StateActionValidationResult.Fail("Slot item count must be zero or greater.", 991);

            if (SpaceSlotLoad.IsEmpty(slot))
                return StateActionValidationResult.Fail("Fitted module holds nothing.", 993);

            if (_count == 0)
                return StateActionValidationResult.Ok;

            if (!SpaceSlotLoad.Accepts(_definitions, slot, slot.ItemId, out var capacity) || _count > capacity)
                return StateActionValidationResult.Fail("Fitted module cannot hold that many.", 991);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            SpaceSlotItemAction.TrySlot(state, _definitions, _shipId, _slotIndex, out var slot, out _);
            SpaceSlotLoad.Write(slot, slot.ItemId, _count);
        }
    }
}
