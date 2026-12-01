using Modules.Space.Scripts.Implementation.Definitions;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// One occupied cargo cell. <see cref="ItemType"/> selects the catalog, <see cref="DefId"/> the record.
    /// </summary>
    public sealed class SpaceCargoStack
    {
        public SpaceCargoItemType ItemType;
        public string DefId;
        public int Count;
    }
}
