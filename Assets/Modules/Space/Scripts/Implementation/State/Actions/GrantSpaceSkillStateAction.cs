using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Inserts one skill at level 0. This is the book: the skill becomes visible and is not yet trained.
    /// </summary>
    public sealed class GrantSpaceSkillStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _skillId;

        public GrantSpaceSkillStateAction(SpaceDefinitionsManager definitions, string skillId)
        {
            _definitions = definitions;
            _skillId = skillId;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 981);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 982);

            if (!_definitions.TryGetSkill(_skillId, out var skill) || skill == null)
                return StateActionValidationResult.Fail("Skill def was not found.", 983);

            if (skill.Disabled)
                return StateActionValidationResult.Fail("Skill is disabled.", 984);

            if (SpaceSkillLevels.FindLevel(state, _skillId) >= 0)
                return StateActionValidationResult.Fail("Skill is already known.", 985);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            if (state.Skills == null)
                state.Skills = new System.Collections.Generic.List<SpaceSkillState>();

            state.Skills.Add(new SpaceSkillState
            {
                SkillId = _skillId,
                Level = 0
            });
        }
    }
}
