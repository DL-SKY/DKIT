using System.Linq;
using Modules.Cheats.Scripts.Editor.Core;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace Modules.Roguelike.Scripts.Editor.Cheats.Sections
{
    /// <summary>
    /// Characters of the profile with their items and current numbers.
    /// </summary>
    public sealed class RoguelikeCharactersCheatSection : CheatSectionBase
    {
        public override string Id => "Characters";

        public override int Order => -998;

        public override void DrawContent()
        {
            RoguelikeStateManager stateManager = Resolve<RoguelikeStateManager>();
            if (stateManager == null || !stateManager.IsReady)
            {
                DrawHelpInfo("Нужен Play и загруженный профиль.");
                return;
            }

            RoguelikeProfile profile = stateManager.State;
            EditorGUILayout.LabelField("Characters: " + profile.Characters.Count + ", stash items: " + profile.Stash.Items.Count);

            // Copied: buttons change the list while it is drawn.
            foreach (RoguelikeCharacterState character in profile.Characters.ToList())
                DrawCharacter(stateManager, character);

            using (new EditorGUI.DisabledScope(profile.Raid != null))
            {
                foreach (string classId in Resolve<RoguelikeDefinitionsManager>().Classes.Keys)
                {
                    if (GUILayout.Button("Replace the first character with " + classId, GUILayout.Height(24f)))
                        ReplaceFirst(stateManager, classId);
                }
            }

            if (profile.Raid != null)
                DrawHelpInfo("Пересоздать персонажа можно без вылазки: сначала Drop raid в секции Raid.");
        }

        private void DrawCharacter(RoguelikeStateManager stateManager, RoguelikeCharacterState character)
        {
            bool isInRaid = stateManager.State.Raid?.CharacterId == character.Id;
            DrawSectionHeader((string.IsNullOrEmpty(character.Name) ? "No name" : character.Name) + ", " + character.Sex + " " + character.RaceId + " " + character.ClassId + ", level " + character.Level + (isInRaid ? ", in the raid" : ""));
            EditorGUI.indentLevel++;
            DrawStats(character, isInRaid ? stateManager.State.Raid.Hero?.Health : null);
            // In a raid equipping takes a turn, so it is done from the raid inventory.
            using (new EditorGUI.DisabledScope(isInRaid))
            {
                foreach (RoguelikeItemState item in character.Items.ToList())
                    DrawItem(character, item);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawStats(RoguelikeCharacterState character, int? health)
        {
            RoguelikeCharacterStats stats = Resolve<RoguelikeCharacterCalculator>().Calculate(character);
            if (stats == null)
            {
                EditorGUILayout.HelpBox("Класс или раса персонажа не найдены.", MessageType.Error);
                return;
            }

            EditorGUILayout.LabelField("health " + (health.HasValue ? health + "/" : "") + stats.MaxHealth + ", armor class " + stats.ArmorClass
                + ", backpack " + stats.BackpackUsed + "/" + stats.BackpackSize);
            EditorGUILayout.LabelField("strength " + stats.Stats.Strength + ", dexterity " + stats.Stats.Dexterity
                + ", magic " + stats.Stats.Magic + ", luck " + stats.Stats.Luck);
            foreach (RoguelikeWeaponStats weapon in stats.Weapons)
                EditorGUILayout.LabelField(weapon.ItemId + ": attack " + weapon.AttackBonus.ToString("+0;-0;0")
                    + ", damage " + weapon.Damage.Min + "-" + weapon.Damage.Max + ", range " + weapon.Range);
        }

        private static void DrawItem(RoguelikeCharacterState character, RoguelikeItemState item)
        {
            string slots = string.Join(", ", character.Equipment.Where(pair => pair.Value == item.Uid).Select(pair => pair.Key));
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(item.ItemId + ": " + (slots.Length == 0 ? "backpack" : slots));
            RoguelikeDefinitionsManager definitions = Resolve<RoguelikeDefinitionsManager>();
            if (definitions.Races.TryGetValue(character.RaceId, out RoguelikeRaceDef race)
                && definitions.Items.TryGetValue(item.ItemId, out RoguelikeItemDef definition))
            {
                foreach (RoguelikeSlotDef slot in race.Slots)
                {
                    if (definition.SlotTypes.Contains(slot.Type) && GUILayout.Button(slot.Id, GUILayout.Width(80f)))
                        Resolve<RoguelikeEquipmentLogic>().TryEquip(character.Id, item.Uid, slot.Id);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private static void ReplaceFirst(RoguelikeStateManager stateManager, string classId)
        {
            string oldId = stateManager.State.Characters.FirstOrDefault()?.Id;
            // The old one is lost only when the new one is ready.
            string raceId = Resolve<RoguelikeDefinitionsManager>().Races.Keys.First();
            RoguelikeCharacterState character = Resolve<RoguelikeCharacterFactory>().Create(classId, raceId);
            if (character != null)
                Resolve<RoguelikeLookLogic>().Complete(character, stateManager.State.Characters);

            if (stateManager.AddCharacter(character) && oldId != null)
                stateManager.RemoveCharacter(oldId);
        }

        private static T Resolve<T>() where T : class
        {
            return Application.isPlaying && ProjectContext.HasInstance
                ? ProjectContext.Instance.Container.TryResolve<T>()
                : null;
        }
    }
}
