using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Chooses what lies on a level, in its chests and what enemies leave.
    /// </summary>
    public sealed class RoguelikeLootFactory
    {
        public const string GOLD_ID = "Gold";

        private const int PERCENT = 100;

        private readonly RoguelikeDefinitionsManager _definitions;

        public RoguelikeLootFactory(RoguelikeDefinitionsManager definitions)
        {
            _definitions = definitions;
        }

        /// <summary>Fills a new level. The luck is the one the hero comes with.</summary>
        public void Place(RoguelikeRaidState raid, RoguelikeLevel level, int luck, RoguelikeRandom random)
        {
            RoguelikeLootDef loot = FindLoot(raid);
            if (loot == null)
                return;

            List<Vector2Int> chestPlaces = level.FindCells(RoguelikeRoomSymbols.CHEST);
            List<Vector2Int> secretChests = chestPlaces.FindAll(level.IsSecretRoomCell);
            chestPlaces.RemoveAll(level.IsSecretRoomCell);
            random.Shuffle(chestPlaces);
            foreach (Vector2Int place in chestPlaces.Take(loot.ChestCount))
                raid.Chests.Add(new RoguelikeChestState { Cell = RoguelikeCellState.From(place) });

            int openChestCount = raid.Chests.Count;
            foreach (Vector2Int place in secretChests)
                raid.Chests.Add(new RoguelikeChestState { Cell = RoguelikeCellState.From(place) });

            List<Vector2Int> places = level.FindCells(RoguelikeRoomSymbols.ITEM);
            places.RemoveAll(level.IsSecretRoomCell);
            random.Shuffle(places);
            HashSet<Vector2Int> open = FindOpenCells(level);
            foreach (string itemId in loot.SureItems.Where(IsKnown))
            {
                Vector2Int? place = TakeOpenPlace(places, open) ?? FindSparePlace(raid, level, open, random);
                if (place.HasValue)
                    Add(raid, place.Value, Create(itemId, 1));
            }

            int count = random.Range(loot.MinItems, Math.Max(loot.MinItems, loot.MaxItems)) - loot.SureItems.Count - openChestCount * loot.ChestItemCount;
            for (int i = 0; i < count && places.Count > 0; i++)
            {
                RoguelikeItemState item = Roll(loot, luck, random);
                if (item != null)
                    Add(raid, TakeLast(places), item);
            }

            for (int i = 0; i < loot.GoldCount && places.Count > 0; i++)
            {
                RoguelikeItemState gold = RollGold(loot.Gold, random);
                if (gold != null)
                    Add(raid, TakeLast(places), gold);
            }
        }

        /// <summary>Content of a chest at the moment of the opening.</summary>
        public List<RoguelikeItemState> RollChest(RoguelikeRaidState raid, int luck, RoguelikeRandom random)
        {
            List<RoguelikeItemState> result = new List<RoguelikeItemState>();
            RoguelikeLootDef loot = FindLoot(raid);
            if (loot == null)
                return result;

            for (int i = 0; i < loot.ChestItemCount; i++)
                result.Add(Roll(loot, luck, random));

            result.Add(RollGold(loot.ChestGold, random));
            result.RemoveAll(item => item == null);
            return result;
        }

        /// <summary>What a dead enemy leaves.</summary>
        public List<RoguelikeItemState> RollDrop(RoguelikeRaidState raid, RoguelikeEnemyDef enemy, int luck, RoguelikeRandom random)
        {
            List<RoguelikeItemState> result = new List<RoguelikeItemState>();
            RoguelikeLootDef loot = FindLoot(raid);
            if (loot != null && enemy.DropChance > 0 && random.Next(PERCENT) < enemy.DropChance)
                result.Add(Roll(loot, luck, random));

            result.Add(RollGold(enemy.Gold, random));
            result.RemoveAll(item => item == null);
            return result;
        }

        // Null for a lost level: the raid goes on without new things.
        private RoguelikeLootDef FindLoot(RoguelikeRaidState raid)
        {
            string levelId = raid.Level.LevelId;
            return levelId != null && _definitions.Levels.TryGetValue(levelId, out RoguelikeLevelDef level) ? level.Loot : null;
        }

        private bool IsKnown(string itemId)
        {
            return itemId != null && _definitions.Items.ContainsKey(itemId);
        }

        private RoguelikeItemState Roll(RoguelikeLootDef loot, int luck, RoguelikeRandom random)
        {
            List<RoguelikeLootItemDef> choices = loot.Items.Where(choice => IsKnown(choice?.Id) && choice.Weight > 0).ToList();
            List<int> weights = choices.Select(choice => GetWeight(choice, luck)).ToList();
            int sum = weights.Sum();
            if (sum <= 0)
                return null;

            int roll = random.Next(sum);
            int index = 0;
            while (roll >= weights[index])
                roll -= weights[index++];

            RoguelikeLootItemDef item = choices[index];
            RoguelikeItemState result = Create(item.Id, random.Range(item.MinCount, Math.Max(item.MinCount, item.MaxCount)));
            result.Properties = RoguelikeItemProperties.Roll(_definitions.Items[item.Id], loot.PropertyChance, _definitions, random);
            return result;
        }

        // The weights are in percents, so one point of luck is seen even in a small one.
        private int GetWeight(RoguelikeLootItemDef choice, int luck)
        {
            return choice.Weight * (choice.IsRare ? Math.Max(PERCENT + _definitions.Rules.RareChancePerLuck * luck, 0) : PERCENT);
        }

        private RoguelikeItemState RollGold(string dice, RoguelikeRandom random)
        {
            return IsKnown(GOLD_ID) && RoguelikeDamage.TryParse(dice, out RoguelikeDamage gold, out _) ? Create(GOLD_ID, gold.Roll(random)) : null;
        }

        private static RoguelikeItemState Create(string itemId, int count)
        {
            return new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = count };
        }

        private static void Add(RoguelikeRaidState raid, Vector2Int cell, RoguelikeItemState item)
        {
            raid.FloorItems.Add(new RoguelikeFloorItemState { Cell = RoguelikeCellState.From(cell), Item = item });
        }

        // A secret wall may never be found, so a promised thing does not lie behind it.
        private static HashSet<Vector2Int> FindOpenCells(RoguelikeLevel level)
        {
            List<Vector2Int> entrances = level.FindCells(RoguelikeRoomSymbols.ENTRANCE);
            return entrances.Count == 0
                ? new HashSet<Vector2Int>()
                : new HashSet<Vector2Int>(RoguelikeGridPaths.GetDistances(entrances[0], cell => level.IsWalkable(cell, false)).Keys);
        }

        private static Vector2Int? TakeOpenPlace(List<Vector2Int> places, HashSet<Vector2Int> open)
        {
            int index = places.FindLastIndex(open.Contains);
            if (index < 0)
                return null;

            Vector2Int place = places[index];
            places.RemoveAt(index);
            return place;
        }

        private static Vector2Int? FindSparePlace(RoguelikeRaidState raid, RoguelikeLevel level, HashSet<Vector2Int> open, RoguelikeRandom random)
        {
            List<Vector2Int> cells = level.FindCells(RoguelikeRoomSymbols.FLOOR).Where(cell => open.Contains(cell) && raid.FindItemAt(cell) == null).ToList();
            return cells.Count == 0 ? (Vector2Int?)null : cells[random.Next(cells.Count)];
        }

        private static Vector2Int TakeLast(List<Vector2Int> places)
        {
            Vector2Int place = places[places.Count - 1];
            places.RemoveAt(places.Count - 1);
            return place;
        }
    }
}
