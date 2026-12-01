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
        /// Fills every fitted gun from cargo. Shown on the player's own ship.
        /// </summary>
        Reload,

        /// <summary>
        /// Aims every fitted gun at the clicked ship.
        /// </summary>
        Attack,

        /// <summary>
        /// Clears the gun target. The guns return to the nose on their own.
        /// </summary>
        CancelAttack,

        /// <summary>
        /// Orbits at the shortest fitted weapon range. Hidden when the ship has no weapon.
        /// </summary>
        AttackOrbit
    }
}
