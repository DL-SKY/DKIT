using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// What level to build: settings from a level definition and a seed chosen at runtime.
    /// The fields of <see cref="RoguelikeLevelDef"/> with the same names describe the settings.
    /// </summary>
    public sealed class RoguelikeLevelRequest
    {
        public const int MAX_CORRIDOR_ROOM_CHANCE = 100;

        private const int FALLBACK_FINAL_ROOM_COUNT = 1;

        // The start and at least one room between it and the finals.
        private const int MIN_OTHER_ROOM_COUNT = 2;

        public int Seed { get; }
        public string LevelId { get; }
        public IReadOnlyCollection<string> RoomIds { get; }
        public int RoomCount { get; }
        public int FinalRoomCount { get; }
        public int MaxRoomCopies { get; }
        public int CorridorRoomChance { get; }

        /// <summary>False for the fallback: a treasure or a trader must not take its only middle room.</summary>
        public bool AreSpecialRoomsAllowed { get; }

        public RoguelikeLevelRequest(int seed, RoguelikeLevelDef level)
            : this(
                seed,
                level.Id,
                new HashSet<string>(level.Rooms ?? new List<string>()),
                level.RoomCount,
                level.FinalRoomCount,
                level.MaxRoomCopies,
                level.CorridorRoomChance,
                true)
        {
        }

        private RoguelikeLevelRequest(
            int seed,
            string levelId,
            IReadOnlyCollection<string> roomIds,
            int roomCount,
            int finalRoomCount,
            int maxRoomCopies,
            int corridorRoomChance,
            bool areSpecialRoomsAllowed)
        {
            if (finalRoomCount < 1)
                throw new ArgumentOutOfRangeException(nameof(finalRoomCount));

            if (roomCount < GetMinRoomCount(finalRoomCount))
                throw new ArgumentOutOfRangeException(nameof(roomCount));

            if (maxRoomCopies < 1)
                throw new ArgumentOutOfRangeException(nameof(maxRoomCopies));

            if (corridorRoomChance < 0 || corridorRoomChance > MAX_CORRIDOR_ROOM_CHANCE)
                throw new ArgumentOutOfRangeException(nameof(corridorRoomChance));

            Seed = seed;
            LevelId = levelId;
            RoomIds = roomIds;
            RoomCount = roomCount;
            FinalRoomCount = finalRoomCount;
            MaxRoomCopies = maxRoomCopies;
            CorridorRoomChance = corridorRoomChance;
            AreSpecialRoomsAllowed = areSpecialRoomsAllowed;
        }

        public static int GetMinRoomCount(int finalRoomCount)
        {
            return finalRoomCount + MIN_OTHER_ROOM_COUNT;
        }

        /// <summary>
        /// The simplest level from the same rooms: one normal room between the start and a single final.
        /// </summary>
        public RoguelikeLevelRequest ToFallback()
        {
            return new RoguelikeLevelRequest(
                Seed, LevelId, RoomIds, GetMinRoomCount(FALLBACK_FINAL_ROOM_COUNT), FALLBACK_FINAL_ROOM_COUNT, MaxRoomCopies, 0, false);
        }
    }
}
