using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeStartingItemDef
    {
        /// <summary>Id of an item.</summary>
        public string Id;

        /// <summary>More than one only for items that are kept in a stack.</summary>
        public int Count;
    }
}
