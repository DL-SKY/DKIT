namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One resolved stat. <see cref="Absolute"/> is the summed flat units. <see cref="Milli"/> is 1000 plus the summed percent deltas.
    /// <see cref="Value"/> is (<see cref="Base"/> + <see cref="Absolute"/>) times that factor.
    /// </summary>
    public readonly struct SpaceStatScale
    {
        public readonly float Base;
        public readonly int Absolute;
        public readonly int Milli;
        public readonly float Value;

        public SpaceStatScale(float baseValue, int absolute, int milli)
        {
            Base = baseValue;
            Absolute = absolute;
            Milli = milli;
            Value = SpacePerkMath.Apply(baseValue, absolute, milli);
        }

        /// <summary>
        /// Same parts, with a negative, NaN, or infinite result stored as zero.
        /// </summary>
        public SpaceStatScale NonNegative()
        {
            if (!float.IsNaN(Value) && !float.IsInfinity(Value) && Value >= 0f)
                return this;

            return new SpaceStatScale(Base, Absolute, Milli, 0f);
        }

        private SpaceStatScale(float baseValue, int absolute, int milli, float value)
        {
            Base = baseValue;
            Absolute = absolute;
            Milli = milli;
            Value = value;
        }
    }
}
