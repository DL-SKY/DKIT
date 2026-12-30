using System;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// One thing owned by the player. Two equal swords are two records, a stack of arrows is one.
    /// </summary>
    public sealed class RoguelikeItemState
    {
        public string Uid;

        /// <summary>Id of the item definition.</summary>
        public string ItemId;

        /// <summary>More than one only for items kept in a stack.</summary>
        public int Count = 1;

        public static string CreateUid()
        {
            return Guid.NewGuid().ToString("N");
        }
    }
}
