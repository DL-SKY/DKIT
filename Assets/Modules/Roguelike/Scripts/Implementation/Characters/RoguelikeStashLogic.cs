using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Moves things between the backpack and the common inventory. The changes are only for state-actions, the checks only read.
    /// </summary>
    public sealed class RoguelikeStashLogic
    {
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeBackpackLogic _backpackLogic;

        public int Size => _definitions.Rules.StashSize;

        public RoguelikeStashLogic(RoguelikeDefinitionsManager definitions, RoguelikeBackpackLogic backpackLogic)
        {
            _definitions = definitions;
            _backpackLogic = backpackLogic;
        }

        /// <summary>At least one piece fits into the common inventory.</summary>
        public bool CanStore(RoguelikeProfile profile, string itemId)
        {
            return profile.Stash.Items.Count < Size || HasStackFor(profile.Stash.Items, itemId);
        }

        /// <summary>At least one piece fits into the backpack.</summary>
        public bool CanTake(RoguelikeCharacterState character, string itemId)
        {
            return _backpackLogic.CanTake(character, itemId);
        }

        /// <summary>A worn cursed thing cannot be taken away from its owner.</summary>
        public bool IsHeld(RoguelikeCharacterState character, string itemUid)
        {
            return character.IsEquipped(itemUid) && RoguelikeItemProperties.IsCursed(character.FindItem(itemUid), _definitions);
        }

        /// <summary>At least one unequipped thing can go to the common inventory.</summary>
        public bool CanStoreUnequipped(RoguelikeProfile profile, RoguelikeCharacterState character)
        {
            return character.Items.Any(item => !character.IsEquipped(item.Uid) && CanStore(profile, item.ItemId));
        }

        /// <summary>Moves unequipped things in backpack order. What does not fit stays with the character.</summary>
        public void StoreUnequipped(RoguelikeProfile profile, RoguelikeCharacterState character)
        {
            foreach (string uid in character.Items.Where(item => !character.IsEquipped(item.Uid)).Select(item => item.Uid).ToList())
            {
                RoguelikeItemState item = character.FindItem(uid);
                if (item != null && CanStore(profile, item.ItemId))
                    Store(profile, character, uid);
            }
        }

        /// <summary>Everything the character has fits into the common inventory. Worn cursed things do not count: they leave with their owner.</summary>
        public bool CanStoreAll(RoguelikeProfile profile, RoguelikeCharacterState character)
        {
            List<RoguelikeItemState> stash = profile.Stash.Items.Select(Copy).ToList();
            return character.Items.Where(item => !IsHeld(character, item.Uid)).All(item =>
            {
                RoguelikeItemState rest = Copy(item);
                Add(stash, rest);
                return rest.Count == 0;
            });
        }

        /// <summary>Also takes it off. What does not fit stays with the character.</summary>
        public void Store(RoguelikeProfile profile, RoguelikeCharacterState character, string itemUid)
        {
            RoguelikeItemState item = character.FindItem(itemUid);
            RoguelikeItemState moved = Copy(item);
            Add(profile.Stash.Items, moved);
            item.Count = moved.Count;
            if (item.Count > 0)
                return;

            RoguelikeEquipmentRules.TakeOff(character, itemUid);
            character.Items.Remove(item);
        }

        /// <summary>Puts a thing into the backpack. What does not fit stays in the common inventory.</summary>
        public void Take(RoguelikeProfile profile, RoguelikeCharacterState character, string itemUid)
        {
            RoguelikeItemState item = profile.Stash.FindItem(itemUid);
            _backpackLogic.Take(character, item);
            if (item.Count == 0)
                profile.Stash.Items.Remove(item);
        }

        private bool HasStackFor(IEnumerable<RoguelikeItemState> items, string itemId)
        {
            int size = _backpackLogic.GetStackSize(itemId);
            return items.Any(item => item.ItemId == itemId && item.Count < size);
        }

        // The given thing keeps what has not fitted.
        private void Add(List<RoguelikeItemState> stash, RoguelikeItemState item)
        {
            int size = _backpackLogic.GetStackSize(item.ItemId);
            foreach (RoguelikeItemState stack in stash.Where(stack => stack.ItemId == item.ItemId && stack.Count < size))
            {
                int count = Math.Min(item.Count, size - stack.Count);
                stack.Count += count;
                item.Count -= count;
            }

            if (item.Count == 0 || stash.Count >= Size)
                return;

            stash.Add(Copy(item));
            item.Count = 0;
        }

        private static RoguelikeItemState Copy(RoguelikeItemState item)
        {
            return item.Copy(item.Uid, item.Count);
        }
    }
}
