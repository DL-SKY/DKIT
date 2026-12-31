using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Where an item may be worn. The checks only read the character, <see cref="Put"/> and <see cref="TakeOff"/> are for state-actions.
    /// </summary>
    public sealed class RoguelikeEquipmentRules
    {
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeCharacterCalculator _calculator;

        public RoguelikeEquipmentRules(RoguelikeDefinitionsManager definitions, RoguelikeCharacterCalculator calculator)
        {
            _definitions = definitions;
            _calculator = calculator;
        }

        /// <summary>Slots for the item. Null when it is not worn, is not for this character or the backpack has no place for what it replaces.</summary>
        /// <param name="slotId">Null to choose by itself: a second weapon goes to a free slot, other things replace the same type, then free slots, then the first one.</param>
        public List<string> FindSlots(RoguelikeCharacterState character, string itemUid, string slotId = null)
        {
            RoguelikeItemState item = character?.FindItem(itemUid);
            if (item?.ItemId == null
                || character.RaceId == null
                || !_definitions.Races.TryGetValue(character.RaceId, out RoguelikeRaceDef race)
                || !_definitions.Items.TryGetValue(item.ItemId, out RoguelikeItemDef definition)
                || definition.SlotCount < 1
                || !definition.IsFor(character.ClassId, character.RaceId))
                return null;

            List<string> slotIds = slotId == null ? ChooseSlots(character, race, definition) : SelectSlots(race, definition, slotId);
            return slotIds != null && HasPlaceForReplaced(character, itemUid, slotIds) ? slotIds : null;
        }

        /// <summary>The class and the race may wear or drink the thing. An unknown one is for nobody.</summary>
        public bool IsFor(RoguelikeCharacterState character, string itemId)
        {
            return character != null
                && itemId != null
                && _definitions.Items.TryGetValue(itemId, out RoguelikeItemDef definition)
                && definition.IsFor(character.ClassId, character.RaceId);
        }

        /// <summary>The race has enough slots for the thing. If it is also for this character, only a full backpack can stop the player from putting it on.</summary>
        public bool HasSlotsFor(RoguelikeCharacterState character, string itemId)
        {
            return character?.RaceId != null
                && itemId != null
                && _definitions.Races.TryGetValue(character.RaceId, out RoguelikeRaceDef race)
                && _definitions.Items.TryGetValue(itemId, out RoguelikeItemDef definition)
                && FindFitting(race, definition).Count >= definition.SlotCount;
        }

        /// <summary>A free cell of the backpack is needed.</summary>
        public bool CanTakeOff(RoguelikeCharacterState character, string itemUid)
        {
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            return stats != null && character.IsEquipped(itemUid) && stats.BackpackUsed < stats.BackpackSize;
        }

        /// <summary>Items from the slots go to the backpack.</summary>
        public static void Put(RoguelikeCharacterState character, string itemUid, IReadOnlyList<string> slotIds)
        {
            // An item is taken off as a whole, even when only one of its slots is needed.
            HashSet<string> removed = FindReplaced(character, slotIds);
            removed.Add(itemUid);
            foreach (string uid in removed)
                TakeOff(character, uid);

            foreach (string slotId in slotIds)
                character.Equipment[slotId] = itemUid;
        }

        /// <summary>
        /// Worn items that may not be worn any more: the race has lost the slot, or the item is not for this character now.
        /// An item without a definition is not touched.
        /// </summary>
        public List<string> FindLost(RoguelikeCharacterState character)
        {
            return character.RaceId == null || !_definitions.Races.TryGetValue(character.RaceId, out RoguelikeRaceDef race)
                ? new List<string>()
                : character.Equipment.Where(pair => !race.Slots.Exists(slot => slot?.Id == pair.Key) || IsForbidden(character, pair.Value)).Select(pair => pair.Value).Distinct().ToList();
        }

        /// <summary>Worn items that take another number of slots now than when they were put on.</summary>
        public List<string> FindMisplaced(RoguelikeCharacterState character)
        {
            return character.Equipment.Values
                .GroupBy(itemUid => itemUid)
                .Where(slots => FindDefinition(character, slots.Key)?.SlotCount > 0 && FindDefinition(character, slots.Key).SlotCount != slots.Count())
                .Select(slots => slots.Key)
                .ToList();
        }

        /// <summary>The item stays on when all the slots it needs are free, or goes to the backpack.</summary>
        public void PutAgain(RoguelikeCharacterState character, string itemUid)
        {
            RoguelikeItemDef definition = FindDefinition(character, itemUid);
            string slotId = character.Equipment.First(pair => pair.Value == itemUid).Key;
            TakeOff(character, itemUid);
            if (definition == null || character.RaceId == null || !_definitions.Races.TryGetValue(character.RaceId, out RoguelikeRaceDef race))
                return;

            List<string> slotIds = SelectSlots(race, definition, slotId);
            if (slotIds != null && !slotIds.Exists(character.Equipment.ContainsKey))
                Put(character, itemUid, slotIds);
        }

        public static void TakeOff(RoguelikeCharacterState character, string itemUid)
        {
            foreach (string slotId in character.Equipment.Keys.Where(slotId => character.Equipment[slotId] == itemUid).ToList())
                character.Equipment.Remove(slotId);
        }

        /// <summary>
        /// The chosen slot and, for an item that needs more of them, the next fitting ones. Null when it does not fit.
        /// </summary>
        public static List<string> SelectSlots(RoguelikeRaceDef race, RoguelikeItemDef item, string slotId)
        {
            List<string> fitting = FindFitting(race, item);
            int first = fitting.IndexOf(slotId);
            if (first < 0 || fitting.Count < item.SlotCount)
                return null;

            List<string> selected = new List<string>();
            for (int i = 0; i < item.SlotCount; i++)
                selected.Add(fitting[(first + i) % fitting.Count]);

            return selected;
        }

        private bool IsForbidden(RoguelikeCharacterState character, string itemUid)
        {
            RoguelikeItemDef definition = FindDefinition(character, itemUid);
            return definition != null && !definition.IsFor(character.ClassId, character.RaceId);
        }

        // Null when the item or its definition is lost.
        private RoguelikeItemDef FindDefinition(RoguelikeCharacterState character, string itemUid)
        {
            string itemId = character.FindItem(itemUid)?.ItemId;
            return itemId != null && _definitions.Items.TryGetValue(itemId, out RoguelikeItemDef definition) ? definition : null;
        }

        private List<string> ChooseSlots(RoguelikeCharacterState character, RoguelikeRaceDef race, RoguelikeItemDef item)
        {
            List<string> free = race.FindFreeSlots(item, character.Equipment.Keys);
            // A second weapon has its own button, so it takes a free slot. A second shield would only add up the armor.
            string sameType = FindFitting(race, item).Find(slotId => FindWornType(character, slotId) == item.Type);
            if (sameType != null && (item.Type != RoguelikeItemType.Weapon || free == null))
                return SelectSlots(race, item, sameType);

            return free ?? SelectSlots(race, item, FindFitting(race, item).FirstOrDefault());
        }

        private RoguelikeItemType FindWornType(RoguelikeCharacterState character, string slotId)
        {
            string itemId = character.FindEquipped(slotId)?.ItemId;
            return itemId != null && _definitions.Items.TryGetValue(itemId, out RoguelikeItemDef definition) ? definition.Type : RoguelikeItemType.None;
        }

        private bool HasPlaceForReplaced(RoguelikeCharacterState character, string itemUid, List<string> slotIds)
        {
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            if (stats == null)
                return false;

            HashSet<string> replaced = FindReplaced(character, slotIds);
            replaced.Remove(itemUid);
            int used = stats.BackpackUsed + replaced.Count - (character.IsEquipped(itemUid) ? 0 : 1);
            // An overfull backpack still lets the player change things one for one.
            return used <= stats.BackpackSize || used <= stats.BackpackUsed;
        }

        private static HashSet<string> FindReplaced(RoguelikeCharacterState character, IEnumerable<string> slotIds)
        {
            return new HashSet<string>(slotIds.Select(character.FindEquipped).Where(item => item != null).Select(item => item.Uid));
        }

        private static List<string> FindFitting(RoguelikeRaceDef race, RoguelikeItemDef item)
        {
            return race.Slots.Where(slot => slot != null && item.SlotTypes.Contains(slot.Type)).Select(slot => slot.Id).ToList();
        }
    }
}
