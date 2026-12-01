namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Multiplier for a target hull size. 1000 leaves the resisted sum unchanged.
    /// This is the target's size, not the weapon socket and not the charge's own size.
    /// </summary>
    public sealed class SpaceAmmoTargetSize
    {
        public SpaceSizeType SizeType;
        public int Milli;
    }
}
