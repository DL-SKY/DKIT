using System.Collections.Generic;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Names and portraits for one sex of a race. Any name goes with any portrait.
    /// </summary>
    public sealed class RoguelikeLookDef
    {
        /// <summary>Localization keys. A character keeps the text and not the key.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Names;

        /// <summary>Paths of sprites in Resources.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Portraits;
    }
}
