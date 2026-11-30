using System.Collections.Generic;
using Modules.Restrictions.Scripts.Checker.Checkers;
using Modules.Restrictions.Scripts.Core;
using Modules.Space.Scripts.Implementation.Definitions;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// Reads studied skill levels. A missing row is -1, so level 0 means the skill is known and untrained.
    /// </summary>
    public static class SpaceSkillLevels
    {
        public static int FindLevel(SpaceProfile profile, string skillId)
        {
            var skills = profile != null ? profile.Skills : null;
            if (skills == null || string.IsNullOrEmpty(skillId))
                return -1;

            for (var i = 0; i < skills.Count; i++)
            {
                var skill = skills[i];
                if (skill != null && skill.SkillId == skillId)
                    return skill.Level;
            }

            return -1;
        }

        public static bool Allows(SpaceProfile profile, IReadOnlyList<Restriction> restrictions)
        {
            if (restrictions == null || restrictions.Count == 0)
                return true;

            for (var i = 0; i < restrictions.Count; i++)
            {
                if (!AllowsOne(profile, restrictions[i]))
                    return false;
            }

            return true;
        }

        public static bool AllowsOne(SpaceProfile profile, Restriction restriction)
        {
            if (restriction == null || restriction.Type != RestrictionType.SpaceSkillLevel)
                return false;

            var skillId = restriction.StringValues != null && restriction.StringValues.Count > 0
                ? restriction.StringValues[0]
                : null;
            if (string.IsNullOrEmpty(skillId) || restriction.IntValues == null || restriction.IntValues.Count == 0)
                return false;

            return CompareRestrictionStaticChecker.Check(FindLevel(profile, skillId), restriction.IntValues[0], restriction.CompareOptions);
        }

        public static int StartingLevel(SpaceSkillsSettingsDef settings, SpaceSkillDef skill)
        {
            if (skill == null || skill.Disabled)
                return -1;

            var initial = settings != null && settings.InitialLevel > 0 ? settings.InitialLevel : 0;
            var bonus = Bonus(settings, skill.Id);
            if (skill.Hidden && bonus <= 0)
                return -1;

            var max = skill.Levels != null ? skill.Levels.Count : 0;
            var level = initial + bonus;
            if (level < 0)
                level = 0;

            if (level > max)
                level = max;

            return level;
        }

        public static int Bonus(SpaceSkillsSettingsDef settings, string skillId)
        {
            var bonusLevels = settings != null ? settings.BonusLevels : null;
            if (bonusLevels == null || string.IsNullOrEmpty(skillId))
                return 0;

            var bonus = 0;
            for (var i = 0; i < bonusLevels.Count; i++)
            {
                var entry = bonusLevels[i];
                if (entry != null && entry.SkillId == skillId && entry.Levels > 0)
                    bonus += entry.Levels;
            }

            return bonus;
        }
    }
}
