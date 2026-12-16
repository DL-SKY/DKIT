using System;
using System.Collections.Generic;
using Modules.Cheats.Scripts.Editor.Core;
using Modules.Space.Scripts.Editor.Cheats;
using Modules.Space.Scripts.Implementation.Definitions;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace Modules.Space.Scripts.Editor.Cheats.Sections
{
    public sealed class SpaceDefinitionsCheatSection : CheatSectionBase
    {
        private List<string> _definitionIssues;
        private bool _definitionTestRan;

        public override string Id => "Definitions";

        public override int Order => -998;

        public override void DrawContent()
        {
            DrawDefinitionTest();
            EditorGUILayout.Space(6f);

            SpaceDefinitionsManager definitions = TryGetDefinitions();
            if (definitions == null || !definitions.IsReady)
            {
                EditorGUILayout.HelpBox("Нет SpaceDefinitionsManager.", MessageType.Info);
                return;
            }

            DrawSectionHeader("Space.DefinitionsManager:");
            EditorGUILayout.Space(2f);
            DrawHulls(definitions);
            DrawNonPlayerCharacters(definitions);
            DrawSkills(definitions);
            DrawModules(definitions);
            DrawAmmo(definitions);
            DrawCommands(definitions);
            DrawTimedTargets(definitions);
            DrawObjects(definitions);
            DrawSectors(definitions);
            DrawCameraSettings(definitions);
            DrawLootSettings(definitions);
            DrawMarkerIcons(definitions);
        }

        private void DrawDefinitionTest()
        {
            if (GUILayout.Button("Test definitions", GUILayout.Height(24f)))
            {
                _definitionIssues = SpaceDefinitionsValidation.Test();
                _definitionTestRan = true;
            }

            if (!_definitionTestRan)
                return;

            if (_definitionIssues == null || _definitionIssues.Count == 0)
            {
                EditorGUILayout.HelpBox("Definitions are valid.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox(_definitionIssues.Count + " problem(s).", MessageType.Warning);
            for (int i = 0; i < _definitionIssues.Count; i++)
                EditorGUILayout.LabelField(_definitionIssues[i], EditorStyles.wordWrappedMiniLabel);
        }

        private static SpaceDefinitionsManager TryGetDefinitions()
        {
            if (!Application.isPlaying || !ProjectContext.HasInstance)
                return null;

            return ProjectContext.Instance.Container.TryResolve<SpaceDefinitionsManager>();
        }

        private static void DrawSkills(SpaceDefinitionsManager definitions)
        {
            EditorGUILayout.LabelField("Skills:");
            EditorGUI.indentLevel++;
            SpaceSkillsSettingsDef settings = definitions.SkillsSettings;
            int initial = settings != null ? settings.InitialLevel : 0;
            EditorGUILayout.LabelField("InitialLevel " + initial);
            List<string> ids = SortedIds(definitions.Skills);
            if (ids.Count == 0)
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++)
            {
                definitions.TryGetSkill(ids[i], out SpaceSkillDef skill);
                if (skill == null)
                    continue;

                int levels = skill.Levels != null ? skill.Levels.Count : 0;
                string flags = skill.Hidden ? " hidden" : "";
                if (skill.Disabled)
                    flags += " disabled";

                EditorGUILayout.LabelField((i + 1) + ". " + ids[i] + "  levels " + levels + flags);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawHulls(SpaceDefinitionsManager definitions)
        {
            EditorGUILayout.LabelField("Hulls:");
            EditorGUI.indentLevel++;
            List<string> ids = SortedIds(definitions.Hulls);
            if (ids.Count == 0)
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++)
            {
                SpaceHullDef hull = definitions.Hulls[ids[i]];
                int slotCount = hull.Slots != null ? hull.Slots.Count : 0;
                int commandCount = hull.CommandIds != null ? hull.CommandIds.Count : 0;
                string visual = string.IsNullOrEmpty(hull.VisualResourcesPath) ? "—" : hull.VisualResourcesPath;
                string wreck = string.IsNullOrEmpty(hull.Wreck) ? "—" : hull.Wreck;
                string icon = string.IsNullOrEmpty(hull.IconResourcesPath) ? "—" : hull.IconResourcesPath;
                EditorGUILayout.LabelField((i + 1) + ". " + hull.Id + "  " + hull.SizeType + ", slots " + slotCount + ", cargo " + hull.CargoCells + ", commands " + commandCount + ", camera " + hull.CameraDistance + ", radius " + hull.Radius + ", maneuver " + hull.ManeuverabilityDegreesPerSecond + ", hull " + hull.HullStrength + ", visual " + visual + ", wreck " + wreck + ", icon " + icon);
                DrawDamageModifiers(hull.DamageModifiers);
                DrawHullSlots(hull);
                DrawHullPerks(hull);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawNonPlayerCharacters(SpaceDefinitionsManager definitions)
        {
            EditorGUILayout.LabelField("Non-player characters:");
            EditorGUI.indentLevel++;
            List<string> ids = SortedIds(definitions.NonPlayerCharacters);
            if (ids.Count == 0)
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++)
            {
                SpaceNonPlayerCharacterDef nonPlayer = definitions.NonPlayerCharacters[ids[i]];
                int modules = nonPlayer.ModuleIds != null ? nonPlayer.ModuleIds.Count : 0;
                int perks = nonPlayer.PerkIds != null ? nonPlayer.PerkIds.Count : 0;
                int skills = nonPlayer.Skills != null ? nonPlayer.Skills.Count : 0;
                EditorGUILayout.LabelField((i + 1) + ". " + nonPlayer.Id + "  hull " + nonPlayer.HullId + ", " + nonPlayer.Relation + ", modules " + modules + ", perks " + perks + ", skills " + skills);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawHullSlots(SpaceHullDef hull)
        {
            List<SpaceHullSlotDef> slots = hull != null ? hull.Slots : null;
            if (slots == null)
                return;

            for (int i = 0; i < slots.Count; i++)
            {
                SpaceHullSlotDef slot = slots[i];
                if (slot == null)
                {
                    EditorGUILayout.LabelField("    " + (i + 1) + ". empty");
                    continue;
                }

                EditorGUILayout.LabelField("    " + (i + 1) + ". " + SpaceSlotTypes.Format(slot.SlotTypes) + " " + slot.SizeType);
            }
        }

        private static void DrawHullPerks(SpaceHullDef hull)
        {
            List<string> perkIds = hull != null ? hull.PerkIds : null;
            if (perkIds == null || perkIds.Count == 0)
                return;

            EditorGUILayout.LabelField("    perks " + string.Join(", ", perkIds.ToArray()));
        }

        private static void DrawModules(SpaceDefinitionsManager definitions)
        {
            EditorGUILayout.LabelField("Modules:");
            EditorGUI.indentLevel++;
            List<string> ids = SortedIds(definitions.Modules);
            if (ids.Count == 0)
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++)
            {
                SpaceModuleDef module = definitions.Modules[ids[i]];
                int parameterCount = module.SizeParameters != null ? module.SizeParameters.Count : 0;
                int commandCount = module.CommandIds != null ? module.CommandIds.Count : 0;
                string engine = module.SlotType == SpaceSlotType.Engine
                    ? ", size parameters " + parameterCount
                    : "";
                string shield = module.SlotType == SpaceSlotType.Shield
                    ? ", shield " + module.ShieldPoints
                    : "";
                string weapon = module.SlotType == SpaceSlotType.Weapon
                    ? FormatWeaponRows(module) + FormatWeaponChamber(module)
                    : "";
                string icon = string.IsNullOrEmpty(module.IconResourcesPath) ? "—" : module.IconResourcesPath;
                EditorGUILayout.LabelField((i + 1) + ". " + module.Id + "  " + module.SlotType + " " + module.SizeType + ", stack " + module.MaxStack + ", commands " + commandCount + engine + shield + weapon + ", icon " + icon);
                DrawDamageModifiers(module.DamageModifiers);
            }

            EditorGUI.indentLevel--;
        }

        private static string FormatWeaponRows(SpaceModuleDef module)
        {
            List<SpaceModuleSizeParameters> rows = module != null ? module.SizeParameters : null;
            if (rows == null || rows.Count == 0)
                return "";

            string text = "";
            for (int i = 0; i < rows.Count; i++)
            {
                SpaceModuleSizeParameters row = rows[i];
                if (row == null)
                    continue;

                text += ", " + row.SizeType + " range " + row.RangeMeters + " rateMilli " + row.ShotsPerSecondMilli + " tracking " + row.TrackingDegreesPerSecond;
            }

            return text;
        }

        private static string FormatWeaponChamber(SpaceModuleDef module)
        {
            if (module == null)
                return "";

            return ", ammo " + module.AmmoType + " " + module.AmmoSize
                + ", magazine " + module.MagazineCount
                + ", reload " + module.ReloadMs
                + ", critMilli " + module.CritChanceMilli;
        }

        private static void DrawDamageModifiers(List<SpaceDamageModifier> modifiers)
        {
            if (modifiers == null || modifiers.Count == 0)
                return;

            for (int i = 0; i < modifiers.Count; i++)
            {
                SpaceDamageModifier modifier = modifiers[i];
                if (modifier == null)
                    continue;

                EditorGUILayout.LabelField("    " + modifier.Type + " " + modifier.DeltaMilli + " " + modifier.Layer);
            }
        }

        private static void DrawAmmo(SpaceDefinitionsManager definitions)
        {
            EditorGUILayout.LabelField("Ammo:");
            EditorGUI.indentLevel++;
            List<string> ids = SortedIds(definitions.Ammo);
            if (ids.Count == 0)
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++)
            {
                definitions.TryGetAmmo(ids[i], out SpaceAmmoDef ammo);
                if (ammo == null)
                    continue;

                EditorGUILayout.LabelField((i + 1) + ". " + ammo.Id + "  " + ammo.AmmoType + " " + ammo.SizeType + ", stack " + ammo.MaxStack);
                DrawAmmoTargets(ammo);
                DrawAmmoDamage(ammo);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawAmmoTargets(SpaceAmmoDef ammo)
        {
            List<SpaceAmmoTargetSize> rows = ammo.TargetSizeMilli;
            if (rows == null)
                return;

            for (int i = 0; i < rows.Count; i++)
            {
                SpaceAmmoTargetSize row = rows[i];
                if (row == null)
                    continue;

                EditorGUILayout.LabelField("    target " + row.SizeType + " milli " + row.Milli);
            }
        }

        private static void DrawAmmoDamage(SpaceAmmoDef ammo)
        {
            List<SpaceDamageAmount> rows = ammo.DamageTypes;
            if (rows == null)
                return;

            for (int i = 0; i < rows.Count; i++)
            {
                SpaceDamageAmount row = rows[i];
                if (row == null)
                    continue;

                EditorGUILayout.LabelField("    " + row.Type + " " + row.Amount);
            }
        }

        private static void DrawCommands(SpaceDefinitionsManager definitions)
        {
            EditorGUILayout.LabelField("Commands:");
            EditorGUI.indentLevel++;
            List<string> ids = SortedIds(definitions.Commands);
            if (ids.Count == 0)
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++)
            {
                SpaceCommandDef command = definitions.Commands[ids[i]];
                int typeCount = command.ObjectTypes != null ? command.ObjectTypes.Count : 0;
                int relationCount = command.Relations != null ? command.Relations.Count : 0;
                string icon = string.IsNullOrEmpty(command.IconResourcesPath) ? "—" : command.IconResourcesPath;
                EditorGUILayout.LabelField((i + 1) + ". " + command.Id + "  " + command.CommandType + ", order " + command.PriorityOrder + ", types " + typeCount + ", relations " + relationCount + ", " + command.Name + ", icon " + icon);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawTimedTargets(SpaceDefinitionsManager definitions)
        {
            EditorGUILayout.LabelField("Timed targets:");
            EditorGUI.indentLevel++;
            List<string> ids = SortedIds(definitions.TimedTargets);
            if (ids.Count == 0)
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++)
            {
                SpaceTimedTargetDef target = definitions.TimedTargets[ids[i]];
                EditorGUILayout.LabelField((i + 1) + ". " + target.Id + "  " + target.Type + "  " + target.BaseTimeMs + " ms");
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawObjects(SpaceDefinitionsManager definitions)
        {
            EditorGUILayout.LabelField("Objects:");
            EditorGUI.indentLevel++;
            List<string> ids = SortedIds(definitions.Objects);
            if (ids.Count == 0)
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++)
            {
                SpaceObjectDef body = definitions.Objects[ids[i]];
                string visual = string.IsNullOrEmpty(body.VisualResourcesPath) ? "—" : body.VisualResourcesPath;
                EditorGUILayout.LabelField((i + 1) + ". " + body.Id + "  " + body.ObjectType + ", scale " + body.UniformScale + ", radius " + body.Radius + ", visual " + visual);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawSectors(SpaceDefinitionsManager definitions)
        {
            EditorGUILayout.LabelField("Sectors:");
            EditorGUI.indentLevel++;
            List<string> ids = SortedIds(definitions.Sectors);
            if (ids.Count == 0)
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++)
            {
                SpaceSectorDef sector = definitions.Sectors[ids[i]];
                int placementCount = sector.Placements != null ? sector.Placements.Count : 0;
                int spawnCount = CountSpawns(definitions, sector);
                EditorGUILayout.LabelField((i + 1) + ". " + sector.Id + "  scene " + sector.SceneName + ", placements " + placementCount + ", spawns " + spawnCount);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawCameraSettings(SpaceDefinitionsManager definitions)
        {
            SpaceCameraSettingsDef settings = definitions.CameraSettings;
            EditorGUILayout.LabelField("Camera:");
            EditorGUI.indentLevel++;
            if (settings == null)
            {
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);
                EditorGUI.indentLevel--;
                return;
            }

            EditorGUILayout.LabelField("distance " + settings.MinDistance + ".." + settings.MaxDistance);
            EditorGUILayout.LabelField("yaw " + settings.DefaultYaw + "  pitch " + settings.DefaultPitch + "  " + settings.MinPitch + ".." + settings.MaxPitch);
            EditorGUILayout.LabelField("degrees/pixel " + settings.DegreesPerPixel + "  scroll " + settings.ScrollStep + "  drag " + settings.DragThresholdPixels);
            EditorGUI.indentLevel--;
        }

        private static void DrawLootSettings(SpaceDefinitionsManager definitions)
        {
            SpaceLootSettingsDef settings = definitions.LootSettings;
            EditorGUILayout.LabelField("Loot:");
            EditorGUI.indentLevel++;
            if (settings == null)
            {
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);
                EditorGUI.indentLevel--;
                return;
            }

            EditorGUILayout.LabelField("range " + settings.LootMeters + " m");
            EditorGUI.indentLevel--;
        }

        private static void DrawMarkerIcons(SpaceDefinitionsManager definitions)
        {
            SpaceMarkerSettingsDef icons = definitions.MarkerSettings;
            EditorGUILayout.LabelField("Marker settings:");
            EditorGUI.indentLevel++;
            if (icons == null)
            {
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);
                EditorGUI.indentLevel--;
                return;
            }

            EditorGUILayout.LabelField("menu radius " + icons.MenuRadius);
            if (icons.Icons == null || icons.Icons.Count == 0)
            {
                EditorGUILayout.LabelField("—", EditorStyles.miniLabel);
                EditorGUI.indentLevel--;
                return;
            }

            for (int i = 0; i < icons.Icons.Count; i++)
            {
                SpaceMarkerTypeIcon entry = icons.Icons[i];
                if (entry == null)
                    continue;

                string path = string.IsNullOrEmpty(entry.IconResourcesPath) ? "—" : entry.IconResourcesPath;
                EditorGUILayout.LabelField((i + 1) + ". " + entry.ObjectType + "  " + path);
            }

            EditorGUI.indentLevel--;
        }

        private static int CountSpawns(SpaceDefinitionsManager definitions, SpaceSectorDef sector)
        {
            int count = 0;
            if (sector.Placements == null)
                return count;

            for (int i = 0; i < sector.Placements.Count; i++)
            {
                SpaceSectorPlacement placement = sector.Placements[i];
                if (placement == null
                    || string.IsNullOrEmpty(placement.ObjectId)
                    || definitions.Objects == null
                    || !definitions.Objects.TryGetValue(placement.ObjectId, out SpaceObjectDef body))
                    continue;

                if (body.ObjectType == SpaceObjectType.Spawn)
                    count++;
            }

            return count;
        }

        private static List<string> SortedIds<T>(IReadOnlyDictionary<string, T> source)
        {
            List<string> ids = new List<string>();
            if (source == null)
                return ids;

            foreach (KeyValuePair<string, T> pair in source)
                ids.Add(pair.Key);

            ids.Sort(StringComparer.Ordinal);
            return ids;
        }
    }
}
