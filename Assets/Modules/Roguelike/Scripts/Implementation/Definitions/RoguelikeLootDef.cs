using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// What lies on a level: things on the floor and in chests.
    /// </summary>
    [Serializable]
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeLootDef
    {
        /// <summary>Things on the level without gold, the ones in chests count too. Fewer when the rooms have no places for them.</summary>
        public int MinItems;

        public int MaxItems;

        /// <summary>Always lie on the floor in the open part of the level.</summary>
        public List<string> SureItems;

        /// <summary>What the other things, chests and enemies give.</summary>
        public List<RoguelikeLootItemDef> Items;

        /// <summary>Percent for a found weapon, shield or armor to have unknown properties.</summary>
        public int PropertyChance;

        public int ChestCount;
        public int ChestItemCount;

        /// <summary>Dice and numbers like 5+2d6. Null when there is no gold in chests.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string ChestGold;

        /// <summary>Piles of gold on the floor.</summary>
        public int GoldCount;

        /// <summary>Gold in one pile, dice and numbers.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Gold;
    }
}
