using System.Collections.Generic;
using System.Linq;
using Modules.Cheats.Scripts.Editor.Core;
using Modules.Roguelike.Scripts.Editor.Levels;
using Modules.Roguelike.Scripts.Editor.Rooms;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace Modules.Roguelike.Scripts.Editor.Cheats.Sections
{
    public sealed class RoguelikeDefinitionsCheatSection : CheatSectionBase
    {
        private List<string> _definitionIssues;

        public override string Id => "Definitions";

        public override int Order => -998;

        public override void DrawContent()
        {
            if (GUILayout.Button("Open room editor", GUILayout.Height(24f)))
                RoguelikeRoomsEditorWindow.Open();

            if (GUILayout.Button("Open level editor", GUILayout.Height(24f)))
                RoguelikeLevelWindow.Open();

            DrawDefinitionTest();
            EditorGUILayout.Space(6f);

            RoguelikeDefinitionsManager definitions = TryGetDefinitions();
            if (definitions == null || !definitions.IsReady)
            {
                DrawHelpInfo("Нет RoguelikeDefinitionsManager.");
                return;
            }

            DrawSectionHeader("Roguelike.DefinitionsManager:");
            EditorGUILayout.Space(2f);
            DrawCameraSettings(definitions.CameraSettings);
            DrawRooms(definitions.Rooms);
            DrawLevels(definitions.Levels);
            EditorGUILayout.LabelField("Styles: " + string.Join(", ", definitions.Styles.Keys));
            DrawRules(definitions.Rules);
            DrawClasses(definitions.Classes);
            DrawRaces(definitions.Races);
            DrawItems(definitions.Items);
            DrawEnemies(definitions.Enemies);
        }

        private void DrawDefinitionTest()
        {
            if (GUILayout.Button("Test definitions", GUILayout.Height(24f)))
                _definitionIssues = RoguelikeDefinitionsValidation.Test();

            if (_definitionIssues == null)
                return;

            if (_definitionIssues.Count == 0)
            {
                DrawHelpInfo("Definitions are valid.");
                return;
            }

            EditorGUILayout.HelpBox(_definitionIssues.Count + " problem(s).", MessageType.Warning);
            for (int i = 0; i < _definitionIssues.Count; i++)
                EditorGUILayout.LabelField(_definitionIssues[i], EditorStyles.wordWrappedMiniLabel);
        }

        private static RoguelikeDefinitionsManager TryGetDefinitions()
        {
            if (!Application.isPlaying || !ProjectContext.HasInstance)
                return null;

            return ProjectContext.Instance.Container.TryResolve<RoguelikeDefinitionsManager>();
        }

        private static void DrawCameraSettings(RoguelikeCameraSettingsDef settings)
        {
            EditorGUILayout.LabelField("Camera:");
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField("field of view " + settings.FieldOfView);
            EditorGUILayout.LabelField("look to the sides " + settings.LookYawLimit + ", up and down " + settings.LookPitchLimit);
            EditorGUILayout.LabelField("look per screen width " + settings.LookDegreesPerScreenWidth + ", return seconds " + settings.LookReturnSeconds);
            EditorGUI.indentLevel--;
        }

        private static void DrawRooms(IReadOnlyDictionary<string, RoguelikeRoomDef> rooms)
        {
            EditorGUILayout.LabelField("Rooms: " + rooms.Count);
            EditorGUI.indentLevel++;
            foreach (RoguelikeRoomDef room in rooms.Values)
                EditorGUILayout.LabelField(room.Id + " (" + room.Type + ")");
            EditorGUI.indentLevel--;
        }

        private static void DrawLevels(IReadOnlyDictionary<string, RoguelikeLevelDef> levels)
        {
            EditorGUILayout.LabelField("Levels: " + levels.Count);
            EditorGUI.indentLevel++;
            foreach (RoguelikeLevelDef level in levels.Values)
                EditorGUILayout.LabelField(level.Id + " (" + level.RoomCount + " rooms, " + level.Style + ")");
            EditorGUI.indentLevel--;
        }

        private static void DrawRules(RoguelikeRulesDef rules)
        {
            EditorGUILayout.LabelField("Rules: backpack slots " + rules.BackpackSlots + ", critical hit " + rules.MinCritChance + "-" + rules.MaxCritChance + "%");
        }

        private static void DrawClasses(IReadOnlyDictionary<string, RoguelikeClassDef> classes)
        {
            EditorGUILayout.LabelField("Classes: " + classes.Count);
            EditorGUI.indentLevel++;
            foreach (RoguelikeClassDef definition in classes.Values)
            {
                RoguelikeStatsDef stats = definition.Stats;
                EditorGUILayout.LabelField(definition.Id + " (health " + definition.MaxHealth + ", +" + definition.HealthPerLevel + " per level, armor class " + definition.BaseArmorClass + ")");
                EditorGUI.indentLevel++;
                EditorGUILayout.LabelField("strength " + stats.Strength + ", dexterity " + stats.Dexterity + ", magic " + stats.Magic + ", luck " + stats.Luck);
                EditorGUILayout.LabelField("items: " + string.Join(", ", definition.StartingItems.Select(item => item.Id + " x" + item.Count)));
                EditorGUILayout.LabelField("skills: " + string.Join(", ", definition.Skills));
                EditorGUI.indentLevel--;
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawRaces(IReadOnlyDictionary<string, RoguelikeRaceDef> races)
        {
            EditorGUILayout.LabelField("Races: " + races.Count);
            EditorGUI.indentLevel++;
            foreach (RoguelikeRaceDef race in races.Values)
                EditorGUILayout.LabelField(race.Id + " (" + string.Join(", ", race.Slots.Select(slot => slot?.Id)) + ")");
            EditorGUI.indentLevel--;
        }

        private static void DrawItems(IReadOnlyDictionary<string, RoguelikeItemDef> items)
        {
            EditorGUILayout.LabelField("Items: " + items.Count);
            EditorGUI.indentLevel++;
            foreach (RoguelikeItemDef item in items.Values)
            {
                string text = item.Id + " (" + item.Type + ", " + string.Join("/", item.SlotTypes) + " x" + item.SlotCount
                    + ", armor class " + item.ArmorClass;
                if (item.Weapon != null)
                    text += ", damage " + GetDamageText(item.Weapon.Damage);

                EditorGUILayout.LabelField(text + ")");
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawEnemies(IReadOnlyDictionary<string, RoguelikeEnemyDef> enemies)
        {
            EditorGUILayout.LabelField("Enemies: " + enemies.Count);
            EditorGUI.indentLevel++;
            foreach (RoguelikeEnemyDef enemy in enemies.Values)
                EditorGUILayout.LabelField(enemy.Id + " (health " + enemy.MaxHealth + ", armor class " + enemy.ArmorClass
                    + ", attack +" + enemy.AttackBonus + ", damage " + GetDamageText(enemy.Damage) + ")");
            EditorGUI.indentLevel--;
        }

        private static string GetDamageText(string text)
        {
            return RoguelikeDamage.TryParse(text, out RoguelikeDamage damage, out string error)
                ? text + " = " + damage.Min + "-" + damage.Max
                : text + " (" + error + ")";
        }
    }
}
