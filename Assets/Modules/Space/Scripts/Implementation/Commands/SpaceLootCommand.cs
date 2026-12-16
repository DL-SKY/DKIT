using Modules.Space.Scripts.Implementation.Session;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// Opens a wreck or container when the player is close enough.
    /// Otherwise starts the same approach-to-contact order as <see cref="SpaceApproachCommand"/>.
    /// Arrival does not open the hold.
    /// </summary>
    public sealed class SpaceLootCommand : SpaceCommand
    {
        public SpaceLootCommand(string sourceId) : base(sourceId)
        {
        }

        public override void Execute(SpaceSessionHost session, string markerKey)
        {
            if (session == null)
                return;

            session.TryLoot(markerKey);
        }
    }
}
