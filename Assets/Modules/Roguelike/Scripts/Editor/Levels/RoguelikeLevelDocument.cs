using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Levels
{
    /// <summary>
    /// Working copy of a level definition. It is a ScriptableObject so that Unity Undo and domain reload keep it.
    /// </summary>
    public sealed class RoguelikeLevelDocument : ScriptableObject
    {
        public string Style;
        public int RoomCount;
        public int FinalRoomCount;
        public int MaxRoomCopies;
        public int CorridorRoomChance;
        public List<string> Rooms = new List<string>();

        public void Load(RoguelikeLevelDef definition)
        {
            Style = definition.Style;
            RoomCount = definition.RoomCount;
            FinalRoomCount = definition.FinalRoomCount;
            MaxRoomCopies = definition.MaxRoomCopies;
            CorridorRoomChance = definition.CorridorRoomChance;
            Rooms = new List<string>(definition.Rooms);
        }

        public RoguelikeLevelDef ToDefinition(string id)
        {
            return new RoguelikeLevelDef
            {
                Id = id,
                Style = Style,
                RoomCount = RoomCount,
                FinalRoomCount = FinalRoomCount,
                MaxRoomCopies = MaxRoomCopies,
                CorridorRoomChance = CorridorRoomChance,
                Rooms = new List<string>(Rooms),
            };
        }

        /// <summary>Removing deletes every copy of the id, so it also fixes duplicates.</summary>
        public void SetRoomAllowed(string roomId, bool isAllowed)
        {
            Rooms.RemoveAll(id => id == roomId);
            if (!isAllowed)
                return;

            Rooms.Add(roomId);
            Rooms.Sort(StringComparer.Ordinal);
        }
    }
}
