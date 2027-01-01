using System.Collections.Generic;
using Modules.Definitions.Scripts.Implementation.Defs.Single;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Roguelike definition catalog. Records live in Roguelike Resources.
    /// </summary>
    public sealed class RoguelikeDefinitionsManager
    {
        private readonly List<string> _loadIssues = new List<string>();

        public bool IsReady { get; private set; }
        public RoguelikeCameraSettingsDef CameraSettings { get; private set; }
        public RoguelikeRulesDef Rules { get; private set; }

        /// <summary>Null when the record is broken. Checked by the localization startup task, not by <see cref="IsReady"/>.</summary>
        public LocalizationSettingsDef LocalizationSettings { get; private set; }

        public IReadOnlyDictionary<string, RoguelikeRoomDef> Rooms { get; private set; } = new Dictionary<string, RoguelikeRoomDef>();
        public IReadOnlyDictionary<string, RoguelikeLevelDef> Levels { get; private set; } = new Dictionary<string, RoguelikeLevelDef>();
        public IReadOnlyDictionary<string, RoguelikeLevelStyleDef> Styles { get; private set; } = new Dictionary<string, RoguelikeLevelStyleDef>();
        public IReadOnlyDictionary<string, RoguelikeClassDef> Classes { get; private set; } = new Dictionary<string, RoguelikeClassDef>();
        public IReadOnlyDictionary<string, RoguelikeRaceDef> Races { get; private set; } = new Dictionary<string, RoguelikeRaceDef>();
        public IReadOnlyDictionary<string, RoguelikeItemDef> Items { get; private set; } = new Dictionary<string, RoguelikeItemDef>();
        public IReadOnlyDictionary<string, RoguelikeEnemyDef> Enemies { get; private set; } = new Dictionary<string, RoguelikeEnemyDef>();
        public IReadOnlyDictionary<string, RoguelikeRaidDef> Raids { get; private set; } = new Dictionary<string, RoguelikeRaidDef>();
        public IReadOnlyDictionary<string, RoguelikeQuestDef> Quests { get; private set; } = new Dictionary<string, RoguelikeQuestDef>();
        public IReadOnlyDictionary<string, RoguelikeQuestRewardDef> QuestRewards { get; private set; } = new Dictionary<string, RoguelikeQuestRewardDef>();
        public IReadOnlyDictionary<string, RoguelikeSkillDef> Skills { get; private set; } = new Dictionary<string, RoguelikeSkillDef>();
        public IReadOnlyDictionary<string, RoguelikeStatusDef> Statuses { get; private set; } = new Dictionary<string, RoguelikeStatusDef>();

        public IReadOnlyDictionary<string, RoguelikePerkDef> Perks { get; private set; } = new Dictionary<string, RoguelikePerkDef>();

        /// <summary>What found items may have.</summary>
        public IReadOnlyDictionary<string, RoguelikePropertyDef> Properties { get; private set; } = new Dictionary<string, RoguelikePropertyDef>();

        /// <summary>Records that were skipped while loading. Only the camera settings and the rules affect <see cref="IsReady"/>.</summary>
        public IReadOnlyList<string> LoadIssues => _loadIssues;

        public void Init()
        {
            _loadIssues.Clear();
            CameraSettings = RoguelikeDefinitionLoader.LoadSingle<RoguelikeCameraSettingsDef>(RoguelikeDefinitionLoader.CAMERA_SETTINGS_PATH, _loadIssues);
            Rules = RoguelikeDefinitionLoader.LoadSingle<RoguelikeRulesDef>(RoguelikeDefinitionLoader.RULES_PATH, _loadIssues);
            LocalizationSettings = RoguelikeDefinitionLoader.LoadSingle<LocalizationSettingsDef>(RoguelikeDefinitionLoader.LOCALIZATION_SETTINGS_PATH, _loadIssues);
            Rooms = RoguelikeDefinitionLoader.Load<RoguelikeRoomDef>(RoguelikeDefinitionLoader.ROOMS_PATH, _loadIssues);
            Levels = RoguelikeDefinitionLoader.Load<RoguelikeLevelDef>(RoguelikeDefinitionLoader.LEVELS_PATH, _loadIssues);
            Styles = RoguelikeDefinitionLoader.Load<RoguelikeLevelStyleDef>(RoguelikeDefinitionLoader.STYLES_PATH, _loadIssues);
            Classes = RoguelikeDefinitionLoader.Load<RoguelikeClassDef>(RoguelikeDefinitionLoader.CLASSES_PATH, _loadIssues);
            Races = RoguelikeDefinitionLoader.Load<RoguelikeRaceDef>(RoguelikeDefinitionLoader.RACES_PATH, _loadIssues);
            Items = RoguelikeDefinitionLoader.Load<RoguelikeItemDef>(RoguelikeDefinitionLoader.ITEMS_PATH, _loadIssues);
            Enemies = RoguelikeDefinitionLoader.Load<RoguelikeEnemyDef>(RoguelikeDefinitionLoader.ENEMIES_PATH, _loadIssues);
            Raids = RoguelikeDefinitionLoader.Load<RoguelikeRaidDef>(RoguelikeDefinitionLoader.RAIDS_PATH, _loadIssues);
            Quests = RoguelikeDefinitionLoader.Load<RoguelikeQuestDef>(RoguelikeDefinitionLoader.QUESTS_PATH, _loadIssues);
            QuestRewards = RoguelikeDefinitionLoader.Load<RoguelikeQuestRewardDef>(RoguelikeDefinitionLoader.QUEST_REWARDS_PATH, _loadIssues);
            Skills = RoguelikeDefinitionLoader.Load<RoguelikeSkillDef>(RoguelikeDefinitionLoader.SKILLS_PATH, _loadIssues);
            Statuses = RoguelikeDefinitionLoader.Load<RoguelikeStatusDef>(RoguelikeDefinitionLoader.STATUSES_PATH, _loadIssues);
            Perks = RoguelikeDefinitionLoader.Load<RoguelikePerkDef>(RoguelikeDefinitionLoader.PERKS_PATH, _loadIssues);
            Properties = RoguelikeDefinitionLoader.Load<RoguelikePropertyDef>(RoguelikeDefinitionLoader.PROPERTIES_PATH, _loadIssues);
            IsReady = CameraSettings != null && CameraSettings.IsUsable() && Rules != null && Rules.IsUsable();
        }
    }
}
