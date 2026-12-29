using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Converts a level between its saved and its working form.
    /// </summary>
    public static class RoguelikeLevelStateMapper
    {
        public static RoguelikeLevelState ToState(RoguelikeLevel level, string levelId, int seed)
        {
            RoguelikeLevelState state = new RoguelikeLevelState
            {
                LevelId = levelId,
                Seed = seed,
                Rows = new List<string>(level.Rows),
                Rooms = new List<RoguelikeLevelRoomState>(),
                Connections = new List<RoguelikeLevelConnectionState>(),
            };

            foreach (RoguelikeLevelRoom room in level.Rooms)
            {
                state.Rooms.Add(new RoguelikeLevelRoomState
                {
                    RoomId = room.RoomId,
                    Type = room.Type,
                    VariantIndex = room.VariantIndex,
                    X = room.Bounds.x,
                    Y = room.Bounds.y,
                    Width = room.Bounds.width,
                    Height = room.Bounds.height,
                });
            }

            foreach (RoguelikeLevelConnection connection in level.Connections)
            {
                List<RoguelikeCellState> corridor = new List<RoguelikeCellState>();
                foreach (Vector2Int cell in connection.Corridor)
                    corridor.Add(new RoguelikeCellState { X = cell.x, Y = cell.y });

                state.Connections.Add(new RoguelikeLevelConnectionState
                {
                    FirstRoom = connection.FirstRoom,
                    SecondRoom = connection.SecondRoom,
                    Corridor = corridor,
                });
            }

            return state;
        }

        public static RoguelikeLevel ToLevel(RoguelikeLevelState state)
        {
            List<RoguelikeLevelRoom> rooms = new List<RoguelikeLevelRoom>();
            foreach (RoguelikeLevelRoomState room in state.Rooms)
            {
                RectInt bounds = new RectInt(room.X, room.Y, room.Width, room.Height);
                rooms.Add(new RoguelikeLevelRoom(room.RoomId, room.Type, room.VariantIndex, bounds));
            }

            List<RoguelikeLevelConnection> connections = new List<RoguelikeLevelConnection>();
            foreach (RoguelikeLevelConnectionState connection in state.Connections)
            {
                List<Vector2Int> corridor = new List<Vector2Int>();
                foreach (RoguelikeCellState cell in connection.Corridor)
                    corridor.Add(new Vector2Int(cell.X, cell.Y));

                connections.Add(new RoguelikeLevelConnection(connection.FirstRoom, connection.SecondRoom, corridor));
            }

            return new RoguelikeLevel(new List<string>(state.Rows), rooms, connections);
        }

        /// <summary>False for a save that cannot be shown, for example after a manual edit.</summary>
        public static bool IsUsable(RoguelikeLevelState state)
        {
            if (state?.Rows == null || state.Rows.Count == 0 || state.Rooms == null || state.Connections == null)
                return false;

            bool hasEntrance = false;
            foreach (string row in state.Rows)
            {
                if (string.IsNullOrEmpty(row) || row.Length != state.Rows[0].Length)
                    return false;

                hasEntrance |= row.IndexOf(RoguelikeRoomSymbols.ENTRANCE) >= 0;
            }

            if (!hasEntrance)
                return false;

            RectInt map = new RectInt(0, 0, state.Rows[0].Length, state.Rows.Count);
            foreach (RoguelikeLevelRoomState room in state.Rooms)
            {
                if (room == null || !IsInside(room, map))
                    return false;
            }

            foreach (RoguelikeLevelConnectionState connection in state.Connections)
            {
                if (connection?.Corridor == null)
                    return false;
            }

            return true;
        }

        // Subtraction instead of X + Width: broken numbers must not overflow.
        private static bool IsInside(RoguelikeLevelRoomState room, RectInt map)
        {
            return room.X >= 0
                && room.Y >= 0
                && room.Width > 0
                && room.Height > 0
                && room.Width <= map.width - room.X
                && room.Height <= map.height - room.Y;
        }
    }
}
