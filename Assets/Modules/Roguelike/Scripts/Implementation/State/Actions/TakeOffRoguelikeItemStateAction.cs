using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Moves a worn item of a character to the backpack. The free cell is checked by the rules before it.
    /// In a raid it takes a turn, so this action is not possible.
    /// </summary>
    public sealed class TakeOffRoguelikeItemStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeEquipmentRules _rules;
        private readonly string _characterId;
        private readonly string _itemUid;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public TakeOffRoguelikeItemStateAction(RoguelikeEquipmentRules rules, string characterId, string itemUid)
        {
            _rules = rules;
            _characterId = characterId;
            _itemUid = itemUid;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (state.Raid?.CharacterId == _characterId)
                return StateActionValidationResult.Fail($"Character '{_characterId}' is not at home.");

            RoguelikeCharacterState character = state.FindCharacter(_characterId);
            if (character == null || !character.IsEquipped(_itemUid))
                return StateActionValidationResult.Fail($"Character '{_characterId}' does not wear '{_itemUid}'.");

            return _rules.IsHeld(character, _itemUid)
                ? StateActionValidationResult.Fail($"Item '{_itemUid}' is cursed and cannot be taken off.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeEquipmentRules.TakeOff(state.FindCharacter(_characterId), _itemUid);
        }
    }
}
