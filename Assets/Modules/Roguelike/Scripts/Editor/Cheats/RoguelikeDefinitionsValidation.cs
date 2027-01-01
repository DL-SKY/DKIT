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
            RoguelikePropertiesValidation.CheckCatalog(definitions, issues);
            CheckRaids(definitions, issues);
            CheckQuests(definitions, issues);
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

                if (string.IsNullOrEmpty(raid.QuestId))
                    continue;

                if (!definitions.Quests.ContainsKey(raid.QuestId))
                    issues.Add("Raid '" + raid.Id + "': quest '" + raid.QuestId + "' does not exist.");

                string lastLevelId = raid.Levels.Count == 0 ? null : raid.Levels[raid.Levels.Count - 1];
                if (lastLevelId != null
                    && definitions.Levels.TryGetValue(lastLevelId, out RoguelikeLevelDef lastLevel)
                    && !HasQuestRoom(lastLevel, definitions))
                    issues.Add("Raid '" + raid.Id + "': last level '" + lastLevelId + "' has no Quest room.");
            }
        }

        public static void CheckQuests(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            foreach (RoguelikeQuestRewardDef reward in definitions.QuestRewards.Values)
            {
                string prefix = "Quest reward '" + reward.Id + "': ";
                if (reward.Gold < 0)
                    issues.Add(prefix + "Gold must not be negative.");

                if (reward.MinBonusItems < 0 || reward.MaxBonusItems < reward.MinBonusItems)
                    issues.Add(prefix + "MinBonusItems must be from 0 to MaxBonusItems.");

                if (reward.MinProperties < 0 || reward.MaxProperties < reward.MinProperties)
                    issues.Add(prefix + "MinProperties must be from 0 to MaxProperties.");

                foreach (RoguelikeStartingItemDef item in reward.SureItems ?? new List<RoguelikeStartingItemDef>())
                {
                    if (item?.Id == null || !definitions.Items.ContainsKey(item.Id))
                        issues.Add(prefix + "sure item '" + item?.Id + "' does not exist.");
                }

                foreach (string itemId in reward.BonusItems ?? new List<string>())
                {
                    if (itemId == null || !definitions.Items.TryGetValue(itemId, out RoguelikeItemDef item))
                        issues.Add(prefix + "bonus item '" + itemId + "' does not exist.");
                    else if (item.SlotCount < 1)
                        issues.Add(prefix + "bonus item '" + itemId + "' is not worn, so it cannot get properties.");
                }
            }

            foreach (RoguelikeQuestDef quest in definitions.Quests.Values)
            {
                string prefix = "Quest '" + quest.Id + "': ";
                if (quest.Kind != RoguelikeQuestKind.FindItem && quest.Kind != RoguelikeQuestKind.KillEnemy)
                    issues.Add(prefix + "Kind is missing or unknown.");

                if (quest.RewardId == null || !definitions.QuestRewards.ContainsKey(quest.RewardId))
                    issues.Add(prefix + "reward '" + quest.RewardId + "' does not exist.");

                if (quest.Kind == RoguelikeQuestKind.FindItem
                    && (quest.TargetId == null
                        || !definitions.Items.TryGetValue(quest.TargetId, out RoguelikeItemDef item)
                        || item.Type != RoguelikeItemType.Artifact))
                    issues.Add(prefix + "target '" + quest.TargetId + "' is not an artifact.");

                if (quest.Kind == RoguelikeQuestKind.KillEnemy
                    && (quest.TargetId == null || !definitions.Enemies.ContainsKey(quest.TargetId)))
                    issues.Add(prefix + "target '" + quest.TargetId + "' is not an enemy.");
            }
        }

        private static bool HasQuestRoom(RoguelikeLevelDef level, RoguelikeDefinitionsManager definitions)
        {
            foreach (string roomId in level.Rooms)
            {
                if (roomId != null
                    && definitions.Rooms.TryGetValue(roomId, out RoguelikeRoomDef room)
                    && room.Type == RoguelikeRoomType.Quest)
                    return true;
            }

            return false;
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

            if (rules.PairedHitPenalties == null || rules.PairedHitPenalties.Count == 0)
                issues.Add("Rules PairedHitPenalties must have at least the first attack.");
            else
            {
                if (rules.PairedHitPenalties[0] != 0)
                    issues.Add("Rules PairedHitPenalties must start with 0.");

                if (rules.PairedHitPenalties.Exists(penalty => penalty < 0))
                    issues.Add("Rules PairedHitPenalties must not be negative.");
            }

            RoguelikeCharactersValidation.CheckAttack(rules.Unarmed, "Rules Unarmed: ", issues);
            if (rules.Unarmed != null && rules.Unarmed.Paired)
                issues.Add("Rules Unarmed must not be paired.");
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
