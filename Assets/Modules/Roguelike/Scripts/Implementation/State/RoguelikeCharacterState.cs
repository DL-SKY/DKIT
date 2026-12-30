using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// What a character keeps between raids. The place and the health of a raid are in <see cref="RoguelikeCreatureState"/>.
    /// </summary>
    public sealed class RoguelikeCharacterState
    {
        public string Id;

        /// <summary>Localization key. Null for a character older than names, the name itself for one older than the localization.</summary>
        public string Name;
        public string ClassId;
        public string RaceId;
        public int Level = 1;
        public int Experience;

        /// <summary>Everything the character has. An item that no slot refers to is in the backpack.</summary>
        public List<RoguelikeItemState> Items = new List<RoguelikeItemState>();

        /// <summary>Slot id of the race to item uid. A two-handed item is in two slots.</summary>
        public Dictionary<string, string> Equipment = new Dictionary<string, string>();

        /// <summary>Ids of taken perks.</summary>
        public List<string> Perks = new List<string>();

        /// <summary>Ids of skills learned after the first level.</summary>
        public List<string> Skills = new List<string>();

        /// <summary>Points added to the stats of the class.</summary>
        public Dictionary<RoguelikeStat, int> StatBonuses = new Dictionary<RoguelikeStat, int>();

        /// <summary>Choices the player has not made yet, the oldest first. Only the first one has its options.</summary>
        public List<RoguelikeRewardState> Rewards = new List<RoguelikeRewardState>();

        public RoguelikeItemState FindItem(string uid)
        {
            return Items.Find(item => item.Uid == uid);
        }

        /// <summary>Null when the slot is empty.</summary>
        public RoguelikeItemState FindEquipped(string slotId)
        {
            return Equipment.TryGetValue(slotId, out string uid) ? FindItem(uid) : null;
        }

        public bool IsEquipped(string uid)
        {
            return Equipment.ContainsValue(uid);
        }
    }
}
