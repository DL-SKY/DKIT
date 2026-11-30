namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One change of a base stat. Effects on the same stat are summed, including effects from several perks.
    /// <see cref="IsAbsolute"/> off: <see cref="DeltaMilli"/> is added to 1000. 500 is +50%. -100 is -10%.
    /// <see cref="IsAbsolute"/> on: <see cref="DeltaMilli"/> is added to the base as units. 10 is +10.
    /// <see cref="Tag"/> is read only for <see cref="SpacePerkStat.SkillStudySpeed"/>. Empty matches every skill.
    /// </summary>
    public sealed class SpacePerkEffect
    {
        public SpacePerkStat Stat;
        public int DeltaMilli;
        public bool IsAbsolute;
        public string Tag;
    }
}
