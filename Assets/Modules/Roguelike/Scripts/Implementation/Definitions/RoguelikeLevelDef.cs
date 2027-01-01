using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Settings of a generated level. Every field is required: a record without one of them does not load.
    /// The seed is not stored here, it comes at runtime.
    /// </summary>
    public sealed class RoguelikeLevelDef : AbstractDefinition
    {
        /// <summary>
        /// Look of the level: id of a <see cref="RoguelikeLevelStyleDef"/>. It does not affect generation.
        /// </summary>
        [JsonProperty(Required = Required.Always)]
        public string Style;

        /// <summary>The start, the finals and the rooms between them, but not corridor rooms.</summary>
        [JsonProperty(Required = Required.Always)]
        public int RoomCount;

        /// <summary>Rooms with a way to the next level.</summary>
        [JsonProperty(Required = Required.Always)]
        public int FinalRoomCount;

        /// <summary>How many times one normal, final or corridor room may be used on the level.</summary>
        [JsonProperty(Required = Required.Always)]
        public int MaxRoomCopies;

        /// <summary>Percent of links made with a corridor room instead of an empty corridor, when it fits.</summary>
        [JsonProperty(Required = Required.Always)]
        public int CorridorRoomChance;

        /// <summary>Percent for a secret wall to open into a secret room, when the room fits.</summary>
        [JsonProperty(Required = Required.Always)]
        public int SecretRoomChance;

        /// <summary>Ids of allowed rooms. A treasure or a trader room may appear only when it is listed.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Rooms;

        /// <summary>Enemies on the level. Fewer when the rooms have fewer places for them.</summary>
        [JsonProperty(Required = Required.Always)]
        public int EnemyCount;

        [JsonProperty(Required = Required.Always)]
        public List<RoguelikeLevelEnemyDef> Enemies;

        [JsonProperty(Required = Required.Always)]
        public RoguelikeLootDef Loot;
    }
}
