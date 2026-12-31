using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// One thing owned by the player. Two equal swords are two records, a stack of arrows is one.
    /// </summary>
    public sealed class RoguelikeItemState
    {
        public string Uid;

        /// <summary>Id of the item definition.</summary>
        public string ItemId;

        /// <summary>More than one only for items kept in a stack.</summary>
        public int Count = 1;

        /// <summary>
        /// Null for an ordinary item and for one from an old save. Only items that are worn have them, and these are never kept in a stack.
        /// Read them with <see cref="Characters.RoguelikeItemProperties"/>.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<RoguelikePropertyState> Properties;

        /// <summary>The same thing with another number of pieces. The copy has its own properties.</summary>
        public RoguelikeItemState Copy(string uid, int count)
        {
            return new RoguelikeItemState
            {
                Uid = uid,
                ItemId = ItemId,
                Count = count,
                Properties = Properties?
                    .Where(property => property != null)
                    .Select(property => new RoguelikePropertyState { Id = property.Id, IsKnown = property.IsKnown })
                    .ToList(),
            };
        }

        public static string CreateUid()
        {
            return Guid.NewGuid().ToString("N");
        }
    }
}
