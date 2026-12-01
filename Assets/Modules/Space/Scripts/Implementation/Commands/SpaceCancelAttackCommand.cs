using Modules.Space.Scripts.Implementation.Session;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// Clears the gun target. Each gun then turns back to the nose.
    /// </summary>
    public sealed class SpaceCancelAttackCommand : SpaceCommand
    {
        public SpaceCancelAttackCommand(string sourceId) : base(sourceId)
        {
        }

        public override void Execute(SpaceSessionHost session, string markerKey)
        {
            if (session == null)
                return;

            session.TryClearAttack(SlotIndex);
        }
    }
}
