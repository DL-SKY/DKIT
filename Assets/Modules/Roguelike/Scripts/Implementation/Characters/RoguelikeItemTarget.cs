using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// An item that another one may be applied to, and where it is.
    /// </summary>
    public readonly struct RoguelikeItemTarget
    {
        public readonly RoguelikeItemState Item;

        /// <summary>Null for a thing from the common inventory.</summary>
        public readonly RoguelikeCharacterState Owner;

        public bool IsWorn => Owner != null && Owner.IsEquipped(Item.Uid);

        public RoguelikeItemTarget(RoguelikeItemState item, RoguelikeCharacterState owner)
        {
            Item = item;
            Owner = owner;
        }
    }
}
