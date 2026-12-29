namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    public sealed class RoguelikeLevelGenerationResult
    {
        /// <summary>Null when even the fallback scheme failed.</summary>
        public RoguelikeLevel Level { get; }

        public int AttemptCount { get; }

        /// <summary>Attempts where rooms did not fit or the check failed. The others only had no loop.</summary>
        public int FailedAttemptCount { get; }

        /// <summary>The level is the simplest one, see <see cref="RoguelikeLevelRequest.ToFallback"/>.</summary>
        public bool IsFallback { get; }

        public RoguelikeLevelGenerationResult(RoguelikeLevel level, int attemptCount, int failedAttemptCount, bool isFallback)
        {
            Level = level;
            AttemptCount = attemptCount;
            FailedAttemptCount = failedAttemptCount;
            IsFallback = isFallback;
        }
    }
}
