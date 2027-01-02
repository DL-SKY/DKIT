using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Numbers for the playtest. They are collected during a raid and do not affect the game.
    /// </summary>
    public sealed class RoguelikeRaidStatistics
    {
        /// <summary>UTC Unix milliseconds, as every moment here.</summary>
        public long StartedAtUnixMs;

        /// <summary>The last action of the player. UTC Unix milliseconds.</summary>
        public long LastActionAtUnixMs;

        /// <summary>Long pauses are cut, so a closed game does not count. Milliseconds.</summary>
        public long PlayMs;

        public int WaitTurnCount;

        /// <summary>Turns with attacks of the hero or on the hero.</summary>
        public int FightTurnCount;

        /// <summary>The same turns not farther than one step from the way home.</summary>
        public int EntranceFightTurnCount;

        public int KillCount;
        public int PotionCount;

        /// <summary>Skill id to the number of uses.</summary>
        public Dictionary<string, int> Skills = new Dictionary<string, int>();

        /// <summary>Every "farther or home", in order.</summary>
        public List<RoguelikeRaidChoice> Choices = new List<RoguelikeRaidChoice>();
    }
}
