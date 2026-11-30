using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Queues;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Appends the next level of a known skill to the skill queue. The row stores that level's TimeMs as remaining work.
    /// </summary>
    public sealed class EnqueueSpaceSkillStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _skillId;
        private readonly long _nowUnixMs;

        public EnqueueSpaceSkillStateAction(SpaceDefinitionsManager definitions, string skillId, long nowUnixMs)
        {
            _definitions = definitions;
            _skillId = skillId;
            _nowUnixMs = nowUnixMs;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 1011);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 1012);

            if (_nowUnixMs < 0)
                return StateActionValidationResult.Fail("Queue time is invalid.", 1013);

            if (!_definitions.TryGetSkill(_skillId, out var skill) || skill == null)
                return StateActionValidationResult.Fail("Skill def was not found.", 1014);

            if (skill.Disabled)
                return StateActionValidationResult.Fail("Skill is disabled.", 1015);

            var level = SpaceSkillLevels.FindLevel(state, _skillId);
            if (level < 0)
                return StateActionValidationResult.Fail("Skill is not known.", 1016);

            var max = skill.Levels != null ? skill.Levels.Count : 0;
            if (level >= max)
                return StateActionValidationResult.Fail("Skill is already at its last level.", 1017);

            var next = skill.Levels[level];
            if (next == null || next.TimeMs < SpaceQueueTime.MINIMUM_MS)
                return StateActionValidationResult.Fail("Skill level has no study time.", 1018);

            if (!SpaceSkillLevels.Allows(state, next.Restrictions))
                return StateActionValidationResult.Fail("Skill level restrictions are not met.", 1019);

            if (!SpaceProfileQueues.TryGet(state, SpaceQueueIds.SKILL, out var queue))
                return StateActionValidationResult.Fail("Skill queue was not found.", 1020);

            if (queue.Rows != null && queue.Rows.Count >= queue.MaxCount)
                return StateActionValidationResult.Fail("Queue is full.", 1021);

            if (ContainsSkill(queue.Rows, _skillId))
                return StateActionValidationResult.Fail("Skill is already queued.", 1022);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            SpaceProfileQueues.TryGet(state, SpaceQueueIds.SKILL, out var queue);
            _definitions.TryGetSkill(_skillId, out var skill);
            var level = SpaceSkillLevels.FindLevel(state, _skillId);
            var next = skill.Levels[level];
            if (queue.Rows == null)
                queue.Rows = new List<SpaceQueueRow>();

            var row = new SpaceQueueRow
            {
                Type = SpaceQueueType.Skill,
                TargetId = _skillId,
                Level = level + 1,
                BaseTimeMs = next.TimeMs,
                WorkLeftMs = next.TimeMs
            };

            if (!HasRunningRow(queue.Rows))
                SpaceStudyClock.StartRow(row, _nowUnixMs);

            queue.Rows.Add(row);
        }

        private static bool ContainsSkill(List<SpaceQueueRow> rows, string skillId)
        {
            if (rows == null)
                return false;

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row != null && row.TargetId == skillId)
                    return true;
            }

            return false;
        }

        private static bool HasRunningRow(List<SpaceQueueRow> rows)
        {
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row != null && (row.LastAdvancedUnixMs > 0 || row.StartedAtUnixMs > 0))
                    return true;
            }

            return false;
        }
    }
}
