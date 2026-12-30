using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Finds what a character holds. The side comes from the slot, not from the kind of the item.
    /// </summary>
    public static class RoguelikeHeldItems
    {
        /// <summary>A two-handed item is listed once, in the first of its slots.</summary>
        public static List<RoguelikeHeldItem> Find(RoguelikeCharacterState character, RoguelikeDefinitionsManager definitions)
        {
            List<RoguelikeHeldItem> result = new List<RoguelikeHeldItem>();
            HashSet<string> foundUids = new HashSet<string>();
            foreach (RoguelikeSlotDef slot in definitions.Races[character.RaceId].Slots)
            {
                if (slot == null || slot.Type != RoguelikeSlotType.Hand)
                    continue;

                RoguelikeItemState item = character.FindEquipped(slot.Id);
                if (item != null
                    && foundUids.Add(item.Uid)
                    && definitions.Items.TryGetValue(item.ItemId, out RoguelikeItemDef definition))
                    result.Add(new RoguelikeHeldItem(slot.Side, definition, item.Uid));
            }

            return result;
        }
    }
}
