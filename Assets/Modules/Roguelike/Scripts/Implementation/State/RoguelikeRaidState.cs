namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Raid in progress. It is a part of the profile, so items cannot be duplicated between two files.
    /// </summary>
    public sealed class RoguelikeRaidState
    {
        /// <summary>Level number in the raid, starts from 1.</summary>
        public int Depth;

        public RoguelikeLevelState Level;
    }
}
