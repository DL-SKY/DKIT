using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Pays with the gold of the player for the end of the curse of one worn item. Not possible in a raid.
    /// Gold does not take a curse off for now: <see cref="Validate"/> always refuses.
    /// </summary>
    public sealed class RemoveRoguelikeCurseStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeEquipmentRules _rules;
        private readonly string _characterId;
        private readonly string _itemUid;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public RemoveRoguelikeCurseStateAction(RoguelikeEquipmentRules rules, string characterId, string itemUid)
        {
            _rules = rules;
            _characterId = characterId;
            _itemUid = itemUid;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            RoguelikeCharacterState character = state.FindCharacter(_characterId);
            if (character == null || state.Raid?.CharacterId == _characterId)
                return StateActionValidationResult.Fail($"Character '{_characterId}' is not at home.");

            if (!_rules.IsHeld(character, _itemUid))
                return StateActionValidationResult.Fail($"Item '{_itemUid}' is not worn or is not cursed.");

            if (state.Gold < _rules.CurseRemovalPrice)
                return StateActionValidationResult.Fail("There is not enough gold.");

            return StateActionValidationResult.Fail("A curse is not removed for gold.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Gold -= _rules.CurseRemovalPrice;
            _rules.RemoveCurse(state.FindCharacter(_characterId), _itemUid);
        }
    }
}
