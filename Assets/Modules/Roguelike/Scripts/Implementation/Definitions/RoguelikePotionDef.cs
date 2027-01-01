using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// What a drunk potion does. In a raid it spends a turn.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikePotionDef
    {
        /// <summary>Dice and numbers like 4+2d4. Null when the potion does not heal.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Heal;

        /// <summary>Percent taken from the rest of every cooldown. What is left is rounded down. Zero when the potion does not touch them.</summary>
        public int CooldownCut;

        /// <summary>Id of the status that the hero gets. Null when there is none.</summary>
        [JsonProperty(Required = Required.Default)]
        public string Status;

        /// <summary>Experience for the character. Only a potion with it works at home too. Zero when there is none.</summary>
        [JsonProperty(Required = Required.Default)]
        public int Experience;
    }
}
