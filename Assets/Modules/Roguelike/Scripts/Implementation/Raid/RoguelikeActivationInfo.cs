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

        /// <summary>Shots of the weapon. Null when there is nothing to count.</summary>
        public readonly int? Count;

        /// <summary>Id of the skill the item uses. Null for other kinds.</summary>
        public readonly string SkillId;

        /// <summary>Turns till the skill is ready.</summary>
        public readonly int TurnsLeft;
        public readonly RoguelikeBlockReason Reason;

        public bool CanUse => Reason == RoguelikeBlockReason.None;

        public RoguelikeActivationInfo(
            string itemUid,
            string itemId,
            RoguelikeActivationKind kind,
            RoguelikeBlockReason reason,
            int? count = null,
            string skillId = null,
            int turnsLeft = 0)
        {
            ItemUid = itemUid;
            ItemId = itemId;
            Kind = kind;
            Count = count;
            SkillId = skillId;
            TurnsLeft = turnsLeft;
            Reason = reason;
        }
    }
}
