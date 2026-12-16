using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Queues;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Space definition catalog. Records live in Space Resources, not in the Adventure catalog.
    /// </summary>
    public sealed class SpaceDefinitionsManager
    {
        public bool IsReady { get; private set; }
        public IReadOnlyDictionary<string, SpaceHullDef> Hulls => _hulls;
        public IReadOnlyDictionary<string, SpacePerkDef> Perks => _perks;
        public IReadOnlyDictionary<string, SpaceSkillDef> Skills => _skills;
        public IReadOnlyDictionary<string, SpaceModuleDef> Modules => _modules;
        public IReadOnlyDictionary<string, SpaceAmmoDef> Ammo => _ammo;
        public IReadOnlyDictionary<string, SpaceCommandDef> Commands => _commands;
        public IReadOnlyDictionary<string, SpaceTimedTargetDef> TimedTargets => _timedTargets;
        public IReadOnlyDictionary<string, SpaceSectorDef> Sectors => _sectors;
        public IReadOnlyDictionary<string, SpaceObjectDef> Objects => _objects;
        public SpaceCameraSettingsDef CameraSettings { get; private set; }
        public SpaceMarkerSettingsDef MarkerSettings { get; private set; }
        public SpaceSkillsSettingsDef SkillsSettings { get; private set; }
        public SpaceLootSettingsDef LootSettings { get; private set; }
        public IReadOnlyDictionary<string, SpaceNonPlayerCharacterDef> NonPlayerCharacters => _nonPlayerCharacters;

        private Dictionary<string, SpaceHullDef> _hulls = new Dictionary<string, SpaceHullDef>();
        private Dictionary<string, SpacePerkDef> _perks = new Dictionary<string, SpacePerkDef>();
        private Dictionary<string, SpaceSkillDef> _skills = new Dictionary<string, SpaceSkillDef>();
        private Dictionary<string, SpaceModuleDef> _modules = new Dictionary<string, SpaceModuleDef>();
        private Dictionary<string, SpaceAmmoDef> _ammo = new Dictionary<string, SpaceAmmoDef>();
        private Dictionary<string, SpaceCommandDef> _commands = new Dictionary<string, SpaceCommandDef>();
        private Dictionary<string, SpaceTimedTargetDef> _timedTargets = new Dictionary<string, SpaceTimedTargetDef>();
        private Dictionary<string, SpaceSectorDef> _sectors = new Dictionary<string, SpaceSectorDef>();
        private Dictionary<string, SpaceObjectDef> _objects = new Dictionary<string, SpaceObjectDef>();
        private Dictionary<string, SpaceNonPlayerCharacterDef> _nonPlayerCharacters = new Dictionary<string, SpaceNonPlayerCharacterDef>();

        public void Init()
        {
            _hulls = SpaceDefinitionLoader.Load<SpaceHullDef>(SpaceDefinitionLoader.HULLS_PATH);
            _perks = SpaceDefinitionLoader.Load<SpacePerkDef>(SpaceDefinitionLoader.PERKS_PATH);
            _skills = SpaceDefinitionLoader.Load<SpaceSkillDef>(SpaceDefinitionLoader.SKILLS_PATH);
            _modules = SpaceDefinitionLoader.Load<SpaceModuleDef>(SpaceDefinitionLoader.MODULES_PATH);
            _ammo = SpaceDefinitionLoader.Load<SpaceAmmoDef>(SpaceDefinitionLoader.AMMO_PATH);
            _commands = SpaceDefinitionLoader.Load<SpaceCommandDef>(SpaceDefinitionLoader.COMMANDS_PATH);
            _timedTargets = SpaceDefinitionLoader.Load<SpaceTimedTargetDef>(SpaceDefinitionLoader.TIMED_TARGETS_PATH);
            _sectors = SpaceDefinitionLoader.Load<SpaceSectorDef>(SpaceDefinitionLoader.SECTORS_PATH);
            _objects = SpaceDefinitionLoader.Load<SpaceObjectDef>(SpaceDefinitionLoader.OBJECTS_PATH);
            CameraSettings = SpaceDefinitionLoader.LoadSingle<SpaceCameraSettingsDef>(SpaceDefinitionLoader.CAMERA_SETTINGS_PATH);
            MarkerSettings = SpaceDefinitionLoader.LoadSingle<SpaceMarkerSettingsDef>(SpaceDefinitionLoader.MARKER_SETTINGS_PATH);
            SkillsSettings = SpaceDefinitionLoader.LoadSingle<SpaceSkillsSettingsDef>(SpaceDefinitionLoader.SKILLS_SETTINGS_PATH);
            LootSettings = SpaceDefinitionLoader.LoadSingle<SpaceLootSettingsDef>(SpaceDefinitionLoader.LOOT_SETTINGS_PATH);
            _nonPlayerCharacters = SpaceDefinitionLoader.Load<SpaceNonPlayerCharacterDef>(SpaceDefinitionLoader.NON_PLAYER_CHARACTERS_PATH);
            IsReady = HasRequiredRecords();
        }

        public bool TryGetSkill(string skillId, out SpaceSkillDef skill)
        {
            skill = null;
            return _skills != null && !string.IsNullOrEmpty(skillId) && _skills.TryGetValue(skillId, out skill);
        }

        public bool TryGetPerk(string perkId, out SpacePerkDef perk)
        {
            perk = null;
            return _perks != null && !string.IsNullOrEmpty(perkId) && _perks.TryGetValue(perkId, out perk);
        }

        public bool TryGetHull(string hullId, out SpaceHullDef hull)
        {
            hull = null;
            return _hulls != null && !string.IsNullOrEmpty(hullId) && _hulls.TryGetValue(hullId, out hull);
        }

        public bool TryGetModule(string moduleId, out SpaceModuleDef module)
        {
            module = null;
            return _modules != null && !string.IsNullOrEmpty(moduleId) && _modules.TryGetValue(moduleId, out module);
        }

        public bool TryGetAmmo(string ammoId, out SpaceAmmoDef ammo)
        {
            ammo = null;
            return _ammo != null && !string.IsNullOrEmpty(ammoId) && _ammo.TryGetValue(ammoId, out ammo);
        }

        public bool TryGetSector(string sectorId, out SpaceSectorDef sector)
        {
            sector = null;
            return _sectors != null && !string.IsNullOrEmpty(sectorId) && _sectors.TryGetValue(sectorId, out sector);
        }

        public bool TryGetObject(string objectId, out SpaceObjectDef body)
        {
            body = null;
            return _objects != null && !string.IsNullOrEmpty(objectId) && _objects.TryGetValue(objectId, out body);
        }

        public bool TryGetCommand(string commandId, out SpaceCommandDef command)
        {
            command = null;
            return _commands != null && !string.IsNullOrEmpty(commandId) && _commands.TryGetValue(commandId, out command);
        }

        public bool TryGetNonPlayerCharacter(string nonPlayerId, out SpaceNonPlayerCharacterDef nonPlayer)
        {
            nonPlayer = null;
            return _nonPlayerCharacters != null && !string.IsNullOrEmpty(nonPlayerId) && _nonPlayerCharacters.TryGetValue(nonPlayerId, out nonPlayer);
        }

        public bool TryGetTimedTarget(string targetId, out SpaceTimedTargetDef target)
        {
            target = null;
            return _timedTargets != null && _timedTargets.TryGetValue(targetId, out target);
        }

        private bool HasRequiredRecords()
        {
            if (_hulls.Count < 1 || _modules.Count < 1 || _commands.Count < 1)
                return false;

            if (CameraSettings == null || !CameraSettings.IsUsable() || MarkerSettings == null || !MarkerSettings.IsUsable())
                return false;

            if (LootSettings == null || !LootSettings.IsUsable())
                return false;

            if (!CommandsFit() || !HullsFit() || !ModulesFit() || !ObjectsFit() || !SectorsFit() || !NonPlayerCharactersFit())
                return false;

            var skillDurations = new HashSet<long>();
            var types = new HashSet<SpaceQueueType>();
            foreach (var pair in _timedTargets)
            {
                var target = pair.Value;
                if (target == null || target.BaseTimeMs < SpaceQueueTime.MINIMUM_MS)
                    return false;

                types.Add(target.Type);
                if (target.Type == SpaceQueueType.Skill)
                    skillDurations.Add(target.BaseTimeMs);
            }

            return skillDurations.Count >= 3
                && types.Contains(SpaceQueueType.Skill)
                && types.Contains(SpaceQueueType.BlueprintImprovement)
                && types.Contains(SpaceQueueType.Disassembly)
                && types.Contains(SpaceQueueType.BlueprintAttempt)
                && types.Contains(SpaceQueueType.Production);
        }

        private bool NonPlayerCharactersFit()
        {
            if (_nonPlayerCharacters == null || _nonPlayerCharacters.Count < 1)
                return false;

            foreach (var pair in _nonPlayerCharacters)
            {
                if (pair.Value == null || !pair.Value.IsUsable(this))
                    return false;
            }

            return true;
        }

        private bool CommandsFit()
        {
            if (_commands == null || _commands.Count < 1)
                return false;

            foreach (var pair in _commands)
            {
                if (pair.Value == null || !pair.Value.IsUsable())
                    return false;
            }

            return true;
        }

        private bool CommandsKnown(List<string> commandIds)
        {
            if (commandIds == null)
                return true;

            var seen = new HashSet<string>();
            for (var i = 0; i < commandIds.Count; i++)
            {
                var commandId = commandIds[i];
                if (string.IsNullOrEmpty(commandId) || !seen.Add(commandId))
                    return false;

                if (!TryGetCommand(commandId, out var command) || command == null || !command.IsUsable())
                    return false;
            }

            return true;
        }

        private bool HullsFit()
        {
            foreach (var pair in _hulls)
            {
                var hull = pair.Value;
                if (hull == null
                    || !hull.HasFlightRates()
                    || string.IsNullOrWhiteSpace(hull.Name)
                    || string.IsNullOrWhiteSpace(hull.Description)
                    || string.IsNullOrWhiteSpace(hull.IconResourcesPath)
                    || !CommandsKnown(hull.CommandIds)
                    || hull.CameraDistance < CameraSettings.MinDistance
                    || hull.CameraDistance > CameraSettings.MaxDistance)
                    return false;
            }

            return true;
        }

        private bool ModulesFit()
        {
            if (_modules == null || _modules.Count < 1)
                return false;

            var hasEngine = false;
            foreach (var pair in _modules)
            {
                var module = pair.Value;
                if (module == null
                    || !module.IsUsable()
                    || string.IsNullOrWhiteSpace(module.Name)
                    || string.IsNullOrWhiteSpace(module.Description)
                    || string.IsNullOrWhiteSpace(module.IconResourcesPath)
                    || !CommandsKnown(module.CommandIds))
                    return false;

                if (module.SlotType == SpaceSlotType.Engine)
                    hasEngine = true;
            }

            return hasEngine;
        }

        private bool ObjectsFit()
        {
            if (_objects == null || _objects.Count < 1)
                return false;

            foreach (var pair in _objects)
            {
                if (pair.Value == null || !pair.Value.IsUsable() || !CommandsKnown(pair.Value.CommandIds))
                    return false;
            }

            return true;
        }

        private bool SectorsFit()
        {
            if (_sectors == null || _sectors.Count < 1)
                return false;

            foreach (var pair in _sectors)
            {
                if (pair.Value == null || !pair.Value.IsUsable(_objects))
                    return false;
            }

            return true;
        }
    }
}
