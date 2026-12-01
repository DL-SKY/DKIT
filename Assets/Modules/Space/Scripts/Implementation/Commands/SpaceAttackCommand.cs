using Modules.Space.Scripts.Implementation.Session;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// Aims every fitted gun at the clicked marker.
    /// </summary>
    public sealed class SpaceAttackCommand : SpaceCommand
    {
        public SpaceAttackCommand(string sourceId) : base(sourceId)
        {
        }

        public override void Execute(SpaceSessionHost session, string markerKey)
        {
            if (session == null)
                return;

            session.TryAttack(markerKey, SlotIndex);
        }
    }
}
