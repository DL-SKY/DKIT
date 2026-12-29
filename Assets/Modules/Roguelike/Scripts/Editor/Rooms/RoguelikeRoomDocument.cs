using System.Collections.Generic;
using Modules.Roguelike.Scripts.Editor.Cheats;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Rooms
{
    /// <summary>
    /// Working copy of a room. It is a ScriptableObject so that Unity Undo and domain reload keep it.
    /// </summary>
    public sealed class RoguelikeRoomDocument : ScriptableObject
    {
        public RoguelikeRoomType Type;
        public List<string> Rows = new List<string>();
        public int Weight = 1;
        public int MinDepth = 1;
        public bool HasMaxDepth;
        public int MaxDepth = 1;
        public bool IsTransformLocked;

        public int Width => Rows.Count == 0 ? 0 : Rows[0].Length;
        public int Height => Rows.Count;

        /// <summary>
        /// Copies the definition. Broken rows are padded with void to a rectangle, otherwise they cannot be drawn.
        /// </summary>
        public void Load(RoguelikeRoomDef definition)
        {
            Type = definition.Type;
            Weight = definition.Weight;
            MinDepth = definition.MinDepth;
            HasMaxDepth = definition.MaxDepth.HasValue;
            MaxDepth = definition.MaxDepth ?? definition.MinDepth;
            IsTransformLocked = definition.IsTransformLocked;

            List<string> source = definition.Rows ?? new List<string>();
            int width = RoguelikeRoomsValidation.MIN_SIZE;
            foreach (string row in source)
                width = Mathf.Max(width, row?.Length ?? 0);

            Rows = new List<string>();
            foreach (string row in source)
                Rows.Add((row ?? string.Empty).PadRight(width, RoguelikeRoomSymbols.VOID));

            while (Rows.Count < RoguelikeRoomsValidation.MIN_SIZE)
                Rows.Add(new string(RoguelikeRoomSymbols.VOID, width));
        }

        public RoguelikeRoomDef ToDefinition(string id)
        {
            return new RoguelikeRoomDef
            {
                Id = id,
                Type = Type,
                Rows = new List<string>(Rows),
                Weight = Weight,
                MinDepth = MinDepth,
                MaxDepth = HasMaxDepth ? MaxDepth : (int?)null,
                IsTransformLocked = IsTransformLocked,
            };
        }

        public void SetCell(int row, int column, char symbol)
        {
            char[] cells = Rows[row].ToCharArray();
            cells[column] = symbol;
            Rows[row] = new string(cells);
        }

        public void AddRow(bool isTop)
        {
            Rows.Insert(isTop ? 0 : Rows.Count, new string(RoguelikeRoomSymbols.WALL, Width));
        }

        public void RemoveRow(bool isTop)
        {
            Rows.RemoveAt(isTop ? 0 : Rows.Count - 1);
        }

        public void AddColumn(bool isLeft)
        {
            for (int row = 0; row < Rows.Count; row++)
                Rows[row] = isLeft ? RoguelikeRoomSymbols.WALL + Rows[row] : Rows[row] + RoguelikeRoomSymbols.WALL;
        }

        public void RemoveColumn(bool isLeft)
        {
            for (int row = 0; row < Rows.Count; row++)
                Rows[row] = isLeft ? Rows[row].Substring(1) : Rows[row].Substring(0, Rows[row].Length - 1);
        }
    }
}
