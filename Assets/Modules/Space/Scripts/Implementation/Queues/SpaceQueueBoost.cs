namespace Modules.Space.Scripts.Implementation.Queues
{
    /// <summary>
    /// A temporary process-speed bonus. <see cref="ExpiresAtUnixMs"/> keeps ticking when the tag does not match the running row.
    /// An empty <see cref="Tag"/> matches every target of <see cref="QueueType"/>.
    /// </summary>
    public sealed class SpaceQueueBoost
    {
        public SpaceQueueType QueueType;
        public string Tag;
        public int DeltaMilli;
        public long ExpiresAtUnixMs;
    }
}
