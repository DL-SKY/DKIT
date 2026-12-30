using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Result of a command. The scene plays it after the state has changed.
    /// </summary>
    public readonly struct RoguelikeHeroMove
    {
        public readonly RoguelikeHeroMoveKind Kind;

        /// <summary>Cell after the move.</summary>
        public readonly Vector2Int Cell;

        /// <summary>Look direction after the move.</summary>
        public readonly RoguelikeDirection Facing;

        /// <summary>Where the hero steps or tries to step. For a turn it is the new look direction.</summary>
        public readonly RoguelikeDirection Way;

        public RoguelikeHeroMove(RoguelikeHeroMoveKind kind, Vector2Int cell, RoguelikeDirection facing, RoguelikeDirection way)
        {
            Kind = kind;
            Cell = cell;
            Facing = facing;
            Way = way;
        }
    }
}
