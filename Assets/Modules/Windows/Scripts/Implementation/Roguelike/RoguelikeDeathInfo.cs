using System.Collections.Generic;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// What the screen of a dead hero shows. The hero is not in the profile any more.
    /// </summary>
    public sealed class RoguelikeDeathInfo
    {
        /// <summary>Name, class and level.</summary>
        public string Hero;

        public string KillerCaption;
        public string KillerName;

        /// <summary>Path of the picture in Resources. Null when the killer has no definition.</summary>
        public string KillerSprite;

        /// <summary>Everything the hero had, worn items first.</summary>
        public IReadOnlyList<RoguelikeItemInfo> Items;

        /// <summary>Gold of the lost raid.</summary>
        public int Gold;

        public int Depth;
        public int TurnCount;
        public int KillCount;
    }
}
