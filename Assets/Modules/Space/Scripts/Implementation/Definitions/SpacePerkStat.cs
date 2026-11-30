namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// A base number a perk scales. The base is read from the hull or from fitted modules, then scaled once.
    /// </summary>
    public enum SpacePerkStat
    {
        /// <summary>
        /// Engine speed. Base is the fitted engine size row.
        /// </summary>
        EngineSpeed,

        /// <summary>
        /// Hull turn rate. Base is the hull maneuverability.
        /// </summary>
        Maneuverability,

        /// <summary>
        /// Engine spool time. Base is the fitted engine size row. A larger number spools slower.
        /// </summary>
        Inertia,

        /// <summary>
        /// Weapon damage. Base is the weapon module.
        /// </summary>
        WeaponDamage,

        /// <summary>
        /// Weapon range. Base is the weapon module.
        /// </summary>
        WeaponRange,

        /// <summary>
        /// Weapon fire rate. Base is the weapon module.
        /// </summary>
        WeaponRate,

        /// <summary>
        /// Shield points. Base is the sum of fitted shield modules. The hull has no shield of its own.
        /// </summary>
        Shield,

        /// <summary>
        /// Hull strength. Base is the hull def.
        /// </summary>
        HullStrength,

        /// <summary>
        /// Skill study speed. This is not a ship stat. <see cref="SpacePerkEffect.Tag"/> empty applies to every skill.
        /// A tag applies only when the skill being studied has that tag. <see cref="SpacePerkEffect.IsAbsolute"/> is ignored.
        /// </summary>
        SkillStudySpeed
    }
}
