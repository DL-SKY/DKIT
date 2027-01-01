namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// A command together with what it needs: the skill and the chosen enemy.
    /// </summary>
    public readonly struct RoguelikeHeroAction
    {
        public readonly RoguelikeHeroCommand Command;

        /// <summary>See <see cref="State.RoguelikeEnemyState.Id"/>. Zero means the nearest one.</summary>
        public readonly int TargetId;

        /// <summary>Only for <see cref="RoguelikeHeroCommand.UseSkill"/>.</summary>
        public readonly string SkillId;

        /// <summary>Only for commands with an item. For a skill it is the worn item that gives it.</summary>
        public readonly string ItemUid;

        /// <summary>What is spent on the item: a scroll or holy water. Null means any suitable stack.</summary>
        public readonly string SourceUid;

        public RoguelikeHeroAction(RoguelikeHeroCommand command, int targetId = 0, string skillId = null, string itemUid = null, string sourceUid = null)
        {
            Command = command;
            TargetId = targetId;
            SkillId = skillId;
            ItemUid = itemUid;
            SourceUid = sourceUid;
        }

        public static implicit operator RoguelikeHeroAction(RoguelikeHeroCommand command)
        {
            return new RoguelikeHeroAction(command);
        }
    }
}
