using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// What the hero does on a command. The scene plays it after the state has changed.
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

        /// <summary>Chosen enemy for an attack or a skill. Zero means the nearest one.</summary>
        public readonly int TargetId;

        /// <summary>Only for <see cref="RoguelikeHeroMoveKind.UseSkill"/>.</summary>
        public readonly string SkillId;

        /// <summary>Only for actions with an item. Null for an attack with the first weapon and for a skill of the hero.</summary>
        public readonly string ItemUid;

        /// <summary>What is spent on the item: a scroll or holy water. Null means any suitable stack.</summary>
        public readonly string SourceUid;

        public bool SpendsTurn => Kind != RoguelikeHeroMoveKind.Blocked && Kind != RoguelikeHeroMoveKind.Turn;

        public RoguelikeHeroMove(
            RoguelikeHeroMoveKind kind,
            Vector2Int cell,
            RoguelikeDirection facing,
            RoguelikeDirection way,
            int targetId = 0,
            string skillId = null,
            string itemUid = null,
            string sourceUid = null)
        {
            Kind = kind;
            Cell = cell;
            Facing = facing;
            Way = way;
            TargetId = targetId;
            SkillId = skillId;
            ItemUid = itemUid;
            SourceUid = sourceUid;
        }
    }
}
