using System.Collections.Generic;
using Modules.Definitions.Scripts.Implementation.Defs.Single;
using Modules.Localization.Scripts.Implementation;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in the definitions <see cref="RoguelikeDefinitionsManager"/> loads. Does not change the catalog.
    /// </summary>
    public static class RoguelikeDefinitionsValidation
    {
        public static List<string> Test()
        {
            RoguelikeDefinitionsManager definitions = new RoguelikeDefinitionsManager();
            List<string> issues = new List<string>();
            definitions.Init();
            issues.AddRange(definitions.LoadIssues);
            CheckCamera(definitions, issues);
            CheckRules(definitions.Rules, issues);
            CheckLocalization(definitions.LocalizationSettings, issues);
            RoguelikeRoomsValidation.CheckCatalog(definitions.Rooms.Values, issues);
            RoguelikeLevelsValidation.CheckCatalog(definitions, issues);
            RoguelikeCharactersValidation.CheckCatalog(definitions, issues);
            RoguelikeEnemiesValidation.CheckCatalog(definitions, issues);
            RoguelikeSkillsValidation.CheckCatalog(definitions, issues);
            RoguelikeProgressValidation.CheckCatalog(definitions, issues);
            RoguelikeLootValidation.CheckCatalog(definitions, issues);
            CheckRaids(definitions, issues);
            foreach (RoguelikeLevelStyleDef style in definitions.Styles.Values)
                RoguelikeLevelStyleLoader.Load(style, issues);

            if (!definitions.Styles.ContainsKey(RoguelikeLevelStyleDef.DEFAULT_ID))
                issues.Add("Default style '" + RoguelikeLevelStyleDef.DEFAULT_ID + "' does not exist.");

            if (!definitions.IsReady && issues.Count == 0)
                issues.Add("Catalog is not ready.");

            return issues;
        }

        public static void CheckRaids(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            if (!definitions.Raids.ContainsKey(RoguelikeRaidDef.DEFAULT_ID))
                issues.Add("Default raid '" + RoguelikeRaidDef.DEFAULT_ID + "' does not exist.");

            foreach (RoguelikeRaidDef raid in definitions.Raids.Values)
            {
                if (raid.Levels.Count == 0)
                    issues.Add("Raid '" + raid.Id + "': Levels is empty.");

                foreach (string levelId in raid.Levels)
                {
                    if (levelId == null || !definitions.Levels.ContainsKey(levelId))
                        issues.Add("Raid '" + raid.Id + "': level '" + levelId + "' does not exist.");
                }
            }
        }

        public static void CheckLocalization(LocalizationSettingsDef settings, List<string> issues)
        {
            // The reason is already in the load issues.
            if (settings == null)
                return;

            if (settings.LanguageFolders == null || !settings.LanguageFolders.ContainsKey(settings.DefaultLanguage))
                issues.Add("Localization settings: default language '" + settings.DefaultLanguage + "' is not in LanguageFolders.");

            if (settings.LanguageFolders == null)
                return;

            // The same manager as in the game, so both agree on what can be read.
            LocalizationManager manager = new LocalizationManager();
            manager.SetSettings(settings);
            foreach (KeyValuePair<SystemLanguage, string> language in settings.LanguageFolders)
            {
                string path = string.Format(LocalizationManager.LANGUAGE_RESOURCE_PATTERN, language.Value);
                if (Resources.Load<TextAsset>(path) == null)
                    issues.Add("Localization settings: table '" + path + "' of language '" + language.Key + "' does not exist.");
                else if (!manager.TrySetLanguage(language.Key))
                    issues.Add("Localization settings: table '" + path + "' of language '" + language.Key + "' cannot be read, the reason is in the console.");
            }
        }

        public static void CheckRules(RoguelikeRulesDef rules, List<string> issues)
        {
            // The reason is already in the load issues.
            if (rules == null)
                return;

            if (rules.BackpackSlots <= 0)
                issues.Add("Rules BackpackSlots must be greater than zero.");

            if (rules.MinCritChance < 0 || rules.MaxCritChance > 100 || rules.MinCritChance > rules.MaxCritChance)
                issues.Add("Rules MinCritChance and MaxCritChance must be from 0 to 100, the minimum first.");

            if (rules.CritChancePerLuck < 0)
                issues.Add("Rules CritChancePerLuck must not be negative.");

            if (rules.MissesBeforeSureHit <= 0)
                issues.Add("Rules MissesBeforeSureHit must be greater than zero.");

            if (rules.SightRange <= 0)
                issues.Add("Rules SightRange must be greater than zero.");

            if (rules.AmmoLeftChance < 0 || rules.AmmoLeftChance > 100)
                issues.Add("Rules AmmoLeftChance must be from 0 to 100.");

            if (rules.RareChancePerLuck < 0)
                issues.Add("Rules RareChancePerLuck must not be negative.");

            if (rules.MinCooldown < 1)
                issues.Add("Rules MinCooldown must be at least 1.");

            if (rules.PerkChoiceCount < 1)
                issues.Add("Rules PerkChoiceCount must be at least 1.");

            if (rules.CharacterSlots < 1 || rules.CandidateCount < 1 || rules.StashSize < 1)
                issues.Add("Rules CharacterSlots, CandidateCount and StashSize must be at least 1.");

            if (rules.ButtonTimerMs < 0)
                issues.Add("Rules ButtonTimerMs must not be negative.");

            if (rules.LongPressMs <= 0)
                issues.Add("Rules LongPressMs must be greater than zero.");

            RoguelikeCharactersValidation.CheckAttack(rules.Unarmed, "Rules Unarmed: ", issues);
        }

        private static void CheckCamera(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            RoguelikeCameraSettingsDef camera = definitions.CameraSettings;
            // The reason is already in the load issues.
            if (camera == null)
                return;

            if (camera.FieldOfView <= 0f || camera.FieldOfView >= 180f)
                issues.Add("Camera settings FieldOfView must be between 0 and 180.");

            if (camera.LookYawLimit < 0f || camera.LookYawLimit > RoguelikeCameraSettingsDef.MAX_LOOK_YAW)
                issues.Add($"Camera settings LookYawLimit must be from 0 to {RoguelikeCameraSettingsDef.MAX_LOOK_YAW}.");

            if (camera.LookPitchLimit < 0f || camera.LookPitchLimit > RoguelikeCameraSettingsDef.MAX_LOOK_PITCH)
                issues.Add($"Camera settings LookPitchLimit must be from 0 to {RoguelikeCameraSettingsDef.MAX_LOOK_PITCH}.");

            if (camera.LookDegreesPerScreenWidth <= 0f)
                issues.Add("Camera settings LookDegreesPerScreenWidth must be greater than zero.");

            if (camera.LookReturnMs < 0)
                issues.Add("Camera settings LookReturnMs must not be negative.");
        }
    }
}
