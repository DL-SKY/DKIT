using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Item of a character. What can be worn or held has slots, the rest stays in the backpack.
    /// </summary>
    public sealed class RoguelikeItemDef : AbstractDefinition
    {
        [JsonProperty(Required = Required.Always)]
        public RoguelikeItemType Type;

        /// <summary>Localization key of what the player calls it.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Name;

        /// <summary>How many equal items take one cell of the backpack.</summary>
        [JsonProperty(Required = Required.Always)]
        public int StackSize;

        /// <summary>Slots of any of these types fit the item. Empty when it is not worn.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<RoguelikeSlotType> SlotTypes;

        /// <summary>How many slots the item takes at once, 2 for a two-handed one.</summary>
        [JsonProperty(Required = Required.Always)]
        public int SlotCount;

        /// <summary>Bonus to the armor class of the owner.</summary>
        [JsonProperty(Required = Required.Always)]
        public int ArmorClass;

        /// <summary>Only weapons have it.</summary>
        public RoguelikeWeaponDef Weapon;

        /// <summary>Only potions have it.</summary>
        public RoguelikePotionDef Potion;

        /// <summary>What using the item does: a worn one by its button, a potion from the inventory. Null when it cannot be used.</summary>
        public RoguelikeActivationDef Activation;

        /// <summary>Picture for the inventory and the floor, a path from a Resources folder without an extension.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Sprite;

        /// <summary>
        /// How the hero sees the item in the own hand: a prefab with RoguelikeHeldItemView, a path from a Resources folder without an extension.
        /// Only items for a hand have it.
        /// </summary>
        public string HandPrefab;

        [JsonProperty(Required = Required.Always)]
        public int Price;
    }
}
