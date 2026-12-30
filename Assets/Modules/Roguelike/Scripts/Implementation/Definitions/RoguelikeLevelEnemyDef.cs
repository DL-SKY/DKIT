using System;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Enemy that may appear on a level.
    /// </summary>
    [Serializable]
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeLevelEnemyDef
    {
        /// <summary>Id of a <see cref="RoguelikeEnemyDef"/>.</summary>
        public string Id;

        /// <summary>How often it is chosen compared to the others.</summary>
        public int Weight;
    }
}
