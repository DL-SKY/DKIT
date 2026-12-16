using System.Collections.Generic;
using Modules.Restrictions.Scripts.Core;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Queues;
using UnityEditor;
using UnityEngine;

namespace Modules.Space.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in the definitions <see cref="SpaceDefinitionsManager"/> loads. Does not change the catalog.
    /// </summary>
    public static class SpaceDefinitionsValidation
    {
        public static List<string> Test()
        {
            SpaceDefinitionsManager definitions = new SpaceDefinitionsManager();
            definitions.Init();

            List<string> issues = new List<string>();
            CheckCommands(definitions, issues);
            CheckModules(definitions, issues);
            CheckHulls(definitions, issues);
            CheckObjects(definitions, issues);
            CheckSectors(definitions, issues);
            CheckTimedTargets(definitions, issues);
            CheckCamera(definitions, issues);
            CheckLootSettings(definitions, issues);
            CheckMarkers(definitions, issues);
            CheckSkills(definitions, issues);
            CheckSkillsSettings(definitions, issues);
            CheckNonPlayerCharacters(definitions, issues);

            if (!definitions.IsReady && issues.Count == 0)
                issues.Add("Catalog is not ready.");

            return issues;
        }

        private static void CheckNonPlayerCharacters(SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (definitions.NonPlayerCharacters == null || definitions.NonPlayerCharacters.Count == 0)
            {
                issues.Add("Non-player characters: catalog is empty.");
                return;
            }

            foreach (KeyValuePair<string, SpaceNonPlayerCharacterDef> pair in definitions.NonPlayerCharacters)
            {
                SpaceNonPlayerCharacterDef nonPlayer = pair.Value;
                string label = "Non-player character " + pair.Key;
                if (nonPlayer == null)
                {
                    issues.Add(label + " did not load.");
                    continue;
                }

                if (definitions.Hulls == null || !definitions.TryGetHull(nonPlayer.HullId, out SpaceHullDef hull) || hull == null)
                {
                    issues.Add(label + " HullId '" + nonPlayer.HullId + "' was not found.");
                    hull = null;
                }

                CheckNonPlayerCharacterModules(label, nonPlayer, hull, definitions, issues);
                CheckNonPlayerCharacterPerks(label, nonPlayer, definitions, issues);
                CheckNonPlayerCharacterSkills(label, nonPlayer, definitions, issues);
            }
        }

        private static void CheckNonPlayerCharacterModules(string label, SpaceNonPlayerCharacterDef nonPlayer, SpaceHullDef hull, SpaceDefinitionsManager definitions, List<string> issues)
        {
            List<string> moduleIds = nonPlayer.ModuleIds;
            if (moduleIds == null || moduleIds.Count == 0)
                return;

            List<SpaceHullSlotDef> slots = hull != null ? hull.Slots : null;
            int slotCount = slots != null ? slots.Count : 0;
            for (int i = 0; i < moduleIds.Count; i++)
            {
                string moduleId = moduleIds[i];
                if (string.IsNullOrWhiteSpace(moduleId))
                    continue;

                string moduleLabel = label + " module " + i;
                if (i >= slotCount || slots[i] == null)
                {
                    issues.Add(moduleLabel + " '" + moduleId + "' has no socket.");
                    continue;
                }

                if (!definitions.TryGetModule(moduleId, out SpaceModuleDef module) || module == null)
                {
                    issues.Add(moduleLabel + " '" + moduleId + "' was not found.");
                    continue;
                }

                if (!SpaceSlotTypes.Allows(slots[i].SlotTypes, module.SlotType) || !module.AllowsSlotSize(slots[i].SizeType))
                    issues.Add(moduleLabel + " '" + moduleId + "' does not fit the socket.");
            }
        }

        private static void CheckNonPlayerCharacterPerks(string label, SpaceNonPlayerCharacterDef nonPlayer, SpaceDefinitionsManager definitions, List<string> issues)
        {
            List<string> perkIds = nonPlayer.PerkIds;
            if (perkIds == null || perkIds.Count == 0)
                return;

            for (int i = 0; i < perkIds.Count; i++)
            {
                string perkId = perkIds[i];
                if (string.IsNullOrWhiteSpace(perkId))
                {
                    issues.Add(label + " perk " + i + " has an empty id.");
                    continue;
                }

                if (!definitions.TryGetPerk(perkId, out SpacePerkDef perk) || perk == null)
                    issues.Add(label + " perk '" + perkId + "' was not found.");
            }
        }

        private static void CheckNonPlayerCharacterSkills(string label, SpaceNonPlayerCharacterDef nonPlayer, SpaceDefinitionsManager definitions, List<string> issues)
        {
            List<SpaceNonPlayerCharacterSkill> skills = nonPlayer.Skills;
            if (skills == null || skills.Count == 0)
                return;

            for (int i = 0; i < skills.Count; i++)
            {
                SpaceNonPlayerCharacterSkill skill = skills[i];
                string skillLabel = label + " skill " + i;
                if (skill == null || string.IsNullOrWhiteSpace(skill.SkillId))
                {
                    issues.Add(skillLabel + " has an empty id.");
                    continue;
                }

                if (!definitions.TryGetSkill(skill.SkillId, out SpaceSkillDef def) || def == null)
                {
                    issues.Add(skillLabel + " '" + skill.SkillId + "' was not found.");
                    continue;
                }

                int max = def.Levels != null ? def.Levels.Count : 0;
                if (skill.Level < 0 || skill.Level > max)
                    issues.Add(skillLabel + " level " + skill.Level + " is outside 0.." + max + ".");
            }
        }

        private static void CheckCommands(SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (definitions.Commands == null || definitions.Commands.Count == 0)
            {
                issues.Add("Commands: catalog is empty.");
                return;
            }

            foreach (KeyValuePair<string, SpaceCommandDef> pair in definitions.Commands)
            {
                SpaceCommandDef command = pair.Value;
                string label = "Command " + pair.Key;
                if (command == null)
                {
                    issues.Add(label + " did not load.");
                    continue;
                }

                RequireText(label, "Name", command.Name, issues);
                RequireText(label, "Description", command.Description, issues);
                CheckSprite(label, "IconResourcesPath", command.IconResourcesPath, issues);
                RequireUnique(label, "ObjectTypes", command.ObjectTypes, issues);
                RequireUnique(label, "Relations", command.Relations, issues);
            }
        }

        private static void CheckModules(SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (definitions.Modules == null || definitions.Modules.Count == 0)
            {
                issues.Add("Modules: catalog is empty.");
                return;
            }

            bool hasEngine = false;
            foreach (KeyValuePair<string, SpaceModuleDef> pair in definitions.Modules)
            {
                SpaceModuleDef module = pair.Value;
                string label = "Module " + pair.Key;
                if (module == null)
                {
                    issues.Add(label + " did not load.");
                    continue;
                }

                if (module.SlotType == SpaceSlotType.Engine)
                    hasEngine = true;

                RequireText(label, "Name", module.Name, issues);
                RequireText(label, "Description", module.Description, issues);
                CheckSprite(label, "IconResourcesPath", module.IconResourcesPath, issues);
                CheckCommandIds(label, module.CommandIds, definitions, issues);
                CheckSizeParameters(label, module, issues);
                if (module.SlotType == SpaceSlotType.Shield
                    && (float.IsNaN(module.ShieldPoints) || float.IsInfinity(module.ShieldPoints) || module.ShieldPoints < 0f))
                    issues.Add(label + " ShieldPoints must be zero or greater.");
            }

            if (!hasEngine)
                issues.Add("Modules: no engine is loaded.");
        }

        private static void CheckHulls(SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (definitions.Hulls == null || definitions.Hulls.Count == 0)
            {
                issues.Add("Hulls: catalog is empty.");
                return;
            }

            SpaceCameraSettingsDef camera = definitions.CameraSettings;
            foreach (KeyValuePair<string, SpaceHullDef> pair in definitions.Hulls)
            {
                SpaceHullDef hull = pair.Value;
                string label = "Hull " + pair.Key;
                if (hull == null)
                {
                    issues.Add(label + " did not load.");
                    continue;
                }

                RequireText(label, "Name", hull.Name, issues);
                RequireText(label, "Description", hull.Description, issues);
                CheckSprite(label, "IconResourcesPath", hull.IconResourcesPath, issues);
                CheckPrefab(label, "VisualResourcesPath", hull.VisualResourcesPath, true, issues);
                if (!hull.HasFlightRates())
                    issues.Add(label + " radius or maneuverability is not usable.");

                if (float.IsNaN(hull.HullStrength) || float.IsInfinity(hull.HullStrength) || hull.HullStrength <= 0f)
                    issues.Add(label + " HullStrength must be greater than zero.");

                if (camera != null && camera.IsUsable()
                    && (hull.CameraDistance < camera.MinDistance || hull.CameraDistance > camera.MaxDistance))
                    issues.Add(label + " CameraDistance is outside the camera limits.");

                CheckCommandIds(label, hull.CommandIds, definitions, issues);
                CheckHullWreck(label, hull, definitions, issues);
                CheckHullSlots(label, hull, issues);
                CheckHullPerks(label, hull, definitions, issues);
            }
        }

        private static void CheckObjects(SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (definitions.Objects == null || definitions.Objects.Count == 0)
            {
                issues.Add("Objects: catalog is empty.");
                return;
            }

            foreach (KeyValuePair<string, SpaceObjectDef> pair in definitions.Objects)
            {
                SpaceObjectDef body = pair.Value;
                string label = "Object " + pair.Key;
                if (body == null)
                {
                    issues.Add(label + " did not load.");
                    continue;
                }

                if (!body.IsUsable())
                    issues.Add(label + " scale or radius is not usable.");

                CheckPrefab(label, "VisualResourcesPath", body.VisualResourcesPath, false, issues);
                CheckCommandIds(label, body.CommandIds, definitions, issues);
            }
        }

        private static void CheckSectors(SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (definitions.Sectors == null || definitions.Sectors.Count == 0)
            {
                issues.Add("Sectors: catalog is empty.");
                return;
            }

            foreach (KeyValuePair<string, SpaceSectorDef> pair in definitions.Sectors)
            {
                SpaceSectorDef sector = pair.Value;
                string label = "Sector " + pair.Key;
                if (sector == null)
                {
                    issues.Add(label + " did not load.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(sector.SceneName))
                    issues.Add(label + " SceneName is empty.");
                else if (!SceneExists(sector.SceneName))
                    issues.Add(label + " scene was not found: " + sector.SceneName);

                CheckPlacements(label, sector, definitions, issues);
            }
        }

        private static void CheckTimedTargets(SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (definitions.TimedTargets == null || definitions.TimedTargets.Count == 0)
            {
                issues.Add("Timed targets: catalog is empty.");
                return;
            }

            HashSet<long> skillDurations = new HashSet<long>();
            HashSet<SpaceQueueType> types = new HashSet<SpaceQueueType>();
            foreach (KeyValuePair<string, SpaceTimedTargetDef> pair in definitions.TimedTargets)
            {
                SpaceTimedTargetDef target = pair.Value;
                string label = "Timed target " + pair.Key;
                if (target == null)
                {
                    issues.Add(label + " did not load.");
                    continue;
                }

                if (target.BaseTimeMs < SpaceQueueTime.MINIMUM_MS)
                    issues.Add(label + " BaseTimeMs is below " + SpaceQueueTime.MINIMUM_MS + ".");

                types.Add(target.Type);
                if (target.Type == SpaceQueueType.Skill)
                    skillDurations.Add(target.BaseTimeMs);
            }

            if (skillDurations.Count < 3)
                issues.Add("Timed targets: fewer than 3 different skill durations.");

            RequireType(types, SpaceQueueType.Skill, issues);
            RequireType(types, SpaceQueueType.BlueprintImprovement, issues);
            RequireType(types, SpaceQueueType.Disassembly, issues);
            RequireType(types, SpaceQueueType.BlueprintAttempt, issues);
            RequireType(types, SpaceQueueType.Production, issues);
        }

        private static void CheckCamera(SpaceDefinitionsManager definitions, List<string> issues)
        {
            SpaceCameraSettingsDef camera = definitions.CameraSettings;
            if (camera == null)
            {
                issues.Add("Camera settings did not load.");
                return;
            }

            if (!camera.IsUsable())
                issues.Add("Camera settings distances, pitch, or steps are not usable.");
        }

        private static void CheckLootSettings(SpaceDefinitionsManager definitions, List<string> issues)
        {
            SpaceLootSettingsDef loot = definitions.LootSettings;
            if (loot == null)
            {
                issues.Add("Loot settings did not load.");
                return;
            }

            if (!loot.IsUsable())
                issues.Add("Loot settings LootMeters must be greater than zero.");
        }

        private static void CheckMarkers(SpaceDefinitionsManager definitions, List<string> issues)
        {
            SpaceMarkerSettingsDef markers = definitions.MarkerSettings;
            if (markers == null)
            {
                issues.Add("Marker settings did not load.");
                return;
            }

            if (float.IsNaN(markers.MenuRadius) || float.IsInfinity(markers.MenuRadius) || markers.MenuRadius <= 0f)
                issues.Add("Marker settings MenuRadius must be greater than zero.");

            if (markers.Icons == null)
            {
                issues.Add("Marker settings Icons are missing.");
                return;
            }

            SpaceObjectType[] types = (SpaceObjectType[])System.Enum.GetValues(typeof(SpaceObjectType));
            for (int i = 0; i < types.Length; i++)
            {
                if (types[i] == SpaceObjectType.Ship)
                    continue;

                int matches = 0;
                for (int j = 0; j < markers.Icons.Count; j++)
                {
                    SpaceMarkerTypeIcon entry = markers.Icons[j];
                    if (entry == null || entry.ObjectType != types[i])
                        continue;

                    matches++;
                    CheckSprite("Marker " + types[i], "IconResourcesPath", entry.IconResourcesPath, issues);
                }

                if (matches != 1)
                    issues.Add("Marker settings need one icon for " + types[i] + ".");
            }
        }

        private static void CheckSizeParameters(string label, SpaceModuleDef module, List<string> issues)
        {
            List<SpaceModuleSizeParameters> rows = module.SizeParameters;
            if (rows == null || !HasRow(rows))
            {
                issues.Add(label + " SizeParameters are required.");
                return;
            }

            HashSet<SpaceSizeType> seen = new HashSet<SpaceSizeType>();
            for (int i = 0; i < rows.Count; i++)
            {
                SpaceModuleSizeParameters row = rows[i];
                if (row == null)
                {
                    issues.Add(label + " SizeParameters row " + i + " is empty.");
                    continue;
                }

                if (!seen.Add(row.SizeType))
                    issues.Add(label + " SizeParameters repeats " + row.SizeType + ".");

                if (module.SlotType == SpaceSlotType.Engine && !row.IsUsable())
                    issues.Add(label + " SizeParameters " + row.SizeType + " needs speed and inertia greater than zero.");

                if (module.SlotType == SpaceSlotType.Weapon && !row.HasNonNegativeWeaponNumbers())
                    issues.Add(label + " SizeParameters " + row.SizeType + " weapon range and rate must be zero or greater.");
            }
        }

        private static void CheckHullSlots(string label, SpaceHullDef hull, List<string> issues)
        {
            if (hull.Slots != null)
            {
                for (int i = 0; i < hull.Slots.Count; i++)
                {
                    if (hull.Slots[i] == null)
                        issues.Add(label + " slot " + i + " is empty.");
                }
            }

            CheckOneExclusiveSocket(label, hull.Slots, SpaceSlotType.Engine, issues);
            CheckOneExclusiveSocket(label, hull.Slots, SpaceSlotType.Shield, issues);
        }

        private static void CheckOneExclusiveSocket(string label, List<SpaceHullSlotDef> slots, SpaceSlotType type, List<string> issues)
        {
            int listed = 0;
            int exclusive = 0;
            if (slots != null)
            {
                for (int i = 0; i < slots.Count; i++)
                {
                    SpaceHullSlotDef slot = slots[i];
                    if (slot == null || !SpaceSlotTypes.Allows(slot.SlotTypes, type))
                        continue;

                    listed++;
                    if (AcceptsOnly(slot.SlotTypes, type))
                        exclusive++;
                    else
                        issues.Add(label + " slot " + i + " lists " + type + " next to another type.");
                }
            }

            if (listed != 1 || exclusive != 1)
                issues.Add(label + " needs exactly one socket that accepts only " + type + ".");
        }

        private static void CheckSkills(SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (definitions.Skills == null || definitions.Skills.Count == 0)
            {
                issues.Add("Skills: catalog is empty.");
                return;
            }

            foreach (KeyValuePair<string, SpaceSkillDef> pair in definitions.Skills)
            {
                string label = "Skill " + pair.Key;
                SpaceSkillDef skill = pair.Value;
                if (skill == null)
                {
                    issues.Add(label + " did not load.");
                    continue;
                }

                CheckTags(label, skill.Tags, issues);
                if (skill.Levels == null || skill.Levels.Count == 0)
                {
                    issues.Add(label + " has no levels.");
                    continue;
                }

                for (int i = 0; i < skill.Levels.Count; i++)
                    CheckSkillLevel(label + " level " + (i + 1), skill.Levels[i], definitions, issues);
            }
        }

        private static void CheckTags(string label, List<string> tags, List<string> issues)
        {
            if (tags == null)
                return;

            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < tags.Count; i++)
            {
                string tag = tags[i];
                if (string.IsNullOrWhiteSpace(tag))
                {
                    issues.Add(label + " tag " + i + " is empty.");
                    continue;
                }

                if (!seen.Add(tag))
                    issues.Add(label + " tag '" + tag + "' is repeated.");
            }
        }

        private static void CheckSkillLevel(string label, SpaceSkillLevelDef level, SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (level == null)
            {
                issues.Add(label + " is empty.");
                return;
            }

            if (level.TimeMs < SpaceQueueTime.MINIMUM_MS)
                issues.Add(label + " TimeMs is below 1 ms.");

            CheckPerkIds(label, level.PerkIds, definitions, issues);
            List<Restriction> restrictions = level.Restrictions;
            if (restrictions == null)
                return;

            for (int i = 0; i < restrictions.Count; i++)
                CheckSkillRestriction(label + " restriction " + i, restrictions[i], definitions, issues);
        }

        private static void CheckPerkIds(string label, List<string> perkIds, SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (perkIds == null || perkIds.Count == 0)
                return;

            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < perkIds.Count; i++)
            {
                string perkId = perkIds[i];
                if (string.IsNullOrWhiteSpace(perkId))
                {
                    issues.Add(label + " perk " + i + " has an empty id.");
                    continue;
                }

                if (!seen.Add(perkId))
                    issues.Add(label + " perk '" + perkId + "' is repeated.");

                if (definitions == null || !definitions.TryGetPerk(perkId, out SpacePerkDef perk) || perk == null)
                    issues.Add(label + " perk '" + perkId + "' was not found.");
            }
        }

        private static void CheckSkillRestriction(string label, Restriction restriction, SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (restriction == null)
            {
                issues.Add(label + " is empty.");
                return;
            }

            if (restriction.Type != RestrictionType.SpaceSkillLevel)
            {
                issues.Add(label + " type is not SpaceSkillLevel.");
                return;
            }

            string skillId = restriction.StringValues != null && restriction.StringValues.Count > 0 ? restriction.StringValues[0] : null;
            if (string.IsNullOrWhiteSpace(skillId))
            {
                issues.Add(label + " has an empty skill id.");
                return;
            }

            if (definitions == null || !definitions.TryGetSkill(skillId, out SpaceSkillDef skill) || skill == null)
            {
                issues.Add(label + " skill '" + skillId + "' was not found.");
                return;
            }

            if (restriction.IntValues == null || restriction.IntValues.Count == 0)
            {
                issues.Add(label + " has no level.");
                return;
            }

            int required = restriction.IntValues[0];
            int max = skill.Levels != null ? skill.Levels.Count : 0;
            if (required < 0 || required > max)
                issues.Add(label + " level " + required + " is outside 0.." + max + ".");
        }

        private static void CheckSkillsSettings(SpaceDefinitionsManager definitions, List<string> issues)
        {
            SpaceSkillsSettingsDef settings = definitions.SkillsSettings;
            if (settings == null)
            {
                issues.Add("SkillsSettings: record is missing.");
                return;
            }

            if (settings.InitialLevel < 0)
                issues.Add("SkillsSettings InitialLevel is below zero.");

            List<SpaceSkillBonusLevel> bonusLevels = settings.BonusLevels;
            if (bonusLevels == null)
                return;

            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < bonusLevels.Count; i++)
            {
                SpaceSkillBonusLevel bonus = bonusLevels[i];
                string label = "SkillsSettings bonus " + i;
                if (bonus == null || string.IsNullOrWhiteSpace(bonus.SkillId))
                {
                    issues.Add(label + " has an empty skill id.");
                    continue;
                }

                if (!seen.Add(bonus.SkillId))
                    issues.Add(label + " skill '" + bonus.SkillId + "' is repeated.");

                if (!definitions.TryGetSkill(bonus.SkillId, out SpaceSkillDef skill) || skill == null)
                {
                    issues.Add(label + " skill '" + bonus.SkillId + "' was not found.");
                    continue;
                }

                if (bonus.Levels < 1)
                    issues.Add(label + " adds less than 1 level.");

                int max = skill.Levels != null ? skill.Levels.Count : 0;
                int total = settings.InitialLevel + bonus.Levels;
                if (settings.InitialLevel >= 0 && total > max)
                    issues.Add(label + " starting level " + total + " is above " + max + ".");
            }
        }

        private static void CheckHullWreck(string label, SpaceHullDef hull, SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(hull.Wreck))
                return;

            if (definitions.Objects == null || !definitions.TryGetObject(hull.Wreck, out SpaceObjectDef body) || body == null)
            {
                issues.Add(label + " Wreck '" + hull.Wreck + "' was not found.");
                return;
            }

            if (body.ObjectType != SpaceObjectType.Wreck)
                issues.Add(label + " Wreck '" + hull.Wreck + "' is not a wreck object.");
        }

        private static void CheckHullPerks(string label, SpaceHullDef hull, SpaceDefinitionsManager definitions, List<string> issues)
        {
            List<string> perkIds = hull.PerkIds;
            if (perkIds == null || perkIds.Count == 0)
                return;

            for (int i = 0; i < perkIds.Count; i++)
            {
                string perkId = perkIds[i];
                if (string.IsNullOrWhiteSpace(perkId))
                {
                    issues.Add(label + " perk " + i + " has an empty id.");
                    continue;
                }

                if (definitions == null || !definitions.TryGetPerk(perkId, out SpacePerkDef perk) || perk == null)
                    issues.Add(label + " perk '" + perkId + "' was not found.");
            }
        }

        private static bool AcceptsOnly(List<SpaceSlotType> slotTypes, SpaceSlotType required)
        {
            if (slotTypes == null || slotTypes.Count == 0)
                return false;

            for (int i = 0; i < slotTypes.Count; i++)
            {
                if (slotTypes[i] != required)
                    return false;
            }

            return true;
        }

        private static void CheckPlacements(string label, SpaceSectorDef sector, SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (sector.Placements == null || sector.Placements.Count == 0)
            {
                issues.Add(label + " has no placements.");
                return;
            }

            int spawns = 0;
            for (int i = 0; i < sector.Placements.Count; i++)
            {
                SpaceSectorPlacement placement = sector.Placements[i];
                string placementLabel = label + " placement " + i;
                if (placement == null || string.IsNullOrWhiteSpace(placement.ObjectId))
                {
                    issues.Add(placementLabel + " has no object id.");
                    continue;
                }

                if (!IsFinite(placement.X) || !IsFinite(placement.Y) || !IsFinite(placement.Z) || !IsFinite(placement.Yaw))
                    issues.Add(placementLabel + " pose is not finite.");

                if (definitions.Objects == null || !definitions.Objects.TryGetValue(placement.ObjectId, out SpaceObjectDef body) || body == null)
                {
                    issues.Add(placementLabel + " points at missing object '" + placement.ObjectId + "'.");
                    continue;
                }

                if (!body.IsUsable())
                    issues.Add(placementLabel + " points at unusable object '" + placement.ObjectId + "'.");

                if (body.ObjectType == SpaceObjectType.Spawn)
                    spawns++;
            }

            if (spawns == 0)
                issues.Add(label + " has no spawn point.");
        }

        private static void CheckCommandIds(string label, List<string> commandIds, SpaceDefinitionsManager definitions, List<string> issues)
        {
            if (commandIds == null)
                return;

            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < commandIds.Count; i++)
            {
                string commandId = commandIds[i];
                if (string.IsNullOrEmpty(commandId) || !seen.Add(commandId))
                {
                    issues.Add(label + " CommandIds has an empty or repeated id.");
                    continue;
                }

                if (definitions.Commands == null
                    || !definitions.Commands.TryGetValue(commandId, out SpaceCommandDef command)
                    || command == null
                    || !command.IsUsable())
                    issues.Add(label + " CommandIds points at missing command '" + commandId + "'.");
            }
        }

        private static void CheckSprite(string label, string field, string path, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                issues.Add(label + " " + field + " is empty.");
                return;
            }

            if (Resources.Load<Sprite>(path) == null)
                issues.Add(label + " " + field + " sprite was not found: " + path);
        }

        private static void CheckPrefab(string label, string field, string path, bool required, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                if (required)
                    issues.Add(label + " " + field + " is empty.");
                return;
            }

            if (Resources.Load<GameObject>(path) == null)
                issues.Add(label + " " + field + " prefab was not found: " + path);
        }

        private static void RequireText(string label, string field, string value, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(value))
                issues.Add(label + " " + field + " is empty.");
        }

        private static void RequireUnique<T>(string label, string field, List<T> values, List<string> issues)
        {
            if (values == null || values.Count == 0)
            {
                issues.Add(label + " " + field + " is empty.");
                return;
            }

            HashSet<T> seen = new HashSet<T>();
            for (int i = 0; i < values.Count; i++)
            {
                if (!seen.Add(values[i]))
                {
                    issues.Add(label + " " + field + " repeats a value.");
                    return;
                }
            }
        }

        private static void RequireType(HashSet<SpaceQueueType> types, SpaceQueueType type, List<string> issues)
        {
            if (!types.Contains(type))
                issues.Add("Timed targets: missing type " + type + ".");
        }

        private static bool HasRow(List<SpaceModuleSizeParameters> rows)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] != null)
                    return true;
            }

            return false;
        }

        private static bool SceneExists(string sceneName)
        {
            string[] guids = AssetDatabase.FindAssets(sceneName + " t:Scene");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName)
                    return true;
            }

            return false;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
