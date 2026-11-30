namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One percentage change of a base stat.
    /// <see cref="DeltaMilli"/> is added to 1000 before the base is scaled.
    /// 1000 is the untouched base. 500 is +50%. -100 is -10%.
    /// Deltas for the same stat are summed, including deltas from several perks.
    /// </summary>
    public sealed class SpacePerkEffect
    {
        public SpacePerkStat Stat;
        public int DeltaMilli;
    }
}
