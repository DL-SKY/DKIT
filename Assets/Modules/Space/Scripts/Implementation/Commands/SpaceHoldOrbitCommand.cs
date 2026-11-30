using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Session;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// Circles the clicked marker. The ring stands off from both spheres by the command gap.
    /// </summary>
    public sealed class SpaceHoldOrbitCommand : SpaceCommand
    {
        private readonly SpaceCommandDef _command;

        public SpaceHoldOrbitCommand(SpaceCommandDef command, string sourceId) : base(sourceId)
        {
            _command = command;
        }

        public override void Execute(SpaceSessionHost session, string markerKey)
        {
            if (_command == null || session == null)
                return;

            session.TrySetOrbit(markerKey, _command.GapMeters);
        }
    }
}
