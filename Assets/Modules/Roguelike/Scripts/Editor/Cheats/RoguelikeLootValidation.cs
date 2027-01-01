using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in what lies on levels. Does not change it.
    /// </summary>
    public static class RoguelikeLootValidation
    {
        public static void CheckCatalog(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            foreach (RoguelikeLevelDef level in definitions.Levels.Values)
                CheckLevel(level, definitions, issues);

            if (!definitions.Items.TryGetValue(RoguelikeLootFactory.GOLD_ID, out RoguelikeItemDef gold) || gold.Type != RoguelikeItemType.Gold)
                issues.Add("Item '" + RoguelikeLootFactory.GOLD_ID + "' of the type Gold does not exist.");
        }

        public static void CheckLevel(RoguelikeLevelDef level, RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            string prefix = "Level '" + level.Id + "' loot: ";
            RoguelikeLootDef loot = level.Loot;
            if (loot.MinItems < 0 || loot.MaxItems < loot.MinItems)
                issues.Add(prefix + "MinItems must be from 0 to MaxItems.");

            if (loot.ChestCount < 0 || loot.ChestItemCount < 0 || loot.GoldCount < 0)
                issues.Add(prefix + "ChestCount, ChestItemCount and GoldCount must not be negative.");

            if (loot.PropertyChance < 0 || loot.PropertyChance > 100)
                issues.Add(prefix + "PropertyChance must be from 0 to 100.");

            if (loot.SureItems.Count + loot.ChestCount * loot.ChestItemCount > loot.MaxItems)
                issues.Add(prefix + "sure items and things in chests do not fit into MaxItems.");

            CheckGold(loot.Gold, "Gold", loot.GoldCount, prefix, issues);
            CheckGold(loot.ChestGold, "ChestGold", 0, prefix, issues);
            foreach (string id in loot.SureItems.Where(id => id == null || !definitions.Items.ContainsKey(id)))
                issues.Add(prefix + "sure item '" + id + "' does not exist.");

            if (loot.MaxItems > 0 && loot.Items.Count == 0)
                issues.Add(prefix + "Items is empty.");

            HashSet<string> foundIds = new HashSet<string>();
            foreach (RoguelikeLootItemDef item in loot.Items)
            {
                string id = item?.Id;
                if (id == null || !definitions.Items.TryGetValue(id, out RoguelikeItemDef definition))
                {
                    issues.Add(prefix + "item '" + id + "' does not exist.");
                    continue;
                }

                if (!foundIds.Add(id))
                    issues.Add(prefix + "item '" + id + "' is listed more than once.");

                if (item.Weight <= 0)
                    issues.Add(prefix + "Weight of '" + id + "' must be greater than zero.");

                if (item.MinCount < 1 || item.MaxCount < item.MinCount || item.MaxCount > definition.StackSize)
                    issues.Add(prefix + "MinCount and MaxCount of '" + id + "' must be from 1 to " + definition.StackSize + ", the size of its stack.");
            }

            CheckPlaces(level, definitions, prefix, issues);
        }

        public static void CheckGold(string dice, string field, int count, string prefix, List<string> issues)
        {
            if (dice == null)
            {
                if (count > 0)
                    issues.Add(prefix + field + " is empty, but there are piles of gold.");

                return;
            }

            if (!RoguelikeDamage.TryParse(dice, out _, out string error))
                issues.Add(prefix + field + " '" + dice + "' is wrong: " + error + ".");
        }

        private static void CheckPlaces(RoguelikeLevelDef level, RoguelikeDefinitionsManager definitions, string prefix, List<string> issues)
        {
            List<RoguelikeRoomDef> rooms = level.Rooms
                .Where(id => id != null && definitions.Rooms.ContainsKey(id))
                .Select(id => definitions.Rooms[id])
                .ToList();
            if (level.Loot.ChestCount > 0 && !HasOpenSymbol(rooms, RoguelikeRoomSymbols.CHEST))
                issues.Add(prefix + "no open room has a place for a chest.");

            if (level.Loot.MaxItems > 0 && !HasSymbol(rooms, RoguelikeRoomSymbols.ITEM))
                issues.Add(prefix + "no room has a place for an item.");
        }

        private static bool HasSymbol(List<RoguelikeRoomDef> rooms, char symbol)
        {
            return rooms.Exists(room => room.Rows != null && room.Rows.Exists(row => row != null && row.IndexOf(symbol) >= 0));
        }

        private static bool HasOpenSymbol(List<RoguelikeRoomDef> rooms, char symbol)
        {
            return rooms.Exists(room => room.Type != RoguelikeRoomType.Secret
                && room.Rows != null
                && room.Rows.Exists(row => row != null && row.IndexOf(symbol) >= 0));
        }
    }
}
