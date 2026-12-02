using Modules.Space.Scripts.Implementation.Session;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// Starts a cargo reload on the gun that offered the button.
    /// </summary>
    public sealed class SpaceReloadCommand : SpaceCommand
    {
        public SpaceReloadCommand(string sourceId) : base(sourceId)
        {
        }

        public override void Execute(SpaceSessionHost session, string markerKey)
        {
            if (session == null)
                return;

            session.TryReloadWeapons(SlotIndex);
        }
    }
}
