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
    /// Goal of a raid: the reward rolled at the start, the target on the last level, and the chest after the goal is done.
    /// </summary>
    public sealed class RoguelikeQuestLogic
    {
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeLevelMapCache _maps;

        public RoguelikeQuestLogic(RoguelikeDefinitionsManager definitions, RoguelikeLevelMapCache maps)
        {
            _definitions = definitions;
            _maps = maps;
        }

        /// <summary>Raids the Play button may choose. The test raid is not among them.</summary>
        public List<string> FindPlayableRaidIds()
        {
            return _definitions.Raids.Values
                .Where(raid => raid.Id != RoguelikeRaidDef.DEFAULT_ID && !string.IsNullOrEmpty(raid.QuestId))
                .Select(raid => raid.Id)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToList();
        }

        public string ChoosePlayableRaidId(RoguelikeRandom random)
        {
            List<string> ids = FindPlayableRaidIds();
            return ids.Count == 0 ? RoguelikeRaidDef.DEFAULT_ID : ids[random.Next(ids.Count)];
        }

        /// <summary>Writes the quest and rolls the reward. A restart of the same raid does not call this again.</summary>
        public void Prepare(RoguelikeRaidState raid, RoguelikeRandom random)
        {
            raid.QuestReward = new List<RoguelikeItemState>();
            raid.IsQuestCompleted = false;
            raid.IsQuestBriefingShown = false;
            raid.HasRewardChest = false;
            if (!TryFindQuest(raid.RaidId, out RoguelikeQuestDef quest))

            {
                raid.QuestId = null;
                return;
            }

            raid.QuestId = quest.Id;
            raid.QuestReward = RollReward(quest, random);
        }

        /// <summary>Puts the artifact or the boss on the chosen quest cell of the last level.</summary>
        public void PlaceTarget(RoguelikeRaidState raid, RoguelikeLevel level, RoguelikeRandom random)
        {
            raid.HasQuestTarget = false;
            if (!IsLastLevel(raid) || !TryFindQuest(raid.RaidId, out RoguelikeQuestDef quest))
                return;

            List<Vector2Int> cells = level.FindCells(RoguelikeRoomSymbols.QUEST);
            if (cells.Count == 0)
            {
                UnityEngine.Debug.LogError("[Roguelike] The last level of a quest raid has no quest cell.");
                return;
            }

            Vector2Int cell = cells[0];
            raid.HasQuestTarget = true;
            raid.QuestTargetCell = RoguelikeCellState.From(cell);
            if (quest.Kind == RoguelikeQuestKind.FindItem)
            {
                raid.FloorItems.RemoveAll(item => item.Cell.ToVector() == cell);
                raid.FloorItems.Add(new RoguelikeFloorItemState
                {
                    Cell = raid.QuestTargetCell,
                    Item = new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = quest.TargetId, Count = 1 },
                });
                return;
            }

            if (quest.Kind != RoguelikeQuestKind.KillEnemy
                || !_definitions.Enemies.TryGetValue(quest.TargetId, out RoguelikeEnemyDef enemy))
                return;

            raid.Enemies.RemoveAll(other => other.Cell.ToVector() == cell);
            int id = raid.Enemies.Count == 0 ? 1 : raid.Enemies.Max(other => other.Id) + 1;
            raid.Enemies.Add(new RoguelikeEnemyState
            {
                Id = id,
                EnemyId = enemy.Id,
                Cell = raid.QuestTargetCell,
                Facing = (RoguelikeDirection)random.Next(RoguelikeGridPaths.DIRECTIONS.Count),
                Health = enemy.MaxHealth,
                Mood = enemy.StartMood,
            });
        }

        /// <summary>The artifact is in the backpack, or the boss is dead.</summary>
        public void TryCompleteFind(RoguelikeRaidState raid, RoguelikeCharacterState character)
        {
            if (raid.IsQuestCompleted || !TryFindQuest(raid.RaidId, out RoguelikeQuestDef quest) || quest.Kind != RoguelikeQuestKind.FindItem)
                return;

            if (character.Items.Exists(item => item.ItemId == quest.TargetId))
                Complete(raid);
        }

        public void TryCompleteKill(RoguelikeRaidState raid, RoguelikeEnemyState enemy)
        {
            if (raid.IsQuestCompleted || !TryFindQuest(raid.RaidId, out RoguelikeQuestDef quest) || quest.Kind != RoguelikeQuestKind.KillEnemy)
                return;

            if (enemy.EnemyId == quest.TargetId)
                Complete(raid);
        }

        public bool TryFindQuest(string raidId, out RoguelikeQuestDef quest)
        {
            quest = null;
            if (raidId == null
                || !_definitions.Raids.TryGetValue(raidId, out RoguelikeRaidDef raid)
                || string.IsNullOrEmpty(raid.QuestId)
                || !_definitions.Quests.TryGetValue(raid.QuestId, out quest))
                return false;

            return true;
        }

        public bool IsLastLevel(RoguelikeRaidState raid)
        {
            return raid?.RaidId != null
                && _definitions.Raids.TryGetValue(raid.RaidId, out RoguelikeRaidDef definition)
                && raid.Depth >= definition.Levels.Count;
        }

        private void Complete(RoguelikeRaidState raid)
        {
            raid.IsQuestCompleted = true;
            PlaceRewardChest(raid);
        }

        private void PlaceRewardChest(RoguelikeRaidState raid)
        {
            if (raid.HasRewardChest)
                return;

            Vector2Int cell = FindChestCell(raid);
            raid.HasRewardChest = true;
            raid.RewardChestCell = RoguelikeCellState.From(cell);
            raid.Chests.Add(new RoguelikeChestState
            {
                Cell = raid.RewardChestCell,
                IsReward = true,
            });
        }

        private Vector2Int FindChestCell(RoguelikeRaidState raid)
        {
            Vector2Int hero = raid.Hero.Cell.ToVector();
            RoguelikeLevelMap map = _maps.Get(raid.Level);
            Vector2Int facing = hero + raid.Hero.Facing.ToOffset();
            if (IsFreeChestCell(raid, map, facing))
                return facing;

            foreach (Vector2Int cell in RoguelikeGridPaths.GetDistances(hero, map.IsWalkable).OrderBy(pair => pair.Value).Select(pair => pair.Key))
            {
                if (cell != hero && IsFreeChestCell(raid, map, cell))
                    return cell;
            }

            return hero;
        }

        private static bool IsFreeChestCell(RoguelikeRaidState raid, RoguelikeLevelMap map, Vector2Int cell)
        {
            if (!map.IsWalkable(cell) || map.IsDoor(cell) || raid.Hero.Cell.ToVector() == cell)
                return false;

            char symbol = map.Level.GetSymbol(cell);
            if (symbol == RoguelikeRoomSymbols.ENTRANCE || symbol == RoguelikeRoomSymbols.DESCENT)
                return false;

            return raid.FindChestAt(cell) == null && raid.FindItemAt(cell) == null && raid.FindEnemyAt(cell) == null;
        }

        private List<RoguelikeItemState> RollReward(RoguelikeQuestDef quest, RoguelikeRandom random)
        {
            List<RoguelikeItemState> result = new List<RoguelikeItemState>();
            if (!_definitions.QuestRewards.TryGetValue(quest.RewardId, out RoguelikeQuestRewardDef reward))
                return result;

            foreach (RoguelikeStartingItemDef item in reward.SureItems)
            {
                if (item?.Id != null && _definitions.Items.ContainsKey(item.Id))
                    result.Add(CreateItem(item.Id, Math.Max(item.Count, 1)));
            }

            List<string> bonus = reward.BonusItems.Where(id => id != null && _definitions.Items.ContainsKey(id)).ToList();
            int count = bonus.Count == 0 ? 0 : random.Range(reward.MinBonusItems, Math.Max(reward.MinBonusItems, reward.MaxBonusItems));
            for (int i = 0; i < count; i++)
            {
                string itemId = bonus[random.Next(bonus.Count)];
                RoguelikeItemState item = CreateItem(itemId, 1);
                item.Properties = RollGoodProperties(_definitions.Items[itemId], reward, random);
                result.Add(item);
            }

            if (reward.Gold > 0 && _definitions.Items.ContainsKey(RoguelikeLootFactory.GOLD_ID))
                result.Add(CreateItem(RoguelikeLootFactory.GOLD_ID, reward.Gold));

            return result;
        }

        private List<RoguelikePropertyState> RollGoodProperties(
            RoguelikeItemDef item, RoguelikeQuestRewardDef reward, RoguelikeRandom random)
        {
            if (!RoguelikeItemProperties.CanHave(item))
                return null;

            int count = random.Range(reward.MinProperties, Math.Max(reward.MinProperties, reward.MaxProperties));
            HashSet<string> usedGroups = new HashSet<string>(
                RoguelikeItemProperties.FindConstant(item, _definitions).Select(property => property.Group));
            List<RoguelikePropertyState> result = new List<RoguelikePropertyState>();
            for (int i = 0; i < count; i++)
            {
                List<RoguelikePropertyDef> choices = _definitions.Properties.Values
                    .Where(property => (property.Kind == RoguelikePropertyKind.Good || property.Kind == RoguelikePropertyKind.Strong)
                        && RoguelikeItemProperties.IsFor(property, item)
                        && !usedGroups.Contains(property.Group))
                    .OrderBy(property => property.Id, StringComparer.Ordinal)
                    .ToList();
                if (choices.Count == 0)
                    break;

                RoguelikePropertyDef choice = Choose(choices, random);
                usedGroups.Add(choice.Group);
                result.Add(new RoguelikePropertyState { Id = choice.Id, IsKnown = true });
            }

            random.Shuffle(result);
            return result.Count == 0 ? null : result;
        }

        private static RoguelikePropertyDef Choose(List<RoguelikePropertyDef> choices, RoguelikeRandom random)
        {
            int sum = choices.Sum(property => Math.Max(property.Weight, 0));
            if (sum <= 0)
                return choices[random.Next(choices.Count)];

            int roll = random.Next(sum);
            foreach (RoguelikePropertyDef property in choices)
            {
                roll -= Math.Max(property.Weight, 0);
                if (roll < 0)
                    return property;
            }

            return choices[choices.Count - 1];
        }

        private static RoguelikeItemState CreateItem(string itemId, int count)
        {
            return new RoguelikeItemState { Uid = RoguelikeItemState.CreateUid(), ItemId = itemId, Count = count };
        }
    }
}
