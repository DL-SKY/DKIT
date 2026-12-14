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
        /// Weapon damage. Amounts live on the charge. The sheet still passes a zero base.
        /// </summary>
        WeaponDamage,

        /// <summary>
        /// Weapon range in meters. Base is the fitted weapon size row.
        /// </summary>
        WeaponRange,

        /// <summary>
        /// Shots per second. Base is the size row's thousandths divided by 1000, not rounded.
        /// </summary>
        WeaponRate,

        /// <summary>
        /// Shield points. Base is the one fitted shield module. No fitted shield leaves the stat at zero and ignores perks.
        /// </summary>
        Shield,

        /// <summary>
        /// Milliseconds after shield damage before recharge starts. Base is the fitted shield. No fitted shield leaves it at zero.
        /// </summary>
        ShieldRechargeDelay,

        /// <summary>
        /// Shield points restored per second after the delay. Base is the fitted shield. No fitted shield leaves it at zero.
        /// </summary>
        ShieldRechargeRate,

        /// <summary>
        /// Hull strength. Base is the hull def.
        /// </summary>
        HullStrength,

        /// <summary>
        /// Cargo cells. Base is the hull def. The hold uses the scaled result rounded up.
        /// </summary>
        CargoCells,

        /// <summary>
        /// Skill study speed. This is not a ship stat. <see cref="SpacePerkEffect.Tag"/> empty applies to every skill.
        /// A tag applies only when the skill being studied has that tag. <see cref="SpacePerkEffect.IsAbsolute"/> is ignored.
        /// </summary>
        SkillStudySpeed
    }
}
