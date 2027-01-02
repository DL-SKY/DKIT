using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Changes worn items out of a raid. In a raid it takes a turn, see <see cref="Raid.RoguelikeHeroCommand.Equip"/>.
    /// </summary>
    public sealed class RoguelikeEquipmentLogic
    {
        // Gold does not take a curse off for now. Holy water does.
        private const bool IS_CURSE_REMOVED_FOR_GOLD = false;

        private readonly RoguelikeEquipmentRules _rules;
        private readonly RoguelikeStateManager _stateManager;

        public RoguelikeEquipmentLogic(RoguelikeEquipmentRules rules, RoguelikeStateManager stateManager)
        {
            _rules = rules;
            _stateManager = stateManager;
        }

        /// <summary>False when the slot does not fit the item. Items from the taken slots go to the backpack.</summary>
        /// <param name="slotId">Null to choose the slot by itself.</param>
        public bool TryEquip(string characterId, string itemUid, string slotId = null)
        {
            List<string> slotIds = _rules.FindSlots(_stateManager.State?.FindCharacter(characterId), itemUid, slotId);
            return slotIds != null && _stateManager.EquipItem(_rules, characterId, itemUid, slotIds);
        }

        /// <summary>The player has enough gold to free the worn item from its curse. False while gold does not take a curse off.</summary>
        public bool CanRemoveCurse(string characterId, string itemUid)
        {
            RoguelikeCharacterState character = _stateManager.State?.FindCharacter(characterId);
            return IS_CURSE_REMOVED_FOR_GOLD
                && character != null
                && _rules.IsHeld(character, itemUid)
                && _stateManager.State.Gold >= _rules.CurseRemovalPrice;
        }

        /// <summary>Takes the gold. The item stays on, and now it can be taken off.</summary>
        public bool TryRemoveCurse(string characterId, string itemUid)
        {
            return CanRemoveCurse(characterId, itemUid) && _stateManager.RemoveCurse(_rules, characterId, itemUid);
        }

        public bool TryTakeOff(string characterId, string itemUid)
        {
            return _rules.CanTakeOff(_stateManager.State?.FindCharacter(characterId), itemUid)
                && _stateManager.TakeOffItem(_rules, characterId, itemUid);
        }
    }
}
