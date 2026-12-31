using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Moves an item of a character to the given slots. Items from these slots go to the backpack.
    /// Whether the slots fit the item is checked by the rules before it. In a raid it takes a turn, so this action is not possible.
    /// </summary>
    public sealed class EquipRoguelikeItemStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeEquipmentRules _rules;
        private readonly string _characterId;
        private readonly string _itemUid;
        private readonly IReadOnlyList<string> _slotIds;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public EquipRoguelikeItemStateAction(
            RoguelikeEquipmentRules rules, string characterId, string itemUid, IReadOnlyList<string> slotIds)
        {
            _rules = rules;
            _characterId = characterId;
            _itemUid = itemUid;
            _slotIds = slotIds;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (state.Raid?.CharacterId == _characterId)
                return StateActionValidationResult.Fail($"Character '{_characterId}' is not at home.");

            if (state.FindCharacter(_characterId)?.FindItem(_itemUid) == null)
                return StateActionValidationResult.Fail($"Character '{_characterId}' has no item '{_itemUid}'.");

            if (_slotIds == null || _slotIds.Count == 0)
                return StateActionValidationResult.Fail("There are no slots for the item.");

            return _rules.CanReplace(state.FindCharacter(_characterId), _itemUid, _slotIds)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail("A cursed item cannot be replaced.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            _rules.Put(state.FindCharacter(_characterId), _itemUid, _slotIds);
        }
    }
}
