namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Why a skill or an item cannot be used now.
    /// </summary>
    public enum RoguelikeBlockReason
    {
        /// <summary>It can be used.</summary>
        None,
        Cooldown,
        WrongWeapon,
        NoAmmo,
        NoTarget,

        /// <summary>It reaches somebody, but not the chosen enemy.</summary>
        TargetFar,

        /// <summary>There is no free cell to leap to.</summary>
        NoWay,

        /// <summary>A status holds the hero in the cell, so there is no leap.</summary>
        CannotMove,

        /// <summary>The health is already as high as the skill can raise it.</summary>
        Healthy,
    }
}
