using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Newtonsoft.Json;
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
        public int SecretRoomChance;
        public List<string> Rooms = new List<string>();
        public int EnemyCount;
        public List<RoguelikeLevelEnemyDef> Enemies = new List<RoguelikeLevelEnemyDef>();
        public RoguelikeLootDef Loot = new RoguelikeLootDef();

        public void Load(RoguelikeLevelDef definition)
        {
            Style = definition.Style;
            RoomCount = definition.RoomCount;
            FinalRoomCount = definition.FinalRoomCount;
            MaxRoomCopies = definition.MaxRoomCopies;
            CorridorRoomChance = definition.CorridorRoomChance;
            SecretRoomChance = definition.SecretRoomChance;
            Rooms = new List<string>(definition.Rooms);
            EnemyCount = definition.EnemyCount;
            Enemies = Copy(definition.Enemies);
            Loot = Copy(definition.Loot);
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
                SecretRoomChance = SecretRoomChance,
                Rooms = new List<string>(Rooms),
                EnemyCount = EnemyCount,
                Enemies = Copy(Enemies),
                Loot = Copy(Loot),
            };
        }

        // Records are changed in the window, so the source must have its own ones.
        private static List<RoguelikeLevelEnemyDef> Copy(List<RoguelikeLevelEnemyDef> enemies)
        {
            return enemies
                .Where(enemy => enemy != null)
                .Select(enemy => new RoguelikeLevelEnemyDef { Id = enemy.Id, Weight = enemy.Weight })
                .ToList();
        }

        private static RoguelikeLootDef Copy(RoguelikeLootDef loot)
        {
            RoguelikeLootDef copy = JsonConvert.DeserializeObject<RoguelikeLootDef>(JsonConvert.SerializeObject(loot));
            copy.Items.RemoveAll(item => item == null);
            // Unity keeps null strings as empty ones.
            copy.Gold = string.IsNullOrWhiteSpace(copy.Gold) ? null : copy.Gold;
            copy.ChestGold = string.IsNullOrWhiteSpace(copy.ChestGold) ? null : copy.ChestGold;
            return copy;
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
