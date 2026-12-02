using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Session;
using Modules.Space.Scripts.Implementation.State;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// Runtime gates for a command button. The def lists still decide the marker type and relation.
    /// A command that needs a live condition is refused here, so the circle does not create its button.
    /// </summary>
    public static class SpaceCommandAvailability
    {
        public static bool Allows(
            SpaceCommandDef command,
            SpaceDefinitionsManager definitions,
            SpacePlayerShipState ship,
            int slotIndex,
            SpaceSessionHost session)
        {
            if (command == null)
                return false;

            switch (command.CommandType)
            {
                case SpaceCommandType.AttackOrbit:
                    return SpaceFittedStats.TryAttackGap(definitions, ship, out _);
                case SpaceCommandType.CancelAttack:
                    return session != null && session.IsWeaponAttacking(slotIndex);
                default:
                    return true;
            }
        }
    }
}
