using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Race of a character. It decides which equipment slots exist and how a new character is named and looks.
    /// </summary>
    public sealed class RoguelikeRaceDef : AbstractDefinition
    {
        /// <summary>Localization key.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Name;

        /// <summary>The order matters: starting items take the first free slots.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<RoguelikeSlotDef> Slots;

        [JsonProperty(Required = Required.Always)]
        public RoguelikeLookDef Male;

        [JsonProperty(Required = Required.Always)]
        public RoguelikeLookDef Female;

        /// <summary>Ids of the perks that every character of the race has.</summary>
        [JsonProperty(Required = Required.DisallowNull)]
        public List<string> Perks = new List<string>();

        /// <summary>Ids of the skills that every character of the race knows.</summary>
        [JsonProperty(Required = Required.DisallowNull)]
        public List<string> Skills = new List<string>();

        /// <summary>Null when the sex is not known.</summary>
        public RoguelikeLookDef FindLook(RoguelikeSex sex)
        {
            return sex switch
            {
                RoguelikeSex.Male => Male,
                RoguelikeSex.Female => Female,
                _ => null,
            };
        }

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
