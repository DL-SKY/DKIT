namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// A finished raid for the playtest.
    /// </summary>
    public sealed class RoguelikeRaidReport
    {
        public string ClassId;
        public int CharacterLevel;
        public int Depth;
        public int TurnCount;
        public int Gold;

        /// <summary>False when the hero has died.</summary>
        public bool IsHome;

        /// <summary>The raid could not be opened, and the hero was returned. It says nothing about the game.</summary>
        public bool IsBroken;

        /// <summary>Id of the enemy or of the status. Null when the hero is alive.</summary>
        public string KilledBy;

        /// <summary>UTC Unix milliseconds.</summary>
        public long EndedAtUnixMs;

        /// <summary>How soon the player has started the next raid, in milliseconds. Null while there is none.</summary>
        public long? NextRaidMs;

        public RoguelikeRaidStatistics Statistics;
    }
}
