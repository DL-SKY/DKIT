namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One resolved stat. <see cref="Milli"/> is 1000 plus the summed perk deltas. <see cref="Value"/> is <see cref="Base"/> times that factor.
    /// </summary>
    public readonly struct SpaceStatScale
    {
        public readonly float Base;
        public readonly int Milli;
        public readonly float Value;

        public SpaceStatScale(float baseValue, int milli)
        {
            Base = baseValue;
            Milli = milli;
            Value = SpacePerkMath.Apply(baseValue, milli);
        }
    }
}
