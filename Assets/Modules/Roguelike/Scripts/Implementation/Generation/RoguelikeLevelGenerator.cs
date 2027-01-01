using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Builds a level from room templates. The same request and the same rooms always give the same level.
    /// </summary>
    public sealed class RoguelikeLevelGenerator
    {
        private const int MAX_ATTEMPTS = 20;
        private const int MAX_FALLBACK_ATTEMPTS = 100;
        private const int MAX_LOOPS = 2;

        // Finals never take part in loops, so three other rooms are needed.
        private const int MIN_ROOM_COUNT_FOR_LOOP = 3;
        private const int MAX_SPECIAL_ROOMS_OF_TYPE = 1;
        private const int PLACEMENT_TRIES_PER_ROOM = 60;
        private const int PLACEMENT_TRIES_THROUGH_CORRIDOR = 60;
        private const int PLACEMENT_TRIES_PER_FINAL_PASSAGE = 40;
        private const int PLACEMENT_TRIES_PER_SECRET_WALL = 40;

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeLevelChecker _checker;

        public RoguelikeLevelGenerator(RoguelikeDefinitionsManager definitions, RoguelikeLevelChecker checker)
        {
            _definitions = definitions;
            _checker = checker;
        }

        public RoguelikeLevelGenerationResult Generate(RoguelikeLevelRequest request)
        {
            RoguelikeRandom random = new RoguelikeRandom(request.Seed);
            List<RoguelikeRoomDef> rooms = GetAllowedRooms(request);
            if (!request.IsQuestRequired && rooms.Exists(room => room.Type == RoguelikeRoomType.Quest))
                request = request.WithQuestRequired(true);

            bool canHaveLoop = request.RoomCount - request.FinalRoomCount >= MIN_ROOM_COUNT_FOR_LOOP;

            // A loop is wanted but not required, so a level without it is kept while better ones are tried.
            RoguelikeLevel levelWithoutLoop = null;
            int failedCount = 0;
            for (int attempt = 1; attempt <= MAX_ATTEMPTS; attempt++)
            {
                RoguelikeLevel level = TryBuild(rooms, request, random);
                if (level == null)
                {
                    failedCount++;
                    continue;
                }

                if (level.LoopCount > 0 || !canHaveLoop)
                    return new RoguelikeLevelGenerationResult(level, attempt, failedCount, false);

                levelWithoutLoop ??= level;
            }

            if (levelWithoutLoop != null)
                return new RoguelikeLevelGenerationResult(levelWithoutLoop, MAX_ATTEMPTS, failedCount, false);

            RoguelikeLevelRequest fallback = request.ToFallback();
            for (int attempt = 1; attempt <= MAX_FALLBACK_ATTEMPTS; attempt++)
            {
                RoguelikeLevel level = TryBuild(rooms, fallback, random);
                if (level != null)
                    return new RoguelikeLevelGenerationResult(level, MAX_ATTEMPTS + attempt, failedCount, true);

                failedCount++;
            }

            UnityEngine.Debug.LogError($"[Roguelike] Level was not generated: level '{request.LevelId}', seed {request.Seed}.");
            return new RoguelikeLevelGenerationResult(null, MAX_ATTEMPTS + MAX_FALLBACK_ATTEMPTS, failedCount, true);
        }

        private List<RoguelikeRoomDef> GetAllowedRooms(RoguelikeLevelRequest request)
        {
            // Sorted because the load order of definitions is not guaranteed and would change the result.
            return _definitions.Rooms.Values
                .Where(room => room.HasRectangularRows())
                .Where(room => request.RoomIds.Contains(room.Id))
                .OrderBy(room => room.Id, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// Returns null when the rooms did not fit or the level has not passed the check.
        /// </summary>
        private RoguelikeLevel TryBuild(List<RoguelikeRoomDef> rooms, RoguelikeLevelRequest request, RoguelikeRandom random)
        {
            RoguelikeLevelDraft draft = new RoguelikeLevelDraft();
            if (!TryPlaceStart(draft, rooms, random))
                return null;

            // The last places are for the finals.
            while (draft.MainRoomCount < request.RoomCount - request.FinalRoomCount)
            {
                if (!TryAddRoom(draft, rooms, request, random))
                    return null;
            }

            if (request.IsQuestRequired && !draft.Rooms.Any(room => room.Type == RoguelikeRoomType.Quest))
                return null;

            while (draft.MainRoomCount < request.RoomCount)
            {
                if (!TryAddFinal(draft, rooms, request, random))
                    return null;
            }

            AddLoops(draft, random);
            AddSecretRooms(draft, rooms, request, random);

            RoguelikeLevel level = KeepOneQuestCell(draft.ToLevel(), random);
            return _checker.Check(level, request).Count == 0 ? level : null;
        }

        private static bool NeedsQuestRoom(RoguelikeLevelDraft draft, RoguelikeLevelRequest request)
        {
            return request.IsQuestRequired && !draft.Rooms.Any(room => room.Type == RoguelikeRoomType.Quest);
        }

        /// <summary>A quest room may mark several goals. One stays, the others become floor.</summary>
        private static RoguelikeLevel KeepOneQuestCell(RoguelikeLevel level, RoguelikeRandom random)
        {
            List<Vector2Int> cells = level.FindCells(RoguelikeRoomSymbols.QUEST);
            if (cells.Count <= 1)
                return level;

            Vector2Int keep = cells[random.Next(cells.Count)];
            List<string> rows = level.Rows.ToList();
            foreach (Vector2Int cell in cells)
            {
                if (cell == keep)
                    continue;

                char[] symbols = rows[cell.y].ToCharArray();
                symbols[cell.x] = RoguelikeRoomSymbols.FLOOR;
                rows[cell.y] = new string(symbols);
            }

            return new RoguelikeLevel(rows, level.Rooms, level.Connections);
        }

        private static bool TryPlaceStart(RoguelikeLevelDraft draft, List<RoguelikeRoomDef> rooms, RoguelikeRandom random)
        {
            List<RoguelikeRoomDef> starts = OrderByWeight(rooms.Where(room => room.Type == RoguelikeRoomType.Start), random);
            if (starts.Count == 0)
                return false;

            draft.PlaceFirstRoom(PickRandom(GetVariants(starts[0]), random));
            return true;
        }

        private static bool TryAddRoom(
            RoguelikeLevelDraft draft,
            List<RoguelikeRoomDef> rooms,
            RoguelikeLevelRequest request,
            RoguelikeRandom random)
        {
            IEnumerable<RoguelikeRoomDef> choices = rooms.Where(room => IsAllowed(draft, room, request));
            // The last middle place is kept for the quest room when the level requires one.
            if (NeedsQuestRoom(draft, request)
                && draft.MainRoomCount == request.RoomCount - request.FinalRoomCount - 1)
                choices = choices.Where(room => room.Type == RoguelikeRoomType.Quest);

            foreach (RoguelikeRoomDef room in OrderByWeight(choices, random))
            {
                if (TryAttach(draft, room, draft.FreePassages, PLACEMENT_TRIES_PER_ROOM, rooms, request, random))
                    return true;
            }

            return false;
        }

        private static bool IsAllowed(RoguelikeLevelDraft draft, RoguelikeRoomDef room, RoguelikeLevelRequest request)
        {
            switch (room.Type)
            {
                case RoguelikeRoomType.Normal:
                    return HasCopiesLeft(draft, room, request);
                case RoguelikeRoomType.Treasure:
                case RoguelikeRoomType.Trader:
                    return request.AreSpecialRoomsAllowed
                        && draft.Rooms.Count(placed => placed.Type == room.Type) < MAX_SPECIAL_ROOMS_OF_TYPE;
                case RoguelikeRoomType.Quest:
                    return request.IsQuestRequired
                        && draft.Rooms.Count(placed => placed.Type == RoguelikeRoomType.Quest) < MAX_SPECIAL_ROOMS_OF_TYPE;
                default:
                    return false;
            }
        }

        private static bool HasCopiesLeft(RoguelikeLevelDraft draft, RoguelikeRoomDef room, RoguelikeLevelRequest request)
        {
            return draft.Rooms.Count(placed => placed.RoomId == room.Id) < request.MaxRoomCopies;
        }

        /// <summary>
        /// Tries the passages one by one, starting from the farthest from the entrance.
        /// Finals are not attached to the start or to each other. Side passages of corridor rooms are skipped too,
        /// they may lead straight to the start.
        /// </summary>
        private static bool TryAddFinal(
            RoguelikeLevelDraft draft,
            List<RoguelikeRoomDef> rooms,
            RoguelikeLevelRequest request,
            RoguelikeRandom random)
        {
            Dictionary<Vector2Int, int> distances = draft.GetDistancesFromEntrance();
            List<RoguelikePassage> targets = draft.FreePassages
                .Where(passage => IsFinalNeighbour(draft.Rooms[passage.RoomIndex].Type) && distances.ContainsKey(passage.Cell - passage.Outward))
                .OrderByDescending(passage => distances[passage.Cell - passage.Outward])
                .ToList();
            List<RoguelikeRoomDef> finals = OrderByWeight(
                rooms.Where(room => room.Type == RoguelikeRoomType.Final && HasCopiesLeft(draft, room, request)), random);

            foreach (RoguelikePassage target in targets)
            {
                RoguelikePassage[] singleTarget = { target };
                foreach (RoguelikeRoomDef final in finals)
                {
                    if (TryAttach(draft, final, singleTarget, PLACEMENT_TRIES_PER_FINAL_PASSAGE, rooms, request, random))
                        return true;
                }
            }

            return false;
        }

        private static bool IsFinalNeighbour(RoguelikeRoomType type)
        {
            return type != RoguelikeRoomType.Start
                && type != RoguelikeRoomType.Final
                && type != RoguelikeRoomType.Corridor
                && type != RoguelikeRoomType.Secret;
        }

        private static bool TryAttach(
            RoguelikeLevelDraft draft,
            RoguelikeRoomDef room,
            IReadOnlyList<RoguelikePassage> targets,
            int tryCount,
            List<RoguelikeRoomDef> rooms,
            RoguelikeLevelRequest request,
            RoguelikeRandom random)
        {
            if (targets.Count == 0)
                return false;

            List<RoguelikeRoomVariant> variants = GetVariants(room);
            if (random.Next(RoguelikeLevelRequest.MAX_CORRIDOR_ROOM_CHANCE) < request.CorridorRoomChance
                && TryAttachThroughCorridor(draft, variants, targets, rooms, request, random))
                return true;

            for (int i = 0; i < tryCount; i++)
            {
                RoguelikePassage target = PickRandom(targets, random);
                RoguelikeCorridorRoute route = CreateRandomRoute(target, random);
                RoguelikeRoomVariant variant = PickRandom(variants, random);
                List<RoguelikePassage> entries = FindPassages(variant, route.EndOutward);
                if (entries.Count > 0 && draft.TryAttachRoom(variant, PickRandom(entries, random), target, route))
                    return true;
            }

            return false;
        }

        private static bool TryAttachThroughCorridor(
            RoguelikeLevelDraft draft,
            List<RoguelikeRoomVariant> variants,
            IReadOnlyList<RoguelikePassage> targets,
            List<RoguelikeRoomDef> rooms,
            RoguelikeLevelRequest request,
            RoguelikeRandom random)
        {
            List<RoguelikeRoomDef> corridors = OrderByWeight(
                rooms.Where(room => room.Type == RoguelikeRoomType.Corridor && HasCopiesLeft(draft, room, request)), random);
            if (corridors.Count == 0)
                return false;

            List<RoguelikeRoomVariant> corridorVariants = GetVariants(corridors[0]);
            for (int i = 0; i < PLACEMENT_TRIES_THROUGH_CORRIDOR; i++)
            {
                RoguelikePassage target = PickRandom(targets, random);
                RoguelikeRoomVariant corridor = PickRandom(corridorVariants, random);

                // Both required passages are used, otherwise the level would not pass the check.
                List<RoguelikePassage> ends = RoguelikePassage.FindAll(corridor.Rows, Vector2Int.zero, 0)
                    .Where(passage => corridor.Rows[passage.Cell.y][passage.Cell.x] == RoguelikeRoomSymbols.REQUIRED_PASSAGE)
                    .ToList();
                if (ends.Count != RoguelikeRoomDef.CORRIDOR_END_COUNT)
                    return false;

                int entryIndex = random.Next(ends.Count);
                RoguelikePassage corridorEntry = ends[entryIndex];
                RoguelikePassage corridorExit = ends[1 - entryIndex];
                if (corridorEntry.Outward != -target.Outward)
                    continue;

                RoguelikeRoomVariant variant = PickRandom(variants, random);
                List<RoguelikePassage> entries = FindPassages(variant, -corridorExit.Outward);
                if (entries.Count > 0
                    && draft.TryAttachThroughCorridor(variant, PickRandom(entries, random), corridor, corridorEntry, corridorExit, target))
                    return true;
            }

            return false;
        }

        private static List<RoguelikePassage> FindPassages(RoguelikeRoomVariant room, Vector2Int outward)
        {
            return RoguelikePassage.FindAll(room.Rows, Vector2Int.zero, 0)
                .Where(passage => passage.Outward == outward)
                .ToList();
        }

        // Side by side, a straight corridor and a corridor with a turn are equally likely.
        private static RoguelikeCorridorRoute CreateRandomRoute(RoguelikePassage from, RoguelikeRandom random)
        {
            switch (random.Next(3))
            {
                case 0:
                    return RoguelikeCorridorRoute.CreateStraight(from, 0);
                case 1:
                    return RoguelikeCorridorRoute.CreateStraight(from, random.Range(1, RoguelikeCorridorRoute.MAX_LENGTH));
                default:
                    int length = random.Range(1, RoguelikeCorridorRoute.MAX_LENGTH);
                    int before = random.Range(1, length);
                    Vector2Int side = new Vector2Int(from.Outward.y, from.Outward.x);
                    if (random.Next(2) == 0)
                        side = -side;

                    return RoguelikeCorridorRoute.CreateTurn(from, side, before, length - before);
            }
        }

        /// <summary>
        /// Links rooms that are not neighbours yet. Finals are skipped, a loop there would shorten the way to them.
        /// </summary>
        private static void AddLoops(RoguelikeLevelDraft draft, RoguelikeRandom random)
        {
            List<RoguelikePassage> passages = draft.FreePassages
                .Where(passage => draft.Rooms[passage.RoomIndex].Type != RoguelikeRoomType.Final)
                .ToList();
            random.Shuffle(passages);

            int loopCount = 0;
            HashSet<Vector2Int> used = new HashSet<Vector2Int>();
            for (int i = 0; i < passages.Count; i++)
            {
                for (int j = i + 1; j < passages.Count && loopCount < MAX_LOOPS; j++)
                {
                    RoguelikePassage from = passages[i];
                    RoguelikePassage to = passages[j];
                    if (from.RoomIndex == to.RoomIndex
                        || used.Contains(from.Cell)
                        || used.Contains(to.Cell)
                        || draft.AreNeighbours(from.RoomIndex, to.RoomIndex))
                        continue;

                    RoguelikeCorridorRoute route = RoguelikeCorridorRoute.FindBetween(from, to);
                    if (route == null || !draft.TryConnect(from, to, route))
                        continue;

                    used.Add(from.Cell);
                    used.Add(to.Cell);
                    loopCount++;
                }
            }
        }

        /// <summary>
        /// After the main layout, each secret wall may open into a secret room. A wall that gets none becomes an ordinary wall.
        /// </summary>
        private static void AddSecretRooms(
            RoguelikeLevelDraft draft,
            List<RoguelikeRoomDef> rooms,
            RoguelikeLevelRequest request,
            RoguelikeRandom random)
        {
            List<RoguelikePassage> walls = draft.FindSecretWalls();
            random.Shuffle(walls);
            List<RoguelikeRoomDef> secrets = rooms.Where(room => room.Type == RoguelikeRoomType.Secret).ToList();
            foreach (RoguelikePassage wall in walls)
            {
                if (secrets.Count == 0
                    || random.Next(RoguelikeLevelRequest.MAX_SECRET_ROOM_CHANCE) >= request.SecretRoomChance
                    || !TryAttachSecretRoom(draft, wall, secrets, request, random))
                    draft.CloseSecretWall(wall.Cell);
            }
        }

        private static bool TryAttachSecretRoom(
            RoguelikeLevelDraft draft,
            RoguelikePassage wall,
            List<RoguelikeRoomDef> secrets,
            RoguelikeLevelRequest request,
            RoguelikeRandom random)
        {
            foreach (RoguelikeRoomDef room in OrderByWeight(secrets.Where(secret => HasCopiesLeft(draft, secret, request)), random))
            {
                List<RoguelikeRoomVariant> variants = GetVariants(room);
                for (int i = 0; i < PLACEMENT_TRIES_PER_SECRET_WALL; i++)
                {
                    RoguelikeRoomVariant variant = PickRandom(variants, random);
                    List<RoguelikePassage> entries = FindPassages(variant, -wall.Outward);
                    if (entries.Count > 0 && draft.TryAttachSecretRoom(variant, PickRandom(entries, random), wall))
                        return true;
                }
            }

            return false;
        }

        private static List<RoguelikeRoomVariant> GetVariants(RoguelikeRoomDef room)
        {
            return RoguelikeRoomTransforms.GetVariants(room.Rows, room.IsTransformLocked)
                .Select((rows, index) => new RoguelikeRoomVariant(room, index, rows))
                .ToList();
        }

        private static T PickRandom<T>(IReadOnlyList<T> items, RoguelikeRandom random)
        {
            return items[random.Next(items.Count)];
        }

        /// <summary>
        /// Random order where a heavier room is more likely to go first.
        /// </summary>
        private static List<RoguelikeRoomDef> OrderByWeight(IEnumerable<RoguelikeRoomDef> source, RoguelikeRandom random)
        {
            List<RoguelikeRoomDef> remaining = source.Where(room => room.Weight > 0).ToList();
            List<RoguelikeRoomDef> ordered = new List<RoguelikeRoomDef>();
            while (remaining.Count > 0)
            {
                int roll = random.Next(remaining.Sum(room => room.Weight));
                int index = 0;
                while (roll >= remaining[index].Weight)
                {
                    roll -= remaining[index].Weight;
                    index++;
                }

                ordered.Add(remaining[index]);
                remaining.RemoveAt(index);
            }

            return ordered;
        }
    }
}
