using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Item in a hand and the side where the player sees it.
    /// </summary>
    public readonly struct RoguelikeHeldItem
    {
        public readonly RoguelikeSlotSide Side;
        public readonly RoguelikeItemDef Item;
        public readonly string Uid;

        public RoguelikeHeldItem(RoguelikeSlotSide side, RoguelikeItemDef item, string uid)
        {
            Side = side;
            Item = item;
            Uid = uid;
        }
    }
}
