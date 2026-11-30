using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Queues;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// Study speed and the skill-queue clock. Speed is 1000 plus matching percent deltas.
    /// A boost whose tag does not match the skill still expires on wall time and does not change that skill's speed.
    /// </summary>
    public static class SpaceStudyClock
    {
        public const int MINIMUM_SPEED_MILLI = 1;

        public struct View
        {
            public bool Running;
            public long WorkLeftMs;
            public long WallLeftMs;
            public int SpeedMilli;
        }

        public static bool TagMatches(IReadOnlyList<string> skillTags, string requiredTag)
        {
            if (string.IsNullOrWhiteSpace(requiredTag))
                return true;

            if (skillTags == null)
                return false;

            for (var i = 0; i < skillTags.Count; i++)
            {
                if (string.Equals(skillTags[i], requiredTag, System.StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        public static int SpeedMilli(int permanentDelta, IReadOnlyList<SpaceQueueBoost> boosts, IReadOnlyList<string> skillTags, long atUnixMs)
        {
            var milli = SpacePerkMath.UNIT_MILLI + permanentDelta + BoostDelta(boosts, skillTags, atUnixMs);
            if (milli < MINIMUM_SPEED_MILLI)
                milli = MINIMUM_SPEED_MILLI;

            return milli;
        }

        public static int BoostDelta(IReadOnlyList<SpaceQueueBoost> boosts, IReadOnlyList<string> skillTags, long atUnixMs)
        {
            var sum = 0;
            if (boosts == null)
                return sum;

            for (var i = 0; i < boosts.Count; i++)
            {
                var boost = boosts[i];
                if (boost == null || boost.QueueType != SpaceQueueType.Skill || boost.ExpiresAtUnixMs <= atUnixMs)
                    continue;

                if (TagMatches(skillTags, boost.Tag))
                    sum += boost.DeltaMilli;
            }

            return sum;
        }

        public static long WallMs(long workMs, int speedMilli)
        {
            if (workMs <= 0)
                return 0;

            if (speedMilli < MINIMUM_SPEED_MILLI)
                speedMilli = MINIMUM_SPEED_MILLI;

            if (workMs > long.MaxValue / SpacePerkMath.UNIT_MILLI)
                workMs = long.MaxValue / SpacePerkMath.UNIT_MILLI;

            return (workMs * SpacePerkMath.UNIT_MILLI + speedMilli - 1L) / speedMilli;
        }

        public static long ConsumedWork(long deltaMs, int speedMilli)
        {
            if (deltaMs <= 0)
                return 0;

            if (speedMilli < MINIMUM_SPEED_MILLI)
                speedMilli = MINIMUM_SPEED_MILLI;

            if (deltaMs > long.MaxValue / speedMilli)
                deltaMs = long.MaxValue / speedMilli;

            return deltaMs * speedMilli / SpacePerkMath.UNIT_MILLI;
        }

        public static long NextBoundary(IReadOnlyList<SpaceQueueBoost> boosts, IReadOnlyList<string> skillTags, long cursorUnixMs, long nowUnixMs)
        {
            var next = nowUnixMs;
            if (boosts == null)
                return next;

            for (var i = 0; i < boosts.Count; i++)
            {
                var boost = boosts[i];
                if (boost == null || boost.QueueType != SpaceQueueType.Skill || !TagMatches(skillTags, boost.Tag))
                    continue;

                if (boost.ExpiresAtUnixMs > cursorUnixMs && boost.ExpiresAtUnixMs < next)
                    next = boost.ExpiresAtUnixMs;
            }

            return next;
        }

        public static void ApplyUntil(
            ref long workLeftMs,
            ref long cursorUnixMs,
            long nowUnixMs,
            int permanentDelta,
            IReadOnlyList<SpaceQueueBoost> boosts,
            IReadOnlyList<string> skillTags,
            out bool finished,
            out long finishedAtUnixMs)
        {
            finished = false;
            finishedAtUnixMs = cursorUnixMs;
            if (workLeftMs <= 0)
            {
                finished = true;
                return;
            }

            var guard = 0;
            while (workLeftMs > 0 && cursorUnixMs < nowUnixMs && guard++ < 64)
            {
                var end = NextBoundary(boosts, skillTags, cursorUnixMs, nowUnixMs);
                var speed = SpeedMilli(permanentDelta, boosts, skillTags, cursorUnixMs);
                var dt = end - cursorUnixMs;
                if (dt <= 0)
                    return;

                var needed = WallMs(workLeftMs, speed);
                if (needed <= dt)
                {
                    cursorUnixMs += needed;
                    workLeftMs = 0;
                    finished = true;
                    finishedAtUnixMs = cursorUnixMs;
                    return;
                }

                var consumed = ConsumedWork(dt, speed);
                if (consumed > workLeftMs)
                    consumed = workLeftMs;

                workLeftMs -= consumed;
                cursorUnixMs = end;
            }
        }

        public static int PermanentDelta(SpaceDefinitionsManager definitions, SpaceProfile profile, IReadOnlyList<string> skillTags)
        {
            var sum = 0;
            if (definitions == null)
                return sum;

            var ship = profile != null ? profile.ActiveShip() : null;
            SpaceHullDef hull = null;
            if (ship != null)
                definitions.TryGetHull(ship.HullId, out hull);

            sum += SumPerkIds(definitions, hull != null ? hull.PerkIds : null, skillTags);
            var skills = profile != null ? profile.Skills : null;
            if (skills == null)
                return sum;

            for (var i = 0; i < skills.Count; i++)
            {
                var state = skills[i];
                if (state == null || state.Level <= 0 || !definitions.TryGetSkill(state.SkillId, out var skill) || skill == null || skill.Disabled)
                    continue;

                var levels = skill.Levels;
                if (levels == null)
                    continue;

                var reached = state.Level < levels.Count ? state.Level : levels.Count;
                for (var levelIndex = 0; levelIndex < reached; levelIndex++)
                {
                    var level = levels[levelIndex];
                    if (level != null)
                        sum += SumPerkIds(definitions, level.PerkIds, skillTags);
                }
            }

            return sum;
        }

        public static void Advance(SpaceProfile profile, SpaceDefinitionsManager definitions, long nowUnixMs)
        {
            var queues = profile != null ? profile.Queues : null;
            if (queues == null || definitions == null || nowUnixMs < 0)
                return;

            for (var i = 0; i < queues.Count; i++)
            {
                var queue = queues[i];
                if (queue != null && queue.Type == SpaceQueueType.Skill)
                    AdvanceQueue(profile, definitions, queue, nowUnixMs);
            }

            DropExpired(profile, nowUnixMs);
        }

        public static bool IsDue(SpaceProfile profile, SpaceDefinitionsManager definitions, long nowUnixMs)
        {
            var queues = profile != null ? profile.Queues : null;
            if (queues == null || nowUnixMs < 0)
                return false;

            for (var i = 0; i < queues.Count; i++)
            {
                var queue = queues[i];
                var rows = queue != null ? queue.Rows : null;
                if (queue == null || queue.Type != SpaceQueueType.Skill || rows == null || rows.Count == 0 || rows[0] == null)
                    continue;

                if (definitions == null || !definitions.TryGetSkill(rows[0].TargetId, out var skill) || skill == null)
                    continue;

                if (rows[0].LastAdvancedUnixMs <= 0)
                    return true;

                var view = Predict(rows[0], definitions, profile, nowUnixMs);
                if (view.WorkLeftMs <= 0)
                    return true;
            }

            return false;
        }

        public static View Predict(SpaceQueueRow row, SpaceDefinitionsManager definitions, SpaceProfile profile, long nowUnixMs)
        {
            var view = new View();
            if (row == null)
                return view;

            var work = row.WorkLeftMs > 0 ? row.WorkLeftMs : row.BaseTimeMs;
            var tags = TagsOf(definitions, row.TargetId);
            var permanent = PermanentDelta(definitions, profile, tags);
            var boosts = profile != null ? profile.Boosts : null;
            if (row.LastAdvancedUnixMs <= 0)
            {
                var waitingSpeed = SpeedMilli(permanent, boosts, tags, nowUnixMs);
                view.WorkLeftMs = work;
                view.WallLeftMs = WallMs(work, waitingSpeed);
                view.SpeedMilli = waitingSpeed;
                return view;
            }

            var cursor = row.LastAdvancedUnixMs;
            ApplyUntil(ref work, ref cursor, nowUnixMs, permanent, boosts, tags, out _, out _);
            var speed = SpeedMilli(permanent, boosts, tags, nowUnixMs);
            view.Running = true;
            view.WorkLeftMs = work;
            view.SpeedMilli = speed;
            view.WallLeftMs = work <= 0 ? 0 : ForwardWall(work, nowUnixMs, permanent, boosts, tags);
            return view;
        }

        public static bool CheckSamples()
        {
            var weapon = new List<string> { "weapon" };
            var navigation = new List<string> { "navigation" };
            var boosts = new List<SpaceQueueBoost>
            {
                new SpaceQueueBoost
                {
                    QueueType = SpaceQueueType.Skill,
                    Tag = "navigation",
                    DeltaMilli = 200,
                    ExpiresAtUnixMs = 11000
                }
            };

            if (SpeedMilli(0, boosts, weapon, 1000) != 1000)
                return false;

            if (SpeedMilli(100, boosts, navigation, 1000) != 1300)
                return false;

            if (SpeedMilli(100, boosts, navigation, 11000) != 1100)
                return false;

            if (ConsumedWork(10000, 1300) != 13000)
                return false;

            if (WallMs(60000, 1300) != 46154)
                return false;

            if (WallMs(47000, 1100) != 42728)
                return false;

            long weaponWork = 60000;
            long weaponCursor = 1000;
            ApplyUntil(ref weaponWork, ref weaponCursor, 11000, 0, boosts, weapon, out var weaponFinished, out _);
            if (weaponFinished || weaponWork != 50000 || weaponCursor != 11000)
                return false;

            long navigationWork = 60000;
            long navigationCursor = 1000;
            ApplyUntil(ref navigationWork, ref navigationCursor, 11000, 100, boosts, navigation, out var navigationFinished, out _);
            if (navigationFinished || navigationWork != 47000 || navigationCursor != 11000)
                return false;

            ApplyUntil(ref navigationWork, ref navigationCursor, 11000 + 42728, 100, boosts, navigation, out navigationFinished, out var finishedAt);
            if (!navigationFinished || navigationWork != 0 || finishedAt != 11000 + 42728)
                return false;

            var openBoost = new List<SpaceQueueBoost>
            {
                new SpaceQueueBoost
                {
                    QueueType = SpaceQueueType.Skill,
                    Tag = "",
                    DeltaMilli = 200,
                    ExpiresAtUnixMs = 50000
                }
            };
            if (SpeedMilli(0, openBoost, weapon, 1000) != 1200)
                return false;

            return true;
        }

        private static long ForwardWall(long workLeftMs, long nowUnixMs, int permanentDelta, IReadOnlyList<SpaceQueueBoost> boosts, IReadOnlyList<string> skillTags)
        {
            var work = workLeftMs;
            var cursor = nowUnixMs;
            var wall = 0L;
            var guard = 0;
            while (work > 0 && guard++ < 64)
            {
                var expiry = NextExpiry(boosts, skillTags, cursor);
                var speed = SpeedMilli(permanentDelta, boosts, skillTags, cursor);
                var needed = WallMs(work, speed);
                if (expiry == long.MaxValue || cursor > long.MaxValue - needed || cursor + needed <= expiry)
                    return wall + needed;

                var dt = expiry - cursor;
                var consumed = ConsumedWork(dt, speed);
                if (consumed <= 0)
                    return wall + needed;

                if (consumed > work)
                    consumed = work;

                work -= consumed;
                wall += dt;
                cursor = expiry;
            }

            return wall;
        }

        private static long NextExpiry(IReadOnlyList<SpaceQueueBoost> boosts, IReadOnlyList<string> skillTags, long cursorUnixMs)
        {
            var next = long.MaxValue;
            if (boosts == null)
                return next;

            for (var i = 0; i < boosts.Count; i++)
            {
                var boost = boosts[i];
                if (boost == null || boost.QueueType != SpaceQueueType.Skill || !TagMatches(skillTags, boost.Tag))
                    continue;

                if (boost.ExpiresAtUnixMs > cursorUnixMs && boost.ExpiresAtUnixMs < next)
                    next = boost.ExpiresAtUnixMs;
            }

            return next;
        }

        private static void AdvanceQueue(SpaceProfile profile, SpaceDefinitionsManager definitions, SpaceQueueState queue, long nowUnixMs)
        {
            if (queue.Rows == null)
                queue.Rows = new List<SpaceQueueRow>();

            var guard = 0;
            while (queue.Rows.Count > 0 && guard++ < 32)
            {
                var row = queue.Rows[0];
                if (row == null)
                {
                    queue.Rows.RemoveAt(0);
                    continue;
                }

                if (!definitions.TryGetSkill(row.TargetId, out var skill) || skill == null)
                    return;

                if (row.LastAdvancedUnixMs <= 0)
                {
                    StartRow(row, nowUnixMs);
                    return;
                }

                if (row.LastAdvancedUnixMs >= nowUnixMs)
                    return;

                if (row.WorkLeftMs <= 0)
                    row.WorkLeftMs = row.BaseTimeMs;

                var tags = skill.Tags;
                var permanent = PermanentDelta(definitions, profile, tags);
                var work = row.WorkLeftMs;
                var cursor = row.LastAdvancedUnixMs;
                ApplyUntil(ref work, ref cursor, nowUnixMs, permanent, profile.Boosts, tags, out var finished, out var finishedAt);
                row.WorkLeftMs = work;
                row.LastAdvancedUnixMs = cursor;
                if (!finished)
                    return;

                Raise(profile, row, skill);
                queue.Rows.RemoveAt(0);
                if (queue.Rows.Count > 0 && queue.Rows[0] != null && queue.Rows[0].LastAdvancedUnixMs <= 0)
                    StartRow(queue.Rows[0], finishedAt);
            }
        }

        public static void StartRow(SpaceQueueRow row, long atUnixMs)
        {
            if (row.WorkLeftMs <= 0)
                row.WorkLeftMs = row.BaseTimeMs;

            row.LastAdvancedUnixMs = atUnixMs;
            row.StartedAtUnixMs = atUnixMs;
            row.CombinedFactor = 1d;
        }

        private static void Raise(SpaceProfile profile, SpaceQueueRow row, SpaceSkillDef skillDef)
        {
            var skills = profile.Skills;
            if (skills == null || row == null || string.IsNullOrEmpty(row.TargetId))
                return;

            var max = skillDef != null && skillDef.Levels != null ? skillDef.Levels.Count : 0;
            var target = row.Level;
            if (target > max)
                target = max;

            for (var i = 0; i < skills.Count; i++)
            {
                var skill = skills[i];
                if (skill == null || skill.SkillId != row.TargetId)
                    continue;

                if (skill.Level < target)
                    skill.Level = target;

                return;
            }
        }

        private static void DropExpired(SpaceProfile profile, long nowUnixMs)
        {
            var boosts = profile.Boosts;
            if (boosts == null)
                return;

            for (var i = boosts.Count - 1; i >= 0; i--)
            {
                var boost = boosts[i];
                if (boost == null || boost.ExpiresAtUnixMs <= nowUnixMs)
                    boosts.RemoveAt(i);
            }
        }

        private static int SumPerkIds(SpaceDefinitionsManager definitions, List<string> ids, IReadOnlyList<string> skillTags)
        {
            var sum = 0;
            if (ids == null)
                return sum;

            for (var i = 0; i < ids.Count; i++)
            {
                if (!definitions.TryGetPerk(ids[i], out var perk) || perk == null || perk.Effects == null)
                    continue;

                for (var effectIndex = 0; effectIndex < perk.Effects.Count; effectIndex++)
                {
                    var effect = perk.Effects[effectIndex];
                    if (effect == null || effect.Stat != SpacePerkStat.SkillStudySpeed || effect.IsAbsolute)
                        continue;

                    if (TagMatches(skillTags, effect.Tag))
                        sum += effect.DeltaMilli;
                }
            }

            return sum;
        }

        private static List<string> TagsOf(SpaceDefinitionsManager definitions, string skillId)
        {
            if (definitions != null && definitions.TryGetSkill(skillId, out var skill) && skill != null)
                return skill.Tags;

            return null;
        }
    }
}
