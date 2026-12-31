using System;
using System.Collections.Generic;
using System.Linq;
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
            {
                CheckSkill(skill, definitions.Statuses, issues);
                if (skill.AmmoPerShot > 0 && !definitions.Items.Values.Any(item => item.Weapon?.Ammo != null && skill.WeaponKinds.Contains(item.Weapon.Kind)))
                    issues.Add("Skill '" + skill.Id + "': AmmoPerShot is set, but no weapon of WeaponKinds has Ammo.");
            }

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

            if (skill.AmmoPerShot < 0 || (skill.AmmoPerShot > 0 && (skill.Damage == null || skill.WeaponKinds.Count == 0)))
                issues.Add(prefix + "AmmoPerShot must not be negative, and it needs Damage and WeaponKinds.");

            if (skill.Status != null && !statuses.ContainsKey(skill.Status))
                issues.Add(prefix + "status '" + skill.Status + "' does not exist.");

            if (skill.SelfStatus != null && !statuses.ContainsKey(skill.SelfStatus))
                issues.Add(prefix + "SelfStatus '" + skill.SelfStatus + "' does not exist.");

            if (skill.Heal != null && !RoguelikeDamage.TryParse(skill.Heal, out _, out string healError))
                issues.Add(prefix + "Heal '" + skill.Heal + "' is wrong: " + healError + ".");

            if (skill.Heal == null ? skill.HealLimit != 0 : skill.HealLimit < 1 || skill.HealLimit > 100)
                issues.Add(prefix + "HealLimit must be from 1 to 100 with Heal and 0 without it.");

            if (skill.Shape == RoguelikeSkillShape.Self)
            {
                if (skill.Damage != null || skill.Status != null || skill.Shot != null || skill.AttackStats.Count > 0 || skill.IsSureHit)
                    issues.Add(prefix + "the shape Self hits nobody: Damage, AttackStats, IsSureHit, Status and Shot must be empty.");

                if (skill.Heal == null && skill.SelfStatus == null)
                    issues.Add(prefix + "the shape Self needs Heal or SelfStatus.");
            }

            bool isAttack = skill.Shape != RoguelikeSkillShape.Self && skill.Shape != RoguelikeSkillShape.Leap;
            if (skill.Retreat < 0 || (skill.Retreat > 0 && !isAttack))
                issues.Add(prefix + "Retreat must not be negative, and only an attack may have it.");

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

            if (status.SkipsAction && status.BlocksMovement)
                issues.Add(prefix + "BlocksMovement does nothing together with SkipsAction.");

            // Two such statuses at once would hold the creature for too long.
            foreach (RoguelikeStatusDef other in statuses.Values)
            {
                if (status.SkipsAction && other.SkipsAction && other.Id != status.Id && !status.BlockedBy.Contains(other.Id))
                    issues.Add(prefix + "it skips actions, so BlockedBy must have '" + other.Id + "', which skips them too.");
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
