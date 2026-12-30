namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Raid in progress. It is a part of the profile, so items cannot be duplicated between two files.
    /// </summary>
    public sealed class RoguelikeRaidState
    {
        /// <summary>Level number in the raid, starts from 1.</summary>
        public int Depth;

        /// <summary>Turns spent in the raid.</summary>
        public int TurnCount;

        public RoguelikeLevelState Level;
        public RoguelikeCreatureState Hero;
    }
}
