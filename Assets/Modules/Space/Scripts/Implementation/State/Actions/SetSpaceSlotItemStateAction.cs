using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Writes the consumable inside a fitted module. A count of zero clears it.
    /// </summary>
    public sealed class SetSpaceSlotItemStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _shipId;
        private readonly int _slotIndex;
        private readonly string _itemId;
        private readonly int _count;

        public SetSpaceSlotItemStateAction(SpaceDefinitionsManager definitions, string shipId, int slotIndex, string itemId, int count)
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

            if (_count < 0)
                return StateActionValidationResult.Fail("Slot item count must be zero or greater.", 991);

            if (_count == 0)
                return StateActionValidationResult.Ok;

            if (!SpaceSlotLoad.Accepts(_definitions, slot, _itemId, out var capacity) || _count > capacity)
                return StateActionValidationResult.Fail("Fitted module does not accept this item count.", 990);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            SpaceSlotItemAction.TrySlot(state, _definitions, _shipId, _slotIndex, out var slot, out _);
            SpaceSlotLoad.Write(slot, _itemId, _count);
        }
    }
}
