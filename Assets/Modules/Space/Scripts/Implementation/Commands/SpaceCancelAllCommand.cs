using Modules.Space.Scripts.Implementation.Session;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// Stops the ship and clears every gun target. Guns return to the nose on their own.
    /// </summary>
    public sealed class SpaceCancelAllCommand : SpaceCommand
    {
        public SpaceCancelAllCommand(string sourceId) : base(sourceId)
        {
        }

        public override void Execute(SpaceSessionHost session, string markerKey)
        {
            if (session == null)
                return;

            session.TryCancelAllOrders();
        }
    }
}
