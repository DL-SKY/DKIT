using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Race of a character. It decides which equipment slots exist.
    /// </summary>
    public sealed class RoguelikeRaceDef : AbstractDefinition
    {
        /// <summary>The order matters: starting items take the first free slots.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<RoguelikeSlotDef> Slots;

        /// <summary>Localization keys. A new character gets one of them.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Names;

        /// <summary>
        /// Ids of the first free slots for the item, or null when there are not enough of them.
        /// </summary>
        public List<string> FindFreeSlots(RoguelikeItemDef item, ICollection<string> occupiedSlotIds)
        {
            if (item.SlotCount < 1)
                return null;

            List<string> found = new List<string>();
            foreach (RoguelikeSlotDef slot in Slots)
            {
                if (found.Count == item.SlotCount)
                    break;

                if (slot != null && item.SlotTypes.Contains(slot.Type) && !occupiedSlotIds.Contains(slot.Id))
                    found.Add(slot.Id);
            }

            return found.Count == item.SlotCount ? found : null;
        }
    }
}
