using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Raises a known skill by one level when the next level's restrictions pass.
    /// </summary>
    public sealed class StudySpaceSkillStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _skillId;

        public StudySpaceSkillStateAction(SpaceDefinitionsManager definitions, string skillId)
        {
            _definitions = definitions;
            _skillId = skillId;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 991);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 992);

            if (!_definitions.TryGetSkill(_skillId, out var skill) || skill == null)
                return StateActionValidationResult.Fail("Skill def was not found.", 993);

            if (skill.Disabled)
                return StateActionValidationResult.Fail("Skill is disabled.", 994);

            var level = SpaceSkillLevels.FindLevel(state, _skillId);
            if (level < 0)
                return StateActionValidationResult.Fail("Skill is not known.", 995);

            var max = skill.Levels != null ? skill.Levels.Count : 0;
            if (level >= max)
                return StateActionValidationResult.Fail("Skill is already at its last level.", 996);

            var next = skill.Levels[level];
            if (next == null || !SpaceSkillLevels.Allows(state, next.Restrictions))
                return StateActionValidationResult.Fail("Skill level restrictions are not met.", 997);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            var skills = state.Skills;
            if (skills == null)
                return;

            for (var i = 0; i < skills.Count; i++)
            {
                var skill = skills[i];
                if (skill == null || skill.SkillId != _skillId)
                    continue;

                skill.Level += 1;
                return;
            }
        }
    }
}
