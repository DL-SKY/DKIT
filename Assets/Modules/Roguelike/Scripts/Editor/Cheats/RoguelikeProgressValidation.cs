using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in perks and in levels of classes. Does not change them.
    /// </summary>
    public static class RoguelikeProgressValidation
    {
        public static void CheckCatalog(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            foreach (RoguelikePerkDef perk in definitions.Perks.Values)
                CheckPerk(perk, definitions, issues);
        }

        public static void CheckPerk(RoguelikePerkDef perk, RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            string prefix = "Perk '" + perk.Id + "': ";
            if (string.IsNullOrWhiteSpace(perk.Name) || string.IsNullOrWhiteSpace(perk.Description))
                issues.Add(prefix + "Name or Description is empty.");

            if (string.IsNullOrEmpty(perk.Sprite) || Resources.Load<Sprite>(perk.Sprite) == null)
                issues.Add(prefix + "Sprite '" + perk.Sprite + "' was not found in Resources.");

            if (perk.Weight < 0)
                issues.Add(prefix + "Weight must not be negative.");

            foreach (string classId in perk.Classes.Where(id => id == null || !definitions.Classes.ContainsKey(id)))
                issues.Add(prefix + "class '" + classId + "' does not exist.");

            if (perk.CooldownCut < 0)
                issues.Add(prefix + "CooldownCut must not be negative.");

            if (perk.AmmoLeftChance < 0 || perk.AmmoLeftChance > 100)
                issues.Add(prefix + "AmmoLeftChance must be from 0 to 100.");

            if (perk.CritChance < 0 || perk.CritChance > 100)
                issues.Add(prefix + "CritChance must be from 0 to 100.");

            if (perk.HealEvery < 0 || (perk.HealEvery > 0 && (perk.HealAmount < 1 || perk.HealLimit < 1 || perk.HealLimit > 100)))
                issues.Add(prefix + "a healing perk needs HealEvery and HealAmount of at least 1 and HealLimit from 1 to 100.");

            if (perk.IsEmpty() && perk.AdditionalHealthPerLevel == 0)
                issues.Add(prefix + "the perk does nothing.");
        }

        public static void CheckLevels(RoguelikeClassDef definition, RoguelikeDefinitionsManager definitions, string prefix, List<string> issues)
        {
            int previous = 0;
            HashSet<string> given = new HashSet<string>(definition.Skills.Where(id => id != null));
            for (int i = 0; i < definition.Levels.Count; i++)
            {
                RoguelikeClassLevelDef level = definition.Levels[i];
                // The list starts with the second level.
                string levelPrefix = prefix + "level " + (i + 2) + ": ";
                if (level == null)
                {
                    issues.Add(levelPrefix + "the record is empty.");
                    continue;
                }

                if (level.Experience <= previous)
                    issues.Add(levelPrefix + "Experience must be greater than on the previous level.");

                previous = level.Experience;
                CheckReward(level, definitions, given, levelPrefix, issues);
                foreach (string skillId in level.ExtraSkills ?? new List<string>())
                {
                    if (skillId == null || !definitions.Skills.ContainsKey(skillId))
                        issues.Add(levelPrefix + "extra skill '" + skillId + "' does not exist.");
                    else if (!given.Add(skillId))
                        issues.Add(levelPrefix + "extra skill '" + skillId + "' is given twice.");
                }
            }
        }

        private static void CheckReward(
            RoguelikeClassLevelDef level,
            RoguelikeDefinitionsManager definitions,
            HashSet<string> given,
            string prefix,
            List<string> issues)
        {
            if (!Enum.IsDefined(typeof(RoguelikeRewardKind), level.Reward))
            {
                issues.Add(prefix + "Reward is unknown.");
                return;
            }

            bool isPerk = level.Reward == RoguelikeRewardKind.Perk;
            if (!isPerk && level.Reward != RoguelikeRewardKind.Skill)
            {
                if (level.RewardId != null)
                    issues.Add(prefix + "RewardId must be null for " + level.Reward + ".");

                return;
            }

            bool isFound = level.RewardId != null
                && (isPerk ? definitions.Perks.ContainsKey(level.RewardId) : definitions.Skills.ContainsKey(level.RewardId));
            if (!isFound)
                issues.Add(prefix + level.Reward + " '" + level.RewardId + "' does not exist.");
            else if (!given.Add(level.RewardId))
                issues.Add(prefix + level.Reward + " '" + level.RewardId + "' is given twice.");
        }
    }
}
