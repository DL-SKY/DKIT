using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Equipment slot of a race.
    /// </summary>
    public sealed class RoguelikeSlotDef
    {
        /// <summary>Unique inside the race. Saved equipment refers to it.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Id;

        [JsonProperty(Required = Required.Always)]
        public RoguelikeSlotType Type;

        /// <summary>Where the held item is seen. Required for a hand, other slots do not have it.</summary>
        public RoguelikeSlotSide Side;
    }
}
