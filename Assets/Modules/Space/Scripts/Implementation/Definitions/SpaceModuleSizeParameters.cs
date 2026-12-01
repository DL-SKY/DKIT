namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Numbers for one <see cref="SpaceSizeType"/>.
    /// An engine row uses speed and inertia. A weapon row uses range, shot rate, and tracking.
    /// Damage lives on the charge, not on this row.
    /// <see cref="ShotsPerSecondMilli"/> is thousandths of a shot per second: 1000 is one shot, 5500 is 5.5.
    /// The sheet divides by 1000 and does not round to a whole shot.
    /// </summary>
    public sealed class SpaceModuleSizeParameters
    {
        public SpaceSizeType SizeType;
        public float MaxSpeedMetersPerSecond;
        public float InertiaSeconds;
        public float RangeMeters;
        public int ShotsPerSecondMilli;
        public float TrackingDegreesPerSecond;

        public bool IsUsable()
        {
            return IsFinite(MaxSpeedMetersPerSecond)
                && IsFinite(InertiaSeconds)
                && MaxSpeedMetersPerSecond > 0f
                && InertiaSeconds > 0f;
        }

        public bool HasNonNegativeWeaponNumbers()
        {
            return IsFinite(RangeMeters)
                && RangeMeters >= 0f
                && ShotsPerSecondMilli >= 0;
        }

        public float ShotsPerSecond()
        {
            if (ShotsPerSecondMilli < 0)
                return 0f;

            return ShotsPerSecondMilli / 1000f;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
