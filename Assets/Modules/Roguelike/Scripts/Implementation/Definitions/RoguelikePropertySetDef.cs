using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Which kinds of properties a found item gets together.
    /// </summary>
    [Serializable]
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikePropertySetDef
    {
        /// <summary>How often it is chosen compared to the others.</summary>
        public int Weight;

        /// <summary>One property for every record.</summary>
        public List<RoguelikePropertyKind> Kinds;
    }
}
