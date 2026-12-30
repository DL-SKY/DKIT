using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Result of a command: what the hero has done and what has happened after it, in the order of the show.
    /// </summary>
    public sealed class RoguelikeTurn
    {
        public readonly RoguelikeHeroMove Move;
        public readonly List<RoguelikeTurnEvent> Events = new List<RoguelikeTurnEvent>();

        /// <summary>A new enemy is in sight or the hero has come to the way down: the player decides what to do next.</summary>
        public bool StopsWalking;

        /// <summary>Things from the chest opened in this turn. Null when there was none.</summary>
        public List<RoguelikeChestItem> ChestItems;

        /// <summary>Held item of the attack. Null for bare hands and for turns without an attack.</summary>
        public string WeaponUid;

        public RoguelikeTurn(RoguelikeHeroMove move)
        {
            Move = move;
        }
    }
}
