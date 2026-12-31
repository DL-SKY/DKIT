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
        private readonly string _characterId;
        private readonly string _itemUid;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public TakeOffRoguelikeItemStateAction(string characterId, string itemUid)
        {
            _characterId = characterId;
            _itemUid = itemUid;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (state.Raid?.CharacterId == _characterId)
                return StateActionValidationResult.Fail($"Character '{_characterId}' is not at home.");

            return state.FindCharacter(_characterId)?.IsEquipped(_itemUid) == true
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail($"Character '{_characterId}' does not wear '{_itemUid}'.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeEquipmentRules.TakeOff(state.FindCharacter(_characterId), _itemUid);
        }
    }
}
