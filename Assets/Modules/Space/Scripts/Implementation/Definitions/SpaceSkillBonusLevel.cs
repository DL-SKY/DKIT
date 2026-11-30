namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Extra starting levels added to <see cref="SpaceSkillsSettingsDef.InitialLevel"/> for one skill.
    /// Later factors, such as a starting class, append entries here.
    /// </summary>
    public sealed class SpaceSkillBonusLevel
    {
        public string SkillId;
        public int Levels;
    }
}
