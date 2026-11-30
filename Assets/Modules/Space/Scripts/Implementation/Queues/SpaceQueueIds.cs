using System.Collections.Generic;

namespace Modules.Space.Scripts.Implementation.Queues
{
    public static class SpaceQueueIds
    {
        public const string SKILL = "skill";
        public const string BLUEPRINT_IMPROVEMENT = "blueprint_improvement";
        public const string DISASSEMBLY = "disassembly";
        public const string BLUEPRINT_ATTEMPT = "blueprint_attempt";
        public const string PRODUCTION = "production";

        public const int FREE_MAX_COUNT = 1;

        public static readonly string[] ALL =
        {
            SKILL,
            BLUEPRINT_IMPROVEMENT,
            DISASSEMBLY,
            BLUEPRINT_ATTEMPT,
            PRODUCTION
        };

        public static bool AllowsParallel(SpaceQueueType type)
        {
            return type == SpaceQueueType.Production
                || type == SpaceQueueType.BlueprintImprovement
                || type == SpaceQueueType.BlueprintAttempt;
        }

        public static bool TryGetDefaultId(SpaceQueueType type, out string queueId)
        {
            switch (type)
            {
                case SpaceQueueType.Skill:
                    queueId = SKILL;
                    return true;
                case SpaceQueueType.BlueprintImprovement:
                    queueId = BLUEPRINT_IMPROVEMENT;
                    return true;
                case SpaceQueueType.Disassembly:
                    queueId = DISASSEMBLY;
                    return true;
                case SpaceQueueType.BlueprintAttempt:
                    queueId = BLUEPRINT_ATTEMPT;
                    return true;
                case SpaceQueueType.Production:
                    queueId = PRODUCTION;
                    return true;
                default:
                    queueId = null;
                    return false;
            }
        }

        public static string NextParallelId(IReadOnlyList<SpaceQueueState> queues, SpaceQueueType type)
        {
            if (!TryGetDefaultId(type, out var root))
                return null;

            var index = 2;
            while (ContainsId(queues, root + "-" + index))
                index++;

            return root + "-" + index;
        }

        private static bool ContainsId(IReadOnlyList<SpaceQueueState> queues, string queueId)
        {
            if (queues == null)
                return false;

            for (var i = 0; i < queues.Count; i++)
            {
                var queue = queues[i];
                if (queue != null && queue.Id == queueId)
                    return true;
            }

            return false;
        }

        public static bool TryGetType(string queueId, out SpaceQueueType type)
        {
            switch (queueId)
            {
                case SKILL:
                    type = SpaceQueueType.Skill;
                    return true;
                case BLUEPRINT_IMPROVEMENT:
                    type = SpaceQueueType.BlueprintImprovement;
                    return true;
                case DISASSEMBLY:
                    type = SpaceQueueType.Disassembly;
                    return true;
                case BLUEPRINT_ATTEMPT:
                    type = SpaceQueueType.BlueprintAttempt;
                    return true;
                case PRODUCTION:
                    type = SpaceQueueType.Production;
                    return true;
                default:
                    type = default;
                    return false;
            }
        }
    }
}
