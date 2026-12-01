using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Adds copies of one consumable into a fitted module. The slot must be empty or already hold that same id.
    /// </summary>
    public sealed class PutSpaceSlotItemStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _shipId;
        private readonly int _slotIndex;
        private readonly string _itemId;
        private readonly int _count;

        public PutSpaceSlotItemStateAction(SpaceDefinitionsManager definitions, string shipId, int slotIndex, string itemId, int count)
        {
            _definitions = definitions;
            _shipId = shipId;
            _slotIndex = slotIndex;
            _itemId = itemId;
            _count = count;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (!SpaceSlotItemAction.TrySlot(state, _definitions, _shipId, _slotIndex, out var slot, out var error))
                return error;

            if (_count <= 0)
                return StateActionValidationResult.Fail("Slot item count must be greater than zero.", 991);

            if (!SpaceSlotLoad.Accepts(_definitions, slot, _itemId, out var capacity))
                return StateActionValidationResult.Fail("Fitted module does not accept this item.", 990);

            var current = SpaceSlotLoad.IsEmpty(slot) ? 0 : slot.Count;
            if (!SpaceSlotLoad.IsEmpty(slot) && slot.ItemId != _itemId)
                return StateActionValidationResult.Fail("Fitted module already holds another item.", 992);

            if (current > capacity - _count)
                return StateActionValidationResult.Fail("Fitted module cannot hold that many.", 991);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            SpaceSlotItemAction.TrySlot(state, _definitions, _shipId, _slotIndex, out var slot, out _);
            var current = SpaceSlotLoad.IsEmpty(slot) ? 0 : slot.Count;
            SpaceSlotLoad.Write(slot, _itemId, current + _count);
        }
    }
}
