namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// What a <see cref="SpaceCommandDef"/> does when its button is pressed.
    /// <see cref="None"/> changes nothing in the sector world.
    /// </summary>
    public enum SpaceCommandType
    {
        None,
        Approach,
        Stop,
        HoldPosition,
        HoldOrbit,

        /// <summary>
        /// Fills the one gun that offered the button from cargo. Shown on the player's own ship.
        /// </summary>
        Reload,

        /// <summary>
        /// Aims this gun at the clicked ship. Hidden on the ship this gun is already shooting.
        /// </summary>
        Attack,

        /// <summary>
        /// Clears this gun's target. Shown only on the ship this gun is shooting.
        /// </summary>
        CancelAttack,

        /// <summary>
        /// Orbits at the shortest fitted weapon range. Shown on the same markers as <see cref="Attack"/>.
        /// Hidden when the ship has no weapon.
        /// </summary>
        AttackOrbit,

        /// <summary>
        /// Drops every flight and weapon order. Shown on the player's own ship.
        /// </summary>
        CancelAll,

        /// <summary>
        /// Opens a wreck or container inside loot range. Farther away, approaches to contact.
        /// </summary>
        Loot
    }
}
