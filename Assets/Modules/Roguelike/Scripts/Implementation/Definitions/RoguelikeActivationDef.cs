using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Behavior of a worn item on its button. Damage and healing stay in the blocks of the item.
    /// </summary>
    public sealed class RoguelikeActivationDef
    {
        [JsonProperty(Required = Required.Always)]
        public RoguelikeActivationKind Kind;

        /// <summary>Only for <see cref="RoguelikeActivationKind.Guard"/>.</summary>
        public int ArmorClass;
    }
}
