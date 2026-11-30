using System.Collections.Generic;
using Newtonsoft.Json;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One socket on a hull. <see cref="SlotTypes"/> lists every module type this socket accepts.
    /// Size is the socket's size, not the hull's.
    /// </summary>
    public sealed class SpaceHullSlotDef
    {
        [JsonConverter(typeof(SpaceSlotTypeListConverter))]
        public List<SpaceSlotType> SlotTypes;

        public SpaceSizeType SizeType;
    }
}
