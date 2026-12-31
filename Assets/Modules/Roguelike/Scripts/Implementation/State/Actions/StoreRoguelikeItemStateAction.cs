using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Moves a thing of a character to the common inventory. Not possible in a raid.
    /// </summary>
    public sealed class StoreRoguelikeItemStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeStashLogic _logic;
        private readonly string _characterId;
        private readonly string _itemUid;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public StoreRoguelikeItemStateAction(RoguelikeStashLogic logic, string characterId, string itemUid)
        {
            _logic = logic;
            _characterId = characterId;
            _itemUid = itemUid;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            RoguelikeItemState item = state.FindCharacter(_characterId)?.FindItem(_itemUid);
            if (item == null || state.Raid?.CharacterId == _characterId)
                return StateActionValidationResult.Fail($"Item '{_itemUid}' does not belong to a character at home.");

            if (_logic.IsHeld(state.FindCharacter(_characterId), _itemUid))
                return StateActionValidationResult.Fail($"Item '{_itemUid}' is cursed and cannot be taken off.");

            return _logic.CanStore(state, item.ItemId)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail("The common inventory is full.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            _logic.Store(state, state.FindCharacter(_characterId), _itemUid);
        }
    }
}
