namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Thing found in a chest and where it has gone.
    /// </summary>
    public readonly struct RoguelikeChestItem
    {
        public readonly string ItemId;
        public readonly int Count;

        /// <summary>How many pieces have fitted into the backpack. The rest is on the floor.</summary>
        public readonly int TakenCount;

        /// <summary>There was no place even on the floor, the rest is still in the chest.</summary>
        public readonly bool IsLeftInChest;

        /// <summary>It has properties the player does not know.</summary>
        public readonly bool HasUnknown;

        public RoguelikeChestItem(string itemId, int count, int takenCount, bool isLeftInChest, bool hasUnknown = false)
        {
            ItemId = itemId;
            Count = count;
            TakenCount = takenCount;
            IsLeftInChest = isLeftInChest;
            HasUnknown = hasUnknown;
        }
    }
}
