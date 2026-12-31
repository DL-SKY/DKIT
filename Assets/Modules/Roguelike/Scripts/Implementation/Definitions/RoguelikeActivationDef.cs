using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Behavior of an item when it is used. Damage and healing stay in the blocks of the item.
    /// </summary>
    public sealed class RoguelikeActivationDef
    {
        [JsonProperty(Required = Required.Always)]
        public RoguelikeActivationKind Kind;

        /// <summary>Only for <see cref="RoguelikeActivationKind.Guard"/>.</summary>
        public int ArmorClass;

        /// <summary>Id of the skill. Only for <see cref="RoguelikeActivationKind.Skill"/>.</summary>
        public string Skill;

        /// <summary>
        /// Turns to wait after the use, instead of the cooldown of the skill itself.
        /// Only for <see cref="RoguelikeActivationKind.Skill"/>.
        /// </summary>
        public int Cooldown;
    }
}
