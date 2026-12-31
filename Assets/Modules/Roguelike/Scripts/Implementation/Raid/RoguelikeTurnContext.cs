using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Everything the rules need while one turn is played.
    /// </summary>
    public sealed class RoguelikeTurnContext
    {
        private readonly RoguelikeLevelMapCache _maps;
        private readonly Action<RoguelikeTurnContext, RoguelikeEnemyState> _onEnemyDied;

        public readonly RoguelikeProfile Profile;

        /// <summary>Calculated again when the hero changes worn items.</summary>
        public RoguelikeCharacterStats Stats;

        /// <summary>Added to the armor class of the hero for this turn only, so it is not saved.</summary>
        public int GuardArmorClass;

        public readonly RoguelikeRandom Random;
        public readonly List<RoguelikeTurnEvent> Events;

        /// <summary>Enemies that spend this turn on noticing the hero.</summary>
        public readonly HashSet<int> SurprisedIds = new HashSet<int>();

        public RoguelikeRaidState Raid => Profile.Raid;

        public RoguelikeCharacterState Character { get; }

        public Vector2Int HeroCell => Raid.Hero.Cell.ToVector();

        /// <summary>Always up to date: an opened secret wall changes the level in the middle of a turn.</summary>
        public RoguelikeLevelMap Map => _maps.Get(Raid.Level);

        public RoguelikeTurnContext(
            RoguelikeProfile profile,
            RoguelikeCharacterStats stats,
            RoguelikeRandom random,
            RoguelikeLevelMapCache maps,
            List<RoguelikeTurnEvent> events,
            Action<RoguelikeTurnContext, RoguelikeEnemyState> onEnemyDied)
        {
            Profile = profile;
            Stats = stats;
            Random = random;
            _maps = maps;
            Events = events;
            _onEnemyDied = onEnemyDied;
            Character = profile.FindCharacter(profile.Raid.CharacterId);
        }

        public bool IsFree(Vector2Int cell)
        {
            return Map.IsWalkable(cell) && !Raid.IsTaken(cell);
        }

        public void MoveEnemy(RoguelikeEnemyState enemy, Vector2Int cell)
        {
            enemy.Cell = RoguelikeCellState.From(cell);
            Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.EnemyMoved, enemy.Id, cell: cell));
        }

        /// <summary>A dead enemy leaves the raid at once.</summary>
        /// <param name="statusId">Set when a status hurts, not a hit.</param>
        public void DamageEnemy(RoguelikeEnemyState enemy, int damage, bool isCritical = false, string statusId = null)
        {
            enemy.Health = Mathf.Max(enemy.Health - damage, 0);
            Events.Add(new RoguelikeTurnEvent(
                RoguelikeTurnEventKind.EnemyDamaged, enemy.Id, damage, isCritical, enemy.Health, statusId: statusId));
            if (enemy.Health > 0)
                return;

            Raid.Enemies.Remove(enemy);
            _onEnemyDied(this, enemy);
        }

        public void HealEnemy(RoguelikeEnemyState enemy, int amount, int maxHealth)
        {
            int health = Mathf.Min(enemy.Health + amount, maxHealth);
            if (health <= enemy.Health)
                return;

            amount = health - enemy.Health;
            enemy.Health = health;
            Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.EnemyHealed, enemy.Id, amount, healthLeft: health));
        }

        /// <param name="limit">Health above it is not restored.</param>
        public void HealHero(int amount, int limit)
        {
            int health = Mathf.Max(Mathf.Min(Raid.Hero.Health + amount, limit), Raid.Hero.Health);
            if (health == Raid.Hero.Health)
                return;

            amount = health - Raid.Hero.Health;
            Raid.Hero.Health = health;
            Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.HeroHealed, 0, amount, healthLeft: health));
        }

        /// <param name="enemyId">Zero when a status hurts.</param>
        public void DamageHero(int enemyId, int damage, bool isStrong = false, string statusId = null)
        {
            Raid.Hero.Health = Mathf.Max(Raid.Hero.Health - damage, 0);
            Events.Add(new RoguelikeTurnEvent(
                RoguelikeTurnEventKind.HeroDamaged, enemyId, damage, isStrong, Raid.Hero.Health, statusId: statusId));
        }

        /// <summary>The enemy starts the chase and does nothing else this turn.</summary>
        public void Notice(RoguelikeEnemyState enemy)
        {
            RoguelikeTurnEventKind kind = enemy.Mood == RoguelikeEnemyMood.Asleep
                ? RoguelikeTurnEventKind.EnemyWokeUp
                : RoguelikeTurnEventKind.EnemyNoticed;
            enemy.Mood = RoguelikeEnemyMood.Chasing;
            enemy.LastSeen = Raid.Hero.Cell;
            enemy.SearchCount = 0;
            enemy.QueueCount = 0;
            enemy.ChaseTurns = 0;
            SurprisedIds.Add(enemy.Id);
            Events.Add(new RoguelikeTurnEvent(kind, enemy.Id));
        }
    }
}
