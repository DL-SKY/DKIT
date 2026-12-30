using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// General settings of the player. They do not affect the rules of the game.
    /// </summary>
    public sealed class RoguelikeSettingsState
    {
        /// <summary>Unknown until the player selects a language: the game follows the language of the device.</summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public SystemLanguage Language = SystemLanguage.Unknown;
    }
}
