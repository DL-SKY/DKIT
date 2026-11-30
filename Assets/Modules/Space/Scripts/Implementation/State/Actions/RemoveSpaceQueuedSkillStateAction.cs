using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Queues;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Drops one skill from the skill queue. Study time already spent on that row is discarded.
    /// When the removed row was first, the next row starts at <see cref="_nowUnixMs"/>.
    /// </summary>
    public sealed class RemoveSpaceQueuedSkillStateAction : StateActionBase<SpaceProfile>
    {
        private readonly string _skillId;
        private readonly long _nowUnixMs;

        public RemoveSpaceQueuedSkillStateAction(string skillId, long nowUnixMs)
        {
            _skillId = skillId;
            _nowUnixMs = nowUnixMs;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 1051);

            if (_nowUnixMs < 0)
                return StateActionValidationResult.Fail("Queue time is invalid.", 1052);

            if (!SpaceProfileQueues.TryGet(state, SpaceQueueIds.SKILL, out var queue))
                return StateActionValidationResult.Fail("Skill queue was not found.", 1053);

            if (Find(queue.Rows, _skillId) < 0)
                return StateActionValidationResult.Fail("Skill is not queued.", 1054);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            SpaceProfileQueues.TryGet(state, SpaceQueueIds.SKILL, out var queue);
            var index = Find(queue.Rows, _skillId);
            if (index < 0)
                return;

            queue.Rows.RemoveAt(index);
            if (index != 0 || queue.Rows.Count == 0)
                return;

            var next = queue.Rows[0];
            if (next != null && next.LastAdvancedUnixMs <= 0)
                SpaceStudyClock.StartRow(next, _nowUnixMs);
        }

        private static int Find(List<SpaceQueueRow> rows, string skillId)
        {
            if (rows == null || string.IsNullOrEmpty(skillId))
                return -1;

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row != null && row.TargetId == skillId)
                    return i;
            }

            return -1;
        }
    }
}
