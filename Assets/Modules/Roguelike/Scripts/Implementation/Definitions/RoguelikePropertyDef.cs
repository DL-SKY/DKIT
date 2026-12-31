using System.Collections.Generic;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Property that a found item may have. It works while the item is worn, even when the player does not know it yet.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikePropertyDef : RoguelikeBonusDef
    {
        /// <summary>Localization key. The numbers are described by themselves.</summary>
        public string Name;

        public RoguelikePropertyKind Kind;

        /// <summary>How often it is chosen compared to the others of the same kind.</summary>
        public int Weight;

        /// <summary>An item never has two properties of one group: they would only cancel or repeat each other.</summary>
        public string Group;

        /// <summary>Types of items that may have it. Empty for everything that is worn.</summary>
        public List<RoguelikeItemType> ItemTypes;
    }
}
