using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Common inventory of the player. It is not taken into a raid.
    /// </summary>
    public sealed class RoguelikeStashState
    {
        public List<RoguelikeItemState> Items = new List<RoguelikeItemState>();

        public RoguelikeItemState FindItem(string uid)
        {
            return Items.Find(item => item.Uid == uid);
        }
    }
}
