using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEditor;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Levels
{
    /// <summary>
    /// Fields of level loot. An item with zero weight is not in the list.
    /// </summary>
    public sealed class RoguelikeLootDrawer
    {
        private const float NAME_WIDTH = 150f;
        private const float NUMBER_WIDTH = 50f;

        /// <returns>True when something was changed.</returns>
        public bool Draw(RoguelikeLootDef loot, IEnumerable<string> itemIds)
        {
            EditorGUI.BeginChangeCheck();
            EditorGUI.indentLevel++;
            loot.MinItems = DrawCount("Min items", loot.MinItems);
            loot.MaxItems = DrawCount("Max items", loot.MaxItems);
            loot.PropertyChance = EditorGUILayout.IntSlider("Properties, %", loot.PropertyChance, 0, 100);
            loot.ChestCount = DrawCount("Chests", loot.ChestCount);
            loot.ChestItemCount = DrawCount("Items in a chest", loot.ChestItemCount);
            loot.ChestGold = EditorGUILayout.DelayedTextField("Gold in a chest", loot.ChestGold);
            loot.GoldCount = DrawCount("Piles of gold", loot.GoldCount);
            loot.Gold = EditorGUILayout.DelayedTextField("Gold in a pile", loot.Gold);
            string sureItems = EditorGUILayout.DelayedTextField("Sure items, by comma", string.Join(", ", loot.SureItems));
            loot.SureItems = sureItems.Split(',').Select(id => id.Trim()).Where(id => id.Length > 0).ToList();
            EditorGUI.indentLevel--;

            DrawCaptions("Weight", "Min", "Max", "Rare");
            foreach (string id in itemIds.Union(loot.Items.Select(item => item.Id)).OrderBy(id => id, StringComparer.Ordinal).ToList())
                DrawItem(loot.Items, id);

            loot.Items.RemoveAll(item => item.Weight <= 0);
            return EditorGUI.EndChangeCheck();
        }

        private static int DrawCount(string caption, int value)
        {
            return Mathf.Max(EditorGUILayout.IntField(caption, value), 0);
        }

        private static void DrawItem(List<RoguelikeLootItemDef> items, string id)
        {
            RoguelikeLootItemDef item = items.Find(other => other.Id == id);
            if (item == null)
            {
                item = new RoguelikeLootItemDef { Id = id, MinCount = 1, MaxCount = 1 };
                items.Add(item);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(id, GUILayout.Width(NAME_WIDTH));
                item.Weight = EditorGUILayout.IntField(item.Weight, GUILayout.Width(NUMBER_WIDTH));
                item.MinCount = EditorGUILayout.IntField(item.MinCount, GUILayout.Width(NUMBER_WIDTH));
                item.MaxCount = EditorGUILayout.IntField(item.MaxCount, GUILayout.Width(NUMBER_WIDTH));
                item.IsRare = EditorGUILayout.Toggle(item.IsRare, GUILayout.Width(NUMBER_WIDTH));
            }
        }

        private static void DrawCaptions(params string[] captions)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Item", GUILayout.Width(NAME_WIDTH));
                foreach (string caption in captions)
                    GUILayout.Label(caption, GUILayout.Width(NUMBER_WIDTH));
            }
        }
    }
}
