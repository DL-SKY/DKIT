using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Choice for a new level. The options are saved, so a restart does not change them.
    /// </summary>
    public sealed class RoguelikeRewardState
    {
        /// <summary>Level of the character that gives it.</summary>
        public int Level;

        [JsonConverter(typeof(StringEnumConverter))]
        public RoguelikeRewardKind Kind;

        /// <summary>Ids of perks or names of stats. Empty until all the older choices are made.</summary>
        public List<string> Options = new List<string>();
    }
}
