using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// How an enemy fights when it sees the hero: blows, shots and strong strikes shown a turn before.
    /// </summary>
    public sealed class RoguelikeEnemyFightLogic
    {
        private const int PERCENT = 100;

        private readonly RoguelikeStatusLogic _statusLogic;

        public RoguelikeEnemyFightLogic(RoguelikeStatusLogic statusLogic)
        {
            _statusLogic = statusLogic;
        }

        /// <summary>A wounded enemy with a rage hits harder.</summary>
        public static bool IsEnraged(RoguelikeEnemyState enemy, RoguelikeEnemyDef definition)
        {
            return definition.RageDamage != null && enemy.Health * PERCENT < definition.MaxHealth * definition.RageHealth;
        }

        /// <summary>False when the enemy has to come closer first.</summary>
        public bool TryFight(RoguelikeTurnContext context, RoguelikeEnemyState enemy, RoguelikeEnemyDef definition)
        {
            bool isNear = (context.HeroCell - enemy.Cell.ToVector()).sqrMagnitude == 1;
            if (isNear && definition.KeepsDistance && !enemy.HasRetreated && _statusLogic.CanMove(enemy) && TryRetreat(context, enemy))
            {
                // Not twice in a row, or nobody could ever catch it.
                enemy.HasRetreated = true;
                return true;
            }

            enemy.HasRetreated = false;
            if (isNear && definition.StrongDamage != null && ++enemy.MeleeCount >= definition.StrongEvery)
            {
                enemy.MeleeCount = 0;
                enemy.StrikeCell = context.Raid.Hero.Cell;
                context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.StrikePrepared, enemy.Id, cell: context.HeroCell));
                return true;
            }

            if (!isNear && !RoguelikeTargeting.CanShootHero(context.Raid, context.Map, enemy.Cell.ToVector(), definition.AttackRange))
                return false;

            Attack(context, enemy, definition);
            return true;
        }

        /// <summary>The prepared strike always hits whoever has stayed in the cell.</summary>
        public void Strike(RoguelikeTurnContext context, RoguelikeEnemyState enemy, RoguelikeEnemyDef definition)
        {
            Vector2Int cell = enemy.StrikeCell.Value.ToVector();
            enemy.StrikeCell = null;
            if (cell != context.HeroCell)
            {
                context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.StrikeMissed, enemy.Id, cell: cell));
                return;
            }

            RoguelikeDamage.TryParse(definition.StrongDamage, out RoguelikeDamage damage, out _);
            context.DamageHero(enemy.Id, damage?.Roll(context.Random) ?? 0, true);
            _statusLogic.InflictOnHero(context, definition.StrongStatus);
        }

        private void Attack(RoguelikeTurnContext context, RoguelikeEnemyState enemy, RoguelikeEnemyDef definition)
        {
            if (definition.Shot != null)
                context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.EnemyShot, enemy.Id, shot: definition.Shot));

            // The text was checked when the raid was started or continued.
            RoguelikeDamage.TryParse(IsEnraged(enemy, definition) ? definition.RageDamage : definition.Damage, out RoguelikeDamage damage, out _);
            int armorClass = context.Stats.ArmorClass + _statusLogic.GetArmorClass(context.Raid.Hero) + context.GuardArmorClass;
            int attackBonus = definition.AttackBonus + _statusLogic.GetAttackBonus(enemy);
            RoguelikeAttack attack = RoguelikeAttack.Roll(context.Random, attackBonus, armorClass, damage, 0, false);
            if (!attack.IsHit)
            {
                context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.EnemyMissed, enemy.Id));
                return;
            }

            context.DamageHero(enemy.Id, attack.Damage);
            if (definition.HitStatus != null && context.Random.Next(PERCENT) < definition.HitStatusChance)
                _statusLogic.InflictOnHero(context, definition.HitStatus);
        }

        // Straight away from the hero is better than aside: the next turn it can shoot at once.
        private static bool TryRetreat(RoguelikeTurnContext context, RoguelikeEnemyState enemy)
        {
            Vector2Int cell = enemy.Cell.ToVector();
            Vector2Int? best = null;
            foreach (Vector2Int direction in RoguelikeGridPaths.DIRECTIONS)
            {
                Vector2Int next = cell + direction;
                if (!context.IsFree(next))
                    continue;

                if (!best.HasValue || direction == cell - context.HeroCell)
                    best = next;
            }

            if (!best.HasValue)
                return false;

            context.MoveEnemy(enemy, best.Value);
            return true;
        }
    }
}
