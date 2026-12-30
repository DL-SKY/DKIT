using System;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Item that may be found on a level.
    /// </summary>
    [Serializable]
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeLootItemDef
    {
        /// <summary>Id of an item.</summary>
        public string Id;

        /// <summary>How often it is chosen compared to the others.</summary>
        public int Weight;

        /// <summary>The luck of the hero changes how often it is chosen.</summary>
        public bool IsRare;

        public int MinCount;
        public int MaxCount;
    }
}
