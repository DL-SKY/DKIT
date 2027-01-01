using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Level under construction. It knows how to place things without breaking neighbours, but chooses nothing itself.
    /// </summary>
    public sealed class RoguelikeLevelDraft
    {
        // Void of a room matrix is stored too, so nothing can be built inside it.
        private readonly Dictionary<Vector2Int, char> _cells = new Dictionary<Vector2Int, char>();
        private readonly HashSet<Vector2Int> _connectedPassages = new HashSet<Vector2Int>();
        private readonly List<RoguelikePassage> _freePassages = new List<RoguelikePassage>();
        private readonly List<RoguelikeLevelRoom> _rooms = new List<RoguelikeLevelRoom>();
        private readonly List<RoguelikeLevelConnection> _connections = new List<RoguelikeLevelConnection>();

        public IReadOnlyList<RoguelikePassage> FreePassages => _freePassages;
        public IReadOnlyList<RoguelikeLevelRoom> Rooms => _rooms;
        public int MainRoomCount => RoguelikeRoomLinks.CountMainRooms(_rooms);

        public void PlaceFirstRoom(RoguelikeRoomVariant room)
        {
            FillRoom(room.Rows, Vector2Int.zero);
            RegisterRoom(room, Vector2Int.zero);
        }

        /// <summary>
        /// Puts a room at the end of the route. <paramref name="entry"/> is in coordinates of the room matrix.
        /// Changes nothing when there is no space.
        /// </summary>
        public bool TryAttachRoom(
            RoguelikeRoomVariant room,
            RoguelikePassage entry,
            RoguelikePassage target,
            RoguelikeCorridorRoute route)
        {
            Vector2Int origin = route.EndPassage - entry.Cell;
            if (!IsRoomSpaceFree(room.Rows, origin))
                return false;

            FillRoom(room.Rows, origin);
            if (!CanDig(route, target.Cell))
            {
                ClearRoom(room.Rows, origin);
                return false;
            }

            int roomIndex = RegisterRoom(room, origin);
            Connect(target, new RoguelikePassage(route.EndPassage, entry.Outward, roomIndex), route);
            return true;
        }

        /// <summary>
        /// Puts a corridor room side by side with the target and the room side by side with its other end.
        /// All passages except the target are in coordinates of their matrices. Places both or nothing.
        /// </summary>
        public bool TryAttachThroughCorridor(
            RoguelikeRoomVariant room,
            RoguelikePassage entry,
            RoguelikeRoomVariant corridor,
            RoguelikePassage corridorEntry,
            RoguelikePassage corridorExit,
            RoguelikePassage target)
        {
            RoguelikeCorridorRoute toCorridor = RoguelikeCorridorRoute.CreateStraight(target, 0);
            Vector2Int corridorOrigin = toCorridor.EndPassage - corridorEntry.Cell;
            if (!IsRoomSpaceFree(corridor.Rows, corridorOrigin))
                return false;

            FillRoom(corridor.Rows, corridorOrigin);
            RoguelikePassage exit = new RoguelikePassage(corridorOrigin + corridorExit.Cell, corridorExit.Outward, _rooms.Count);
            RoguelikeCorridorRoute toRoom = RoguelikeCorridorRoute.CreateStraight(exit, 0);
            if (!IsRoomSpaceFree(room.Rows, toRoom.EndPassage - entry.Cell))
            {
                ClearRoom(corridor.Rows, corridorOrigin);
                return false;
            }

            int corridorIndex = RegisterRoom(corridor, corridorOrigin);
            Connect(target, new RoguelikePassage(toCorridor.EndPassage, corridorEntry.Outward, corridorIndex), toCorridor);
            return TryAttachRoom(room, entry, exit, toRoom);
        }

        public bool TryConnect(RoguelikePassage from, RoguelikePassage to, RoguelikeCorridorRoute route)
        {
            if (!CanDig(route, from.Cell))
                return false;

            Connect(from, to, route);
            return true;
        }

        public bool AreNeighbours(int room, int otherRoom)
        {
            return RoguelikeRoomLinks.AreNeighbours(_rooms, _connections, room, otherRoom);
        }

        /// <summary>
        /// Steps from the entrance to every cell reachable without secret walls.
        /// </summary>
        public Dictionary<Vector2Int, int> GetDistancesFromEntrance()
        {
            foreach (KeyValuePair<Vector2Int, char> cell in _cells)
            {
                if (cell.Value == RoguelikeRoomSymbols.ENTRANCE)
                    return RoguelikeGridPaths.GetDistances(cell.Key, IsOpen);
            }

            return new Dictionary<Vector2Int, int>();
        }

        public RoguelikeLevel ToLevel()
        {
            Vector2Int min = new Vector2Int(int.MaxValue, int.MaxValue);
            Vector2Int max = new Vector2Int(int.MinValue, int.MinValue);
            foreach (Vector2Int cell in _cells.Keys)
            {
                min = Vector2Int.Min(min, cell);
                max = Vector2Int.Max(max, cell);
            }

            List<string> rows = new List<string>();
            for (int y = min.y; y <= max.y; y++)
            {
                char[] symbols = new char[max.x - min.x + 1];
                for (int x = min.x; x <= max.x; x++)
                    symbols[x - min.x] = GetFinalSymbol(new Vector2Int(x, y));

                rows.Add(new string(symbols));
            }

            return new RoguelikeLevel(rows, ShiftRooms(min), ShiftConnections(min));
        }

        // A required passage that stays unconnected is kept: the level checker must see and reject it.
        private char GetFinalSymbol(Vector2Int cell)
        {
            if (!_cells.TryGetValue(cell, out char symbol))
                return RoguelikeRoomSymbols.VOID;

            if (_connectedPassages.Contains(cell))
                return RoguelikeRoomSymbols.REQUIRED_PASSAGE;

            return symbol == RoguelikeRoomSymbols.POSSIBLE_PASSAGE ? RoguelikeRoomSymbols.WALL : symbol;
        }

        private List<RoguelikeLevelRoom> ShiftRooms(Vector2Int min)
        {
            List<RoguelikeLevelRoom> rooms = new List<RoguelikeLevelRoom>();
            foreach (RoguelikeLevelRoom room in _rooms)
            {
                RectInt bounds = new RectInt(room.Bounds.position - min, room.Bounds.size);
                rooms.Add(new RoguelikeLevelRoom(room.RoomId, room.Type, room.VariantIndex, bounds));
            }

            return rooms;
        }

        private List<RoguelikeLevelConnection> ShiftConnections(Vector2Int min)
        {
            List<RoguelikeLevelConnection> connections = new List<RoguelikeLevelConnection>();
            foreach (RoguelikeLevelConnection connection in _connections)
            {
                List<Vector2Int> corridor = new List<Vector2Int>();
                foreach (Vector2Int cell in connection.Corridor)
                    corridor.Add(cell - min);

                connections.Add(new RoguelikeLevelConnection(connection.FirstRoom, connection.SecondRoom, corridor));
            }

            return connections;
        }

        private bool IsOpen(Vector2Int cell)
        {
            return _cells.TryGetValue(cell, out char symbol)
                && (RoguelikeRoomSymbols.IsFloor(symbol) || _connectedPassages.Contains(cell));
        }

        private bool IsRoomSpaceFree(IReadOnlyList<string> rows, Vector2Int origin)
        {
            for (int y = 0; y < rows.Count; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    if (_cells.ContainsKey(origin + new Vector2Int(x, y)))
                        return false;
                }
            }

            return true;
        }

        private void FillRoom(IReadOnlyList<string> rows, Vector2Int origin)
        {
            for (int y = 0; y < rows.Count; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                    _cells[origin + new Vector2Int(x, y)] = rows[y][x];
            }
        }

        private void ClearRoom(IReadOnlyList<string> rows, Vector2Int origin)
        {
            for (int y = 0; y < rows.Count; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                    _cells.Remove(origin + new Vector2Int(x, y));
            }
        }

        /// <summary>
        /// Puts a secret room side by side with a secret wall. The wall stays closed, the entrance of the secret room becomes floor.
        /// </summary>
        public bool TryAttachSecretRoom(RoguelikeRoomVariant room, RoguelikePassage entry, RoguelikePassage secretWall)
        {
            if (entry.Outward != -secretWall.Outward)
                return false;

            Vector2Int origin = secretWall.Cell + secretWall.Outward - entry.Cell;
            if (!IsRoomSpaceFree(room.Rows, origin))
                return false;

            FillRoom(room.Rows, origin);
            int roomIndex = RegisterRoom(room, origin, false);
            _cells[origin + entry.Cell] = RoguelikeRoomSymbols.FLOOR;
            _connections.Add(new RoguelikeLevelConnection(secretWall.RoomIndex, roomIndex, new List<Vector2Int>()));
            return true;
        }

        /// <summary>Turns a secret wall that got no room into an ordinary wall.</summary>
        public void CloseSecretWall(Vector2Int cell)
        {
            if (_cells.TryGetValue(cell, out char symbol) && symbol == RoguelikeRoomSymbols.SECRET_WALL)
                _cells[cell] = RoguelikeRoomSymbols.WALL;
        }

        /// <summary>Secret walls on the border of placed rooms, looking out of the room.</summary>
        public List<RoguelikePassage> FindSecretWalls()
        {
            List<RoguelikePassage> walls = new List<RoguelikePassage>();
            for (int roomIndex = 0; roomIndex < _rooms.Count; roomIndex++)
            {
                RoguelikeLevelRoom room = _rooms[roomIndex];
                if (room.Type == RoguelikeRoomType.Secret)
                    continue;

                RectInt bounds = room.Bounds;
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                {
                    for (int x = bounds.xMin; x < bounds.xMax; x++)
                    {
                        Vector2Int cell = new Vector2Int(x, y);
                        if (!_cells.TryGetValue(cell, out char symbol) || symbol != RoguelikeRoomSymbols.SECRET_WALL)
                            continue;

                        Vector2Int outward = GetBorderOutward(bounds, cell);
                        if (outward != Vector2Int.zero)
                            walls.Add(new RoguelikePassage(cell, outward, roomIndex));
                    }
                }
            }

            return walls;
        }

        private int RegisterRoom(RoguelikeRoomVariant room, Vector2Int origin, bool addFreePassages = true)
        {
            int roomIndex = _rooms.Count;
            RectInt bounds = new RectInt(origin, new Vector2Int(room.Rows[0].Length, room.Rows.Count));
            _rooms.Add(new RoguelikeLevelRoom(room.Definition.Id, room.Definition.Type, room.Index, bounds));
            if (addFreePassages)
                _freePassages.AddRange(RoguelikePassage.FindAll(room.Rows, origin, roomIndex));

            return roomIndex;
        }

        private static Vector2Int GetBorderOutward(RectInt bounds, Vector2Int cell)
        {
            bool isTop = cell.y == bounds.yMin;
            bool isBottom = cell.y == bounds.yMax - 1;
            bool isLeft = cell.x == bounds.xMin;
            bool isRight = cell.x == bounds.xMax - 1;
            if (isTop == isBottom && isLeft == isRight)
                return Vector2Int.zero;

            if (isTop != isBottom && (isLeft || isRight))
                return Vector2Int.zero;

            if (isTop)
                return new Vector2Int(0, -1);

            if (isBottom)
                return new Vector2Int(0, 1);

            return isLeft ? new Vector2Int(-1, 0) : new Vector2Int(1, 0);
        }

        /// <summary>
        /// A corridor may touch only walls and its own two passages, otherwise it would open an unplanned way.
        /// </summary>
        private bool CanDig(RoguelikeCorridorRoute route, Vector2Int startPassage)
        {
            foreach (Vector2Int cell in route.Cells)
            {
                if (_cells.ContainsKey(cell))
                    return false;

                foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
                {
                    Vector2Int neighbour = cell + direction;
                    if (neighbour == startPassage || neighbour == route.EndPassage)
                        continue;

                    if (_cells.TryGetValue(neighbour, out char symbol) && symbol != RoguelikeRoomSymbols.WALL)
                        return false;
                }
            }

            return true;
        }

        private void Connect(RoguelikePassage from, RoguelikePassage to, RoguelikeCorridorRoute route)
        {
            foreach (Vector2Int cell in route.Cells)
                _cells[cell] = RoguelikeRoomSymbols.FLOOR;

            foreach (Vector2Int cell in route.Cells)
                AddWallsAround(cell);

            _connectedPassages.Add(from.Cell);
            _connectedPassages.Add(to.Cell);
            _freePassages.RemoveAll(passage => passage.Cell == from.Cell || passage.Cell == to.Cell);
            _connections.Add(new RoguelikeLevelConnection(from.RoomIndex, to.RoomIndex, route.Cells));
        }

        private void AddWallsAround(Vector2Int cell)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                    _cells.TryAdd(cell + new Vector2Int(x, y), RoguelikeRoomSymbols.WALL);
            }
        }
    }
}
