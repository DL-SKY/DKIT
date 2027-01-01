using System.Collections.Generic;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Raid in progress. It is a part of the profile, so items cannot be duplicated between two files.
    /// </summary>
    public sealed class RoguelikeRaidState
    {
        /// <summary>Who went down. The character itself is in <see cref="RoguelikeProfile.Characters"/>.</summary>
        public string CharacterId;

        /// <summary>Id of the raid definition with the list of levels.</summary>
        public string RaidId;

        /// <summary>Level number in the raid, starts from 1.</summary>
        public int Depth;

        /// <summary>Turns spent in the raid.</summary>
        public int TurnCount;

        public RoguelikeLevelState Level;
        public RoguelikeCreatureState Hero;

        /// <summary>Living enemies of the level, in the order of their actions. Null in a raid older than enemies.</summary>
        public List<RoguelikeEnemyState> Enemies;

        /// <summary>One thing or one stack in a cell.</summary>
        public List<RoguelikeFloorItemState> FloorItems = new List<RoguelikeFloorItemState>();

        public List<RoguelikeChestState> Chests = new List<RoguelikeChestState>();

        /// <summary>Gold found in this raid. It becomes the player's own only at home.</summary>
        public int Gold;

        /// <summary>Skill id to the number of turns till it is ready. Ready skills are not here.</summary>
        public Dictionary<string, int> Cooldowns = new Dictionary<string, int>();

        /// <summary>Uid of the item to the number of turns till its skill is ready. It goes on wherever the item is.</summary>
        public Dictionary<string, int> ItemCooldowns = new Dictionary<string, int>();

        /// <summary>Null in a raid older than the statistics.</summary>
        public RoguelikeRaidStatistics Statistics;

        /// <summary>Misses of the hero in a row.</summary>
        public int MissCount;

        /// <summary>See <see cref="Generation.RoguelikeRandom.State"/>.</summary>
        public long RandomState;

        /// <summary>Id of the raid quest. Null when the raid has no goal.</summary>
        public string QuestId;

        public bool IsQuestCompleted;
        public bool IsQuestBriefingShown;

        public bool HasQuestTarget;

        /// <summary>Cell of the artifact or of the boss on the last level.</summary>
        public RoguelikeCellState QuestTargetCell;

        /// <summary>Reward rolled when the raid started. Restarting the game does not roll it again.</summary>
        public List<RoguelikeItemState> QuestReward = new List<RoguelikeItemState>();

        public bool HasRewardChest;
        public RoguelikeCellState RewardChestCell;

        public int GetCooldown(string skillId)
        {
            return Cooldowns.TryGetValue(skillId, out int turns) ? turns : 0;
        }

        public int GetItemCooldown(string itemUid)
        {
            return ItemCooldowns.TryGetValue(itemUid, out int turns) ? turns : 0;
        }

        public RoguelikeFloorItemState FindItemAt(Vector2Int cell)
        {
            return FloorItems.Find(item => item.Cell.ToVector() == cell);
        }

        public RoguelikeChestState FindChestAt(Vector2Int cell)
        {
            return Chests.Find(chest => chest.Cell.ToVector() == cell);
        }

        public RoguelikeEnemyState FindEnemyAt(Vector2Int cell)
        {
            return Enemies?.Find(enemy => enemy.Cell.ToVector() == cell);
        }

        /// <summary>Somebody stands in the cell, the hero or an enemy.</summary>
        public bool IsTaken(Vector2Int cell)
        {
            return Hero.Cell.ToVector() == cell || FindEnemyAt(cell) != null;
        }
    }
}
