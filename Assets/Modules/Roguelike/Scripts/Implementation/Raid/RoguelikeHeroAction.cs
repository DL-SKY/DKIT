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

        public RoguelikeHeroAction(RoguelikeHeroCommand command, int targetId = 0, string skillId = null, string itemUid = null)
        {
            Command = command;
            TargetId = targetId;
            SkillId = skillId;
            ItemUid = itemUid;
        }

        public static implicit operator RoguelikeHeroAction(RoguelikeHeroCommand command)
        {
            return new RoguelikeHeroAction(command);
        }
    }
}
