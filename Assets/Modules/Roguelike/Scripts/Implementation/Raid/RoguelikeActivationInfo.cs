using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// A worn item with a button.
    /// </summary>
    public readonly struct RoguelikeActivationInfo
    {
        public readonly string ItemUid;
        public readonly string ItemId;
        public readonly RoguelikeActivationKind Kind;

        /// <summary>Potions in the stack or shots of the weapon. Null when there is nothing to count.</summary>
        public readonly int? Count;
        public readonly RoguelikeBlockReason Reason;

        public bool CanUse => Reason == RoguelikeBlockReason.None;

        public RoguelikeActivationInfo(string itemUid, string itemId, RoguelikeActivationKind kind, int? count, RoguelikeBlockReason reason)
        {
            ItemUid = itemUid;
            ItemId = itemId;
            Kind = kind;
            Count = count;
            Reason = reason;
        }
    }
}
