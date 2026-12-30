using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in skills and statuses. Does not change them.
    /// </summary>
    public static class RoguelikeSkillsValidation
    {
        public static void CheckCatalog(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            foreach (RoguelikeSkillDef skill in definitions.Skills.Values)
                CheckSkill(skill, definitions.Statuses, issues);

            foreach (RoguelikeStatusDef status in definitions.Statuses.Values)
                CheckStatus(status, definitions.Statuses, issues);
        }

        public static void CheckSkill(RoguelikeSkillDef skill, IReadOnlyDictionary<string, RoguelikeStatusDef> statuses, List<string> issues)
        {
            string prefix = "Skill '" + skill.Id + "': ";
            if (string.IsNullOrWhiteSpace(skill.Name))
                issues.Add(prefix + "Name is empty.");

            if (string.IsNullOrWhiteSpace(skill.Description))
                issues.Add(prefix + "Description is empty.");

            if (skill.Sprite == null || Resources.Load<Sprite>(skill.Sprite) == null)
                issues.Add(prefix + "Sprite '" + skill.Sprite + "' was not found in Resources.");

            if (skill.Cooldown < 1)
                issues.Add(prefix + "Cooldown must be at least 1.");

            if (skill.Shape == RoguelikeSkillShape.None || !Enum.IsDefined(typeof(RoguelikeSkillShape), skill.Shape))
                issues.Add(prefix + "Shape is missing or unknown.");

            if (skill.Range < 1)
                issues.Add(prefix + "Range must be at least 1.");

            if (skill.Shots < 1 || (skill.Shots > 1 && skill.Shape != RoguelikeSkillShape.Target))
                issues.Add(prefix + "Shots must be at least 1, and more than 1 only for the shape Target.");

            if (skill.Damage != null)
            {
                if (!RoguelikeDamage.TryParse(skill.Damage, out _, out string error))
                    issues.Add(prefix + "Damage '" + skill.Damage + "' is wrong: " + error + ".");

                if (skill.AttackStats.Count == 0 && !skill.IsSureHit)
                    issues.Add(prefix + "a skill with its own damage needs AttackStats.");
            }

            if (skill.Status != null && !statuses.ContainsKey(skill.Status))
                issues.Add(prefix + "status '" + skill.Status + "' does not exist.");

            if (skill.Shot != null && Resources.Load<Texture2D>(skill.Shot) == null)
                issues.Add(prefix + "Shot '" + skill.Shot + "' was not found in Resources.");
        }

        public static void CheckStatus(RoguelikeStatusDef status, IReadOnlyDictionary<string, RoguelikeStatusDef> statuses, List<string> issues)
        {
            string prefix = "Status '" + status.Id + "': ";
            if (string.IsNullOrWhiteSpace(status.Name))
                issues.Add(prefix + "Name is empty.");

            if (string.IsNullOrWhiteSpace(status.Description))
                issues.Add(prefix + "Description is empty.");

            if (string.IsNullOrEmpty(status.Sprite) || Resources.Load<Sprite>(status.Sprite) == null)
                issues.Add(prefix + "Sprite '" + status.Sprite + "' was not found in Resources.");

            if (status.Turns < 1)
                issues.Add(prefix + "Turns must be at least 1.");

            if (status.Damage != null && !RoguelikeDamage.TryParse(status.Damage, out _, out string error))
                issues.Add(prefix + "Damage '" + status.Damage + "' is wrong: " + error + ".");

            foreach (string id in status.BlockedBy)
            {
                if (id == null || !statuses.ContainsKey(id))
                    issues.Add(prefix + "status '" + id + "' in BlockedBy does not exist.");
            }

            // A circle of statuses would never end.
            HashSet<string> passed = new HashSet<string> { status.Id };
            string next = status.NextStatus;
            while (next != null)
            {
                if (!statuses.TryGetValue(next, out RoguelikeStatusDef nextStatus))
                {
                    issues.Add(prefix + "next status '" + next + "' does not exist.");
                    return;
                }

                if (!passed.Add(next))
                {
                    issues.Add(prefix + "NextStatus goes in a circle.");
                    return;
                }

                next = nextStatus.NextStatus;
            }
        }
    }
}
