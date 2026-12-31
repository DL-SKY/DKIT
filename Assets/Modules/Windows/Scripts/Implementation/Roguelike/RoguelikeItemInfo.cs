using Modules.Roguelike.Scripts.Implementation.Characters;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// What one cell with an item shows.
    /// </summary>
    public readonly struct RoguelikeItemInfo
    {
        /// <summary>Null for an empty cell.</summary>
        public readonly string Uid;

        /// <summary>Path of the picture in Resources. Null for an empty cell and for an item without a definition.</summary>
        public readonly string Sprite;
        public readonly int Count;

        /// <summary>Small text under the picture.</summary>
        public readonly string Caption;

        public readonly RoguelikeItemMark Mark;

        public RoguelikeItemInfo(string uid, string sprite, int count, string caption = null, RoguelikeItemMark mark = RoguelikeItemMark.None)
        {
            Mark = mark;
            Uid = uid;
            Sprite = sprite;
            Count = count;
            Caption = caption;
        }
    }
}
