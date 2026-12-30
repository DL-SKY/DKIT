using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Moves a thing from the common inventory to the backpack of a character. Not possible in a raid.
    /// </summary>
    public sealed class TakeRoguelikeItemStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeStashLogic _logic;
        private readonly string _characterId;
        private readonly string _itemUid;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public TakeRoguelikeItemStateAction(RoguelikeStashLogic logic, string characterId, string itemUid)
        {
            _logic = logic;
            _characterId = characterId;
            _itemUid = itemUid;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            RoguelikeCharacterState character = state.FindCharacter(_characterId);
            if (character == null || state.Raid?.CharacterId == _characterId)
                return StateActionValidationResult.Fail($"Character '{_characterId}' is not at home.");

            RoguelikeItemState item = state.Stash.FindItem(_itemUid);
            return item != null && _logic.CanTake(character, item.ItemId)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail($"Item '{_itemUid}' is lost or the backpack is full.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            _logic.Take(state, state.FindCharacter(_characterId), _itemUid);
        }
    }
}
