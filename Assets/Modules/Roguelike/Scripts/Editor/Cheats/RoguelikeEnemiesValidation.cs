using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in enemies and in their lists on levels. Does not change them.
    /// </summary>
    public static class RoguelikeEnemiesValidation
    {
        private const int PERCENT = 100;

        public static void CheckCatalog(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            foreach (RoguelikeEnemyDef enemy in definitions.Enemies.Values)
                CheckEnemy(enemy, definitions, issues);

            foreach (RoguelikeLevelDef level in definitions.Levels.Values)
                CheckLevel(level, definitions, issues);
        }

        public static void CheckEnemy(RoguelikeEnemyDef enemy, RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            string prefix = "Enemy '" + enemy.Id + "': ";
            if (enemy.Level < 1)
                issues.Add(prefix + "Level must be at least 1.");

            if (enemy.MaxHealth <= 0)
                issues.Add(prefix + "MaxHealth must be greater than zero.");

            if (enemy.ArmorClass <= 0)
                issues.Add(prefix + "ArmorClass must be greater than zero.");

            if (!RoguelikeDamage.TryParse(enemy.Damage, out _, out string error))
                issues.Add(prefix + "Damage '" + enemy.Damage + "' is wrong: " + error + ".");

            if (string.IsNullOrWhiteSpace(enemy.Name))
                issues.Add(prefix + "Name is empty.");

            if (enemy.AttackRange < 1)
                issues.Add(prefix + "AttackRange must be at least 1.");

            if (enemy.Shot != null && Resources.Load<Texture2D>(enemy.Shot) == null)
                issues.Add(prefix + "Shot '" + enemy.Shot + "' was not found in Resources.");

            if (enemy.ExtraActionEvery < 0 || enemy.ExtraActionEvery == 1)
                issues.Add(prefix + "ExtraActionEvery must be 0 or more than 1.");

            if (enemy.StrongDamage != null)
            {
                if (!RoguelikeDamage.TryParse(enemy.StrongDamage, out _, out string strongError))
                    issues.Add(prefix + "StrongDamage '" + enemy.StrongDamage + "' is wrong: " + strongError + ".");

                if (enemy.StrongEvery < 1)
                    issues.Add(prefix + "StrongEvery must be at least 1.");
            }

            CheckStatus(enemy.HitStatus, "HitStatus", definitions, prefix, issues);
            CheckStatus(enemy.StrongStatus, "StrongStatus", definitions, prefix, issues);
            if (enemy.HitStatus == null ? enemy.HitStatusChance != 0 : enemy.HitStatusChance < 1 || enemy.HitStatusChance > PERCENT)
                issues.Add(prefix + "HitStatusChance must be from 1 to 100 with HitStatus and 0 without it.");

            if (enemy.StrongStatus != null && enemy.StrongDamage == null)
                issues.Add(prefix + "StrongStatus does nothing without StrongDamage.");

            if (enemy.RageDamage != null && !RoguelikeDamage.TryParse(enemy.RageDamage, out _, out string rageError))
                issues.Add(prefix + "RageDamage '" + enemy.RageDamage + "' is wrong: " + rageError + ".");

            if (enemy.RageDamage == null ? enemy.RageHealth != 0 : enemy.RageHealth < 1 || enemy.RageHealth > PERCENT)
                issues.Add(prefix + "RageHealth must be from 1 to 100 with RageDamage and 0 without it.");

            if (enemy.HealPerTurn < 0)
                issues.Add(prefix + "HealPerTurn must not be negative.");

            foreach (string id in enemy.HealStoppedBy ?? new List<string>())
                CheckStatus(id ?? string.Empty, "HealStoppedBy", definitions, prefix, issues);

            if (enemy.AsleepDamage < 0 || enemy.AsleepDamage >= PERCENT)
                issues.Add(prefix + "AsleepDamage must be from 0 to 99.");

            if (enemy.StartMood == RoguelikeEnemyMood.None || !Enum.IsDefined(typeof(RoguelikeEnemyMood), enemy.StartMood))
                issues.Add(prefix + "StartMood is missing or unknown.");

            if (enemy.WakeChance < 0 || enemy.WakeChance > 100)
                issues.Add(prefix + "WakeChance must be from 0 to 100.");

            if (enemy.StartMood == RoguelikeEnemyMood.Chasing)
                issues.Add(prefix + "StartMood cannot be Chasing.");

            if (enemy.SightRange <= 0)
                issues.Add(prefix + "SightRange must be greater than zero.");

            if (enemy.SearchTurns < 0)
                issues.Add(prefix + "SearchTurns must not be negative.");

            if (enemy.Experience < 0)
                issues.Add(prefix + "Experience must not be negative.");

            if (enemy.DropChance < 0 || enemy.DropChance > 100)
                issues.Add(prefix + "DropChance must be from 0 to 100.");

            if (enemy.SignHeight <= 0)
                issues.Add(prefix + "SignHeight must be greater than zero.");

            RoguelikeLootValidation.CheckGold(enemy.Gold, "Gold", 0, prefix, issues);
            Texture2D sprite = string.IsNullOrEmpty(enemy.Sprite) ? null : Resources.Load<Texture2D>(enemy.Sprite);
            int maxHeight = (int)(RoguelikeLevelGeometry.WALL_HEIGHT * RoguelikeEnemyView.PIXELS_PER_UNIT);
            if (sprite == null)
                issues.Add(prefix + "Sprite '" + enemy.Sprite + "' was not found in Resources.");
            else if (sprite.height > maxHeight)
                issues.Add(prefix + "Sprite '" + enemy.Sprite + "' is higher than the ceiling, " + maxHeight + " pixels.");
        }

        private static void CheckStatus(string statusId, string field, RoguelikeDefinitionsManager definitions, string prefix, List<string> issues)
        {
            if (statusId != null && !definitions.Statuses.ContainsKey(statusId))
                issues.Add(prefix + field + " '" + statusId + "' does not exist.");
        }

        public static void CheckLevel(RoguelikeLevelDef level, RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            string prefix = "Level '" + level.Id + "': ";
            if (level.EnemyCount < 0)
                issues.Add(prefix + "EnemyCount must not be negative.");

            if (level.EnemyCount > 0 && level.Enemies.Count == 0)
                issues.Add(prefix + "Enemies is empty.");

            HashSet<string> foundIds = new HashSet<string>();
            foreach (RoguelikeLevelEnemyDef enemy in level.Enemies)
            {
                string id = enemy?.Id;
                if (id == null || !definitions.Enemies.ContainsKey(id))
                {
                    issues.Add(prefix + "enemy '" + id + "' does not exist.");
                    continue;
                }

                if (!foundIds.Add(id))
                    issues.Add(prefix + "enemy '" + id + "' is listed more than once.");

                if (enemy.Weight <= 0)
                    issues.Add(prefix + "Weight of enemy '" + id + "' must be greater than zero.");
            }
        }
    }
}
