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
        /// Aims the one gun that offered the button. Other guns keep their own targets.
        /// </summary>
        Attack,

        /// <summary>
        /// Clears the target of the one gun that offered the button. That gun returns to the nose.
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
        CancelAll
    }
}
