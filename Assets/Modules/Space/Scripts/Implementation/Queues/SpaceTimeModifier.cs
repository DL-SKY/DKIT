namespace Modules.Space.Scripts.Implementation.Queues
{
    public enum SpaceTimeFactorType
    {
        Percent = 0,
        Multiplier = 1
    }

    /// <summary>
    /// A factor applied on top of BaseTimeMs. It is not written back into the definition.
    /// </summary>
    public sealed class SpaceTimeModifier
    {
        public SpaceTimeFactorType Type;
        public float Value;
    }
}
