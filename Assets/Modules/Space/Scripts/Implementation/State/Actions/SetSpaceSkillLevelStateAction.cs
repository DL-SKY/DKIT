using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Sets one skill to an exact level. Adds the profile row when the skill is not known yet.
    /// The only check is that the skill def allows this level.
    /// </summary>
    public sealed class SetSpaceSkillLevelStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _skillId;
        private readonly int _level;

        public SetSpaceSkillLevelStateAction(SpaceDefinitionsManager definitions, string skillId, int level)
        {
            _definitions = definitions;
            _skillId = skillId;
            _level = level;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 1001);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 1002);

            if (!_definitions.TryGetSkill(_skillId, out var skill) || skill == null)
                return StateActionValidationResult.Fail("Skill def was not found.", 1003);

            var max = skill.Levels != null ? skill.Levels.Count : 0;
            if (_level < 0 || _level > max)
                return StateActionValidationResult.Fail("Skill level is not in the def.", 1004);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            if (state.Skills == null)
                state.Skills = new List<SpaceSkillState>();

            for (var i = 0; i < state.Skills.Count; i++)
            {
                var skill = state.Skills[i];
                if (skill == null || skill.SkillId != _skillId)
                    continue;

                skill.Level = _level;
                return;
            }

            state.Skills.Add(new SpaceSkillState
            {
                SkillId = _skillId,
                Level = _level
            });
        }
    }
}
