using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Answers which rooms are neighbours. Corridor rooms are only a way between rooms, not neighbours themselves.
    /// </summary>
    public static class RoguelikeRoomLinks
    {
        /// <summary>
        /// True when one can go from one room to the other without entering a third one, corridor rooms aside.
        /// </summary>
        public static bool AreNeighbours(
            IReadOnlyList<RoguelikeLevelRoom> rooms,
            IReadOnlyList<RoguelikeLevelConnection> connections,
            int room,
            int otherRoom)
        {
            HashSet<int> visited = new HashSet<int> { room };
            Queue<int> queue = new Queue<int>();
            queue.Enqueue(room);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (RoguelikeLevelConnection connection in connections)
                {
                    if (connection.FirstRoom != current && connection.SecondRoom != current)
                        continue;

                    int next = connection.FirstRoom == current ? connection.SecondRoom : connection.FirstRoom;
                    if (next == otherRoom)
                        return true;

                    if (visited.Add(next) && rooms[next].Type == RoguelikeRoomType.Corridor)
                        queue.Enqueue(next);
                }
            }

            return false;
        }

        /// <summary>Rooms without corridor and secret ones, this is what a level request counts.</summary>
        public static int CountMainRooms(IReadOnlyList<RoguelikeLevelRoom> rooms)
        {
            int count = 0;
            foreach (RoguelikeLevelRoom room in rooms)
            {
                if (room.Type != RoguelikeRoomType.Corridor && room.Type != RoguelikeRoomType.Secret)
                    count++;
            }

            return count;
        }
    }
}
