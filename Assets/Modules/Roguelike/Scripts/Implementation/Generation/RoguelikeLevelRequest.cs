using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// What level to build. The room count includes the start, the finals and the ones between, but not corridor rooms.
    /// </summary>
    public sealed class RoguelikeLevelRequest
    {
        public const int DEFAULT_FINAL_ROOM_COUNT = 1;
        public const int DEFAULT_MAX_ROOM_COPIES = 2;
        public const int DEFAULT_CORRIDOR_ROOM_CHANCE = 30;
        public const int MAX_CORRIDOR_ROOM_CHANCE = 100;

        // The start and at least one room between it and the finals.
        private const int MIN_OTHER_ROOM_COUNT = 2;

        public int Seed { get; }

        /// <summary>Level number in the raid, starts from 1.</summary>
        public int Depth { get; }

        public int RoomCount { get; }

        /// <summary>Rooms with a way to the next level. All of them lead to the same level.</summary>
        public int FinalRoomCount { get; }

        /// <summary>How many times one normal, final or corridor room may be used on the level.</summary>
        public int MaxRoomCopies { get; }

        /// <summary>Types allowed besides start, normal and final. Each appears at most once.</summary>
        public IReadOnlyCollection<RoguelikeRoomType> SpecialTypes { get; }

        /// <summary>Percent of links made with a corridor room instead of an empty corridor, when it fits.</summary>
        public int CorridorRoomChance { get; }

        public RoguelikeLevelRequest(
            int seed,
            int depth,
            int roomCount,
            int finalRoomCount = DEFAULT_FINAL_ROOM_COUNT,
            int maxRoomCopies = DEFAULT_MAX_ROOM_COPIES,
            IReadOnlyCollection<RoguelikeRoomType> specialTypes = null,
            int corridorRoomChance = DEFAULT_CORRIDOR_ROOM_CHANCE)
        {
            if (depth < 1)
                throw new ArgumentOutOfRangeException(nameof(depth));

            if (finalRoomCount < 1)
                throw new ArgumentOutOfRangeException(nameof(finalRoomCount));

            if (roomCount < GetMinRoomCount(finalRoomCount))
                throw new ArgumentOutOfRangeException(nameof(roomCount));

            if (maxRoomCopies < 1)
                throw new ArgumentOutOfRangeException(nameof(maxRoomCopies));

            if (corridorRoomChance < 0 || corridorRoomChance > MAX_CORRIDOR_ROOM_CHANCE)
                throw new ArgumentOutOfRangeException(nameof(corridorRoomChance));

            Seed = seed;
            Depth = depth;
            RoomCount = roomCount;
            FinalRoomCount = finalRoomCount;
            MaxRoomCopies = maxRoomCopies;
            SpecialTypes = specialTypes ?? Array.Empty<RoguelikeRoomType>();
            CorridorRoomChance = corridorRoomChance;
        }

        public static int GetMinRoomCount(int finalRoomCount)
        {
            return finalRoomCount + MIN_OTHER_ROOM_COUNT;
        }

        /// <summary>
        /// The simplest level for the same place: one room between the start and a single final.
        /// </summary>
        public RoguelikeLevelRequest ToFallback()
        {
            return new RoguelikeLevelRequest(
                Seed, Depth, GetMinRoomCount(DEFAULT_FINAL_ROOM_COUNT), DEFAULT_FINAL_ROOM_COUNT, MaxRoomCopies, null, 0);
        }
    }
}
