using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Inserts missing public skills at the starting level from <see cref="SpaceSkillsSettingsDef"/>.
    /// Does not raise a skill the player already has, and does not remove a disabled skill.
    /// </summary>
    public sealed class EnsureSpaceSkillsStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;

        public EnsureSpaceSkillsStateAction(SpaceDefinitionsManager definitions)
        {
            _definitions = definitions;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 971);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 972);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            if (state.Skills == null)
                state.Skills = new List<SpaceSkillState>();

            state.Skills = KeepKnown(state.Skills);
            var skills = _definitions.Skills;
            if (skills == null)
                return;

            foreach (var pair in skills)
            {
                var skill = pair.Value;
                if (skill == null || string.IsNullOrEmpty(pair.Key))
                    continue;

                if (Find(state.Skills, pair.Key) != null)
                    continue;

                var level = SpaceSkillLevels.StartingLevel(_definitions.SkillsSettings, skill);
                if (level < 0)
                    continue;

                state.Skills.Add(new SpaceSkillState
                {
                    SkillId = pair.Key,
                    Level = level
                });
            }
        }

        private static List<SpaceSkillState> KeepKnown(List<SpaceSkillState> skills)
        {
            var kept = new List<SpaceSkillState>();
            for (var i = 0; i < skills.Count; i++)
            {
                var skill = skills[i];
                if (skill == null || string.IsNullOrEmpty(skill.SkillId) || Find(kept, skill.SkillId) != null)
                    continue;

                if (skill.Level < 0)
                    skill.Level = 0;

                kept.Add(skill);
            }

            return kept;
        }

        private static SpaceSkillState Find(List<SpaceSkillState> skills, string skillId)
        {
            for (var i = 0; i < skills.Count; i++)
            {
                var skill = skills[i];
                if (skill != null && skill.SkillId == skillId)
                    return skill;
            }

            return null;
        }
    }
}
