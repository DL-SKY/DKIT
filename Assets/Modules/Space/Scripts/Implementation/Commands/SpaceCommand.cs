using Modules.Space.Scripts.Implementation.Session;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// One issued command. <see cref="SourceId"/> is the hull or module def that granted it.
    /// <see cref="Execute"/> writes the intent into the sector world.
    /// </summary>
    public abstract class SpaceCommand
    {
        protected SpaceCommand(string sourceId)
        {
            SourceId = sourceId ?? string.Empty;
            SlotIndex = -1;
        }

        public string SourceId { get; }

        /// <summary>
        /// Socket of the fitted module that offered this button. -1 is a hull command or a shared module command.
        /// </summary>
        public int SlotIndex { get; private set; }

        public void BindSlot(int slotIndex)
        {
            SlotIndex = slotIndex;
        }

        public abstract void Execute(SpaceSessionHost session, string markerKey);
    }
}
