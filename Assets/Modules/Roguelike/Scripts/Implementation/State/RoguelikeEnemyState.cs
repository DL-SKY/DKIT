using Modules.Roguelike.Scripts.Implementation.Definitions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    public sealed class RoguelikeEnemyState : RoguelikeCreatureState
    {
        /// <summary>Unique on its level.</summary>
        public int Id;

        /// <summary>Id of a <see cref="RoguelikeEnemyDef"/>.</summary>
        public string EnemyId;

        [JsonConverter(typeof(StringEnumConverter))]
        public RoguelikeEnemyMood Mood;

        /// <summary>Where the enemy goes when it no longer sees the hero.</summary>
        public RoguelikeCellState? LastSeen;

        /// <summary>Turns spent on the search in the last place.</summary>
        public int SearchCount;

        /// <summary>Turns spent behind other enemies on the way to the last place.</summary>
        public int QueueCount;

        /// <summary>Turns of the current chase, for the extra action.</summary>
        public int ChaseTurns;

        /// <summary>Actions in close combat since the last strong strike.</summary>
        public int MeleeCount;

        /// <summary>Cell of the prepared strong strike. The next action hits it.</summary>
        public RoguelikeCellState? StrikeCell;

        /// <summary>The last action in a fight was a step back.</summary>
        public bool HasRetreated;
    }
}
