using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Decisions of one enemy: sleep, guard, chase, search and fight.
    /// </summary>
    public sealed class RoguelikeEnemyLogic
    {
        private const int PERCENT = 100;

        // Extra cells of a way around other enemies. Behind a longer one the enemy stands in the queue.
        private const int MAX_DETOUR = 4;

        private readonly RoguelikeDefinitionsManager _definitions;

        private readonly RoguelikeStatusLogic _statusLogic;
        private readonly RoguelikeEnemyFightLogic _fightLogic;

        public RoguelikeEnemyLogic(RoguelikeDefinitionsManager definitions, RoguelikeStatusLogic statusLogic, RoguelikeEnemyFightLogic fightLogic)
        {
            _definitions = definitions;
            _statusLogic = statusLogic;
            _fightLogic = fightLogic;
        }

        /// <summary>The enemy hits the cell it has prepared for. The strike is its whole turn.</summary>
        public void PlayStrike(RoguelikeTurnContext context, RoguelikeEnemyState enemy)
        {
            enemy.ChaseTurns++;
            if (_statusLogic.TrySkipAction(enemy))
            {
                enemy.StrikeCell = null;
                context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.StrikeCancelled, enemy.Id));
                return;
            }

            _fightLogic.Strike(context, enemy, _definitions.Enemies[enemy.EnemyId]);
        }

        /// <summary>The enemy will act twice in the next turn. A stunned one loses at least one of the two actions.</summary>
        public bool ActsTwiceNext(RoguelikeEnemyState enemy)
        {
            return IsExtraActionNext(enemy) && !_statusLogic.IsStunned(enemy);
        }

        /// <summary>The next turn brings an extra action. It may be skipped.</summary>
        private bool IsExtraActionNext(RoguelikeEnemyState enemy)
        {
            int period = _definitions.Enemies[enemy.EnemyId].ExtraActionEvery;
            return enemy.Mood == RoguelikeEnemyMood.Chasing && period > 0 && (enemy.ChaseTurns + 1) % period == 0;
        }

        public void Play(RoguelikeTurnContext context, RoguelikeEnemyState enemy)
        {
            RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
            bool hasExtraAction = IsExtraActionNext(enemy);
            if (TrySkipAction(context, enemy))
            {
                enemy.ChaseTurns++;
                // Every action is skipped apart: the stun may end between two actions of one turn.
                if (hasExtraAction && !TrySkipAction(context, enemy))
                    Chase(context, enemy, definition);

                return;
            }

            if (enemy.Mood == RoguelikeEnemyMood.Asleep)
            {
                if (IsNear(enemy.Cell.ToVector(), context.HeroCell) && context.Random.Next(PERCENT) < definition.WakeChance)
                    context.Notice(enemy);

                return;
            }

            if (enemy.Mood == RoguelikeEnemyMood.OnGuard)
            {
                if (SeesHero(context, enemy, definition))
                    context.Notice(enemy);

                return;
            }

            enemy.ChaseTurns++;
            Chase(context, enemy, definition);

            // A strike prepared now must wait for the answer of the player.
            if (hasExtraAction && !enemy.StrikeCell.HasValue && enemy.Mood == RoguelikeEnemyMood.Chasing && context.Raid.Hero.Health > 0)
                Chase(context, enemy, definition);
        }

        private bool TrySkipAction(RoguelikeTurnContext context, RoguelikeEnemyState enemy)
        {
            if (!_statusLogic.TrySkipAction(enemy))
                return false;

            context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.EnemySkipped, enemy.Id));
            return true;
        }

        private void Chase(RoguelikeTurnContext context, RoguelikeEnemyState enemy, RoguelikeEnemyDef definition)
        {
            bool canMove = _statusLogic.CanMove(enemy);
            if (!SeesHero(context, enemy, definition))
            {
                // The search waits: an enemy that cannot walk must not give it up.
                if (canMove)
                    Search(context, enemy, definition);

                return;
            }

            enemy.LastSeen = context.Raid.Hero.Cell;
            enemy.SearchCount = 0;
            enemy.QueueCount = 0;
            if (!_fightLogic.TryFight(context, enemy, definition) && canMove)
                TryMoveTo(context, enemy, FindPlaceToFight(context, enemy, definition));
        }

        // A shooter goes to the line of the hero, the others go to the hero.
        private static Vector2Int FindPlaceToFight(RoguelikeTurnContext context, RoguelikeEnemyState enemy, RoguelikeEnemyDef definition)
        {
            if (!definition.KeepsDistance)
                return context.HeroCell;

            Dictionary<Vector2Int, int> distances = RoguelikeGridPaths.GetDistances(enemy.Cell.ToVector(), context.IsFree);
            return RoguelikeTargeting.FindShootingCell(context.Raid, context.Map, definition.AttackRange, distances) ?? context.HeroCell;
        }

        private static bool SeesHero(RoguelikeTurnContext context, RoguelikeEnemyState enemy, RoguelikeEnemyDef definition)
        {
            return context.Map.CanSee(context.Raid, enemy.Cell.ToVector(), context.HeroCell, definition.SightRange);
        }

        // First to the last place of the hero, then around it.
        private static void Search(RoguelikeTurnContext context, RoguelikeEnemyState enemy, RoguelikeEnemyDef definition)
        {
            if (enemy.SearchCount == 0 && enemy.LastSeen.HasValue && TryGoToLastSeen(context, enemy, definition))
                return;

            enemy.SearchCount++;
            if (enemy.SearchCount > definition.SearchTurns)
            {
                enemy.Mood = RoguelikeEnemyMood.OnGuard;
                enemy.LastSeen = null;
                enemy.SearchCount = 0;
                enemy.QueueCount = 0;
                return;
            }

            List<Vector2Int> ways = new List<Vector2Int>();
            foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
            {
                Vector2Int next = enemy.Cell.ToVector() + direction;
                if (context.IsFree(next))
                    ways.Add(next);
            }

            if (ways.Count > 0)
                context.MoveEnemy(enemy, ways[context.Random.Next(ways.Count)]);
        }

        // False when it has come or cannot come, so the search begins.
        private static bool TryGoToLastSeen(RoguelikeTurnContext context, RoguelikeEnemyState enemy, RoguelikeEnemyDef definition)
        {
            Vector2Int target = enemy.LastSeen.Value.ToVector();
            Vector2Int cell = enemy.Cell.ToVector();
            if (target == cell || (IsNear(target, cell) && context.Raid.IsTaken(target)))
                return false;

            if (TryMoveTo(context, enemy, target))
            {
                enemy.QueueCount = 0;
                return true;
            }

            // Closed by other enemies for a while, but not forever: the first one may stay on guard there.
            enemy.QueueCount++;
            return enemy.QueueCount <= definition.SearchTurns;
        }

        /// <summary>One step of the shortest way. When other enemies close it, the enemy waits in the queue behind them.</summary>
        private static bool TryMoveTo(RoguelikeTurnContext context, RoguelikeEnemyState enemy, Vector2Int target)
        {
            Vector2Int cell = enemy.Cell.ToVector();
            Dictionary<Vector2Int, int> distances = RoguelikeGridPaths.GetDistances(target, context.Map.IsWalkable);
            if (!distances.TryGetValue(cell, out int distance))
                return false;

            Dictionary<Vector2Int, int> freeDistances = RoguelikeGridPaths.GetDistances(target, next => next == cell || context.IsFree(next));
            if (freeDistances.TryGetValue(cell, out int freeDistance) && freeDistance <= distance + MAX_DETOUR)
            {
                distances = freeDistances;
                distance = freeDistance;
            }

            // Of two equal ways the one along the longer side looks more natural.
            Vector2Int offset = target - cell;
            Vector2Int? best = null;
            foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
            {
                Vector2Int next = cell + direction;
                if (!distances.TryGetValue(next, out int nextDistance) || nextDistance >= distance || !context.IsFree(next))
                    continue;

                bool isAlongLongerSide = (direction.x != 0) == (Mathf.Abs(offset.x) >= Mathf.Abs(offset.y));
                if (!best.HasValue || isAlongLongerSide)
                    best = next;
            }

            if (!best.HasValue)
                return false;

            context.MoveEnemy(enemy, best.Value);
            return true;
        }

        private static bool IsNear(Vector2Int first, Vector2Int second)
        {
            return Mathf.Abs(first.x - second.x) + Mathf.Abs(first.y - second.y) == 1;
        }
    }
}
