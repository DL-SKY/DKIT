using System;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Utils.Scripts.Extensions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Collects numbers for the playtest. It changes the profile, so only state-actions may call it.
    /// </summary>
    public static class RoguelikeStatisticsLogic
    {
        /// <summary>Old reports are dropped, so the profile does not grow forever.</summary>
        public const int MAX_REPORTS = 200;

        private const long MAX_PAUSE_MS = 120000;

        /// <summary>Tests replace it: the same turns must give the same save.</summary>
        public static Func<DateTime> Now { get; set; } = () => DateTime.UtcNow;

        public static void Start(RoguelikeProfile profile)
        {
            long now = NowUnixMs();
            profile.Raid.Statistics = new RoguelikeRaidStatistics { StartedAtUnixMs = now, LastActionAtUnixMs = now };
            RoguelikeRaidReport last = profile.Reports.LastOrDefault();
            if (last != null && !last.NextRaidMs.HasValue)
                last.NextRaidMs = Math.Max(now - last.EndedAtUnixMs, 0);
        }

        public static void CountTurn(RoguelikeRaidState raid, RoguelikeTurn turn, RoguelikeLevelMap map)
        {
            RoguelikeRaidStatistics statistics = GetStatistics(raid);
            CountTime(statistics);
            RoguelikeHeroMove move = turn.Move;
            if (move.Kind == RoguelikeHeroMoveKind.Wait)
                statistics.WaitTurnCount++;

            if (move.Kind == RoguelikeHeroMoveKind.UseItem)
                statistics.PotionCount++;

            if (move.Kind == RoguelikeHeroMoveKind.UseSkill)
            {
                statistics.Skills.TryGetValue(move.SkillId, out int count);
                statistics.Skills[move.SkillId] = count + 1;
            }

            statistics.KillCount += turn.Events.Count(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.EnemyDied);
            if (!turn.Events.Exists(IsFight))
                return;

            statistics.FightTurnCount++;
            Vector2Int cell = raid.Hero.Cell.ToVector();
            if (map.Level.FindCells(RoguelikeRoomSymbols.ENTRANCE).Exists(entrance => (entrance - cell).sqrMagnitude <= 1))
                statistics.EntranceFightTurnCount++;
        }

        public static void CountChoice(RoguelikeRaidState raid, RoguelikeRaidChoice choice)
        {
            RoguelikeRaidStatistics statistics = GetStatistics(raid);
            CountTime(statistics);
            if (choice != null)
                statistics.Choices.Add(choice);
        }

        /// <summary>Called while the raid and its character are still in the profile.</summary>
        /// <param name="killedBy">Null when the hero is alive.</param>
        public static void Finish(RoguelikeProfile profile, string killedBy, bool isBroken = false)
        {
            RoguelikeRaidState raid = profile.Raid;
            RoguelikeCharacterState character = profile.FindCharacter(raid.CharacterId);
            profile.Reports.Add(new RoguelikeRaidReport
            {
                ClassId = character?.ClassId,
                CharacterLevel = character?.Level ?? 0,
                Depth = raid.Depth,
                TurnCount = raid.TurnCount,
                Gold = raid.Gold,
                IsHome = killedBy == null,
                IsBroken = isBroken,
                KilledBy = killedBy,
                EndedAtUnixMs = NowUnixMs(),
                Statistics = GetStatistics(raid),
            });
            if (profile.Reports.Count > MAX_REPORTS)
                profile.Reports.RemoveRange(0, profile.Reports.Count - MAX_REPORTS);
        }

        /// <summary>Who has made the last hit on the hero.</summary>
        public static string FindKiller(RoguelikeRaidState raid, RoguelikeTurn turn)
        {
            RoguelikeTurnEvent hit = turn.Events.LastOrDefault(turnEvent => turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged);
            return hit?.StatusId ?? raid.Enemies.Find(enemy => enemy.Id == hit?.EnemyId)?.EnemyId ?? "Unknown";
        }

        private static void CountTime(RoguelikeRaidStatistics statistics)
        {
            long now = NowUnixMs();
            long elapsedMs = now - statistics.LastActionAtUnixMs;
            // The clock of a phone may go back.
            statistics.PlayMs += Math.Min(Math.Max(elapsedMs, 0), MAX_PAUSE_MS);
            statistics.LastActionAtUnixMs = now;
        }

        // A raid older than the statistics gets it from this moment.
        private static RoguelikeRaidStatistics GetStatistics(RoguelikeRaidState raid)
        {
            long now = NowUnixMs();
            return raid.Statistics ??= new RoguelikeRaidStatistics { StartedAtUnixMs = now, LastActionAtUnixMs = now };
        }

        private static long NowUnixMs()
        {
            return Now().ToUnixMs();
        }

        private static bool IsFight(RoguelikeTurnEvent turnEvent)
        {
            // Burning alone is not a fight.
            if (turnEvent.StatusId != null)
                return false;

            RoguelikeTurnEventKind kind = turnEvent.Kind;
            return kind == RoguelikeTurnEventKind.HeroMissed
                || kind == RoguelikeTurnEventKind.EnemyDamaged
                || kind == RoguelikeTurnEventKind.EnemyMissed
                || kind == RoguelikeTurnEventKind.StrikePrepared
                || kind == RoguelikeTurnEventKind.StrikeMissed
                || kind == RoguelikeTurnEventKind.StrikeCancelled
                || kind == RoguelikeTurnEventKind.HeroDamaged;
        }
    }
}
