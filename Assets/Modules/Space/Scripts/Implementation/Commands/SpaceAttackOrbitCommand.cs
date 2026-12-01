using Modules.Space.Scripts.Implementation.Session;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// Orbits at the shortest range of the weapons fitted on the player's ship.
    /// </summary>
    public sealed class SpaceAttackOrbitCommand : SpaceCommand
    {
        public SpaceAttackOrbitCommand(string sourceId) : base(sourceId)
        {
        }

        public override void Execute(SpaceSessionHost session, string markerKey)
        {
            if (session == null)
                return;

            session.TryAttackOrbit(markerKey);
        }
    }
}
