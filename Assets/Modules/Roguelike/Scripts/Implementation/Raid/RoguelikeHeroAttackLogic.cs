using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Attacks of the hero: with the weapon and with skills.
    /// </summary>
    public sealed class RoguelikeHeroAttackLogic
    {
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeStatusLogic _statusLogic;
        private readonly RoguelikeHeroItemLogic _itemLogic;

        public RoguelikeHeroAttackLogic(RoguelikeDefinitionsManager definitions, RoguelikeStatusLogic statusLogic, RoguelikeHeroItemLogic itemLogic)
        {
            _definitions = definitions;
            _statusLogic = statusLogic;
            _itemLogic = itemLogic;
        }

        public void Attack(RoguelikeTurnContext context, RoguelikeWeaponStats weapon, int targetId)
        {
            bool isSure = IsSureHit(context.Raid);
            List<RoguelikeEnemyState> targets = RoguelikeTargeting.FindTargets(context.Raid, context.Map, weapon.Range);
            targets = new List<RoguelikeEnemyState> { RoguelikeTargeting.Choose(targets, targetId) };
            CountMiss(context.Raid, Shoot(context, targets, weapon.Ammo, weapon.AmmoPerShot, weapon.AttackBonus, weapon.Damage, isSure, null, weapon.Shot));
        }

        public void UseSkill(RoguelikeTurnContext context, RoguelikeSkillStats skill, int targetId)
        {
            RoguelikeSkillDef definition = skill.Definition;
            // The end of this turn takes one of them at once.
            if (skill.ItemUid == null)
                context.Raid.Cooldowns[definition.Id] = skill.Cooldown + 1;
            else
                context.Raid.ItemCooldowns[skill.ItemUid] = skill.Cooldown + 1;

            // After a leap the hero is already in the new cell.
            bool isAttack = definition.Shape != RoguelikeSkillShape.Leap && definition.Shape != RoguelikeSkillShape.Self;
            bool isAnyHit = isAttack && AttackWithSkill(context, skill, targetId);
            if (definition.SelfStatus != null)
                _statusLogic.ApplyToHero(context, definition.SelfStatus);

            if ((isAnyHit || !isAttack) && RoguelikeDamage.TryParse(definition.Heal, out RoguelikeDamage heal, out _))
                context.HealHero(heal.Roll(context.Random), definition.GetHealLimit(context.Stats.MaxHealth));
        }

        private bool AttackWithSkill(RoguelikeTurnContext context, RoguelikeSkillStats skill, int targetId)
        {
            RoguelikeSkillDef definition = skill.Definition;
            bool isSure = definition.IsSureHit || IsSureHit(context.Raid);
            bool isAnyHit = false;
            int shots = definition.Shape == RoguelikeSkillShape.Target ? Mathf.Max(definition.Shots, 1) : 1;
            for (int i = 0; i < shots; i++)
            {
                List<RoguelikeEnemyState> targets = RoguelikeTargeting.FindSkillTargets(context.Raid, context.Map, definition, targetId);
                if (targets.Count == 0 || (skill.Ammo != null && context.Character.CountItems(skill.Ammo) < skill.AmmoPerShot))
                    break;

                isAnyHit |= Shoot(context, targets, skill.Ammo, skill.AmmoPerShot, skill.AttackBonus, skill.Damage, isSure, definition.Status, definition.Shot);
            }

            // A skill that always hits says nothing about the luck of the player, so it does not take the sure hit away.
            if (!definition.IsSureHit)
                CountMiss(context.Raid, isAnyHit);

            return isAnyHit;
        }

        private bool Shoot(
            RoguelikeTurnContext context,
            List<RoguelikeEnemyState> targets,
            string ammoId,
            int ammoCount,
            int attackBonus,
            RoguelikeDamage damage,
            bool isSure,
            string statusId,
            string shot)
        {
            // One arrow flies through all of them, so it falls near the last one.
            Vector2Int lastCell = targets[targets.Count - 1].Cell.ToVector();
            if (ammoId != null)
                RoguelikeHeroItemLogic.RemoveItems(context.Character, ammoId, ammoCount);

            bool isAnyHit = Hit(context, targets, attackBonus, damage, isSure, statusId, shot);
            if (ammoId != null)
                _itemLogic.LeaveAmmo(context, ammoId, ammoCount, lastCell);

            return isAnyHit;
        }

        public int GetHitPercent(RoguelikeRaidState raid, RoguelikeEnemyState enemy, int attackBonus)
        {
            return IsSureHit(raid) ? 100 : RoguelikeAttack.GetHitPercent(attackBonus + _statusLogic.GetAttackBonus(raid.Hero), GetArmorClass(enemy));
        }

        // The whole action counts as a miss only when nobody was hit.
        private static void CountMiss(RoguelikeRaidState raid, bool isAnyHit)
        {
            raid.MissCount = isAnyHit ? 0 : raid.MissCount + 1;
        }

        private bool Hit(
            RoguelikeTurnContext context,
            List<RoguelikeEnemyState> targets,
            int attackBonus,
            RoguelikeDamage damage,
            bool isSure,
            string statusId,
            string shot)
        {
            bool isAnyHit = false;
            foreach (RoguelikeEnemyState enemy in targets)
            {
                if (shot != null)
                    context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.HeroShot, enemy.Id, shot: shot));

                RoguelikeAttack attack = RoguelikeAttack.Roll(
                    context.Random,
                    attackBonus + _statusLogic.GetAttackBonus(context.Raid.Hero),
                    GetArmorClass(enemy),
                    damage,
                    context.Stats.CritChance,
                    isSure);
                if (!attack.IsHit)
                {
                    context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.HeroMissed, enemy.Id));
                    continue;
                }

                isAnyHit = true;
                context.DamageEnemy(enemy, ReduceAsleep(enemy, attack.Damage), attack.IsCritical);
                if (enemy.Health == 0)
                    continue;

                if (statusId != null)
                {
                    context.Events.Add(_statusLogic.TryApply(enemy, statusId)
                        ? new RoguelikeTurnEvent(RoguelikeTurnEventKind.StatusApplied, enemy.Id, statusId: statusId)
                        : new RoguelikeTurnEvent(RoguelikeTurnEventKind.StatusBlocked, enemy.Id, statusId: _statusLogic.FindBlocker(enemy, statusId)));
                }

                if (enemy.Mood != RoguelikeEnemyMood.Chasing)
                {
                    context.Notice(enemy);
                    continue;
                }

                // Even out of its sight the hit tells where the hero is.
                enemy.LastSeen = context.Raid.Hero.Cell;
                enemy.SearchCount = 0;
                enemy.QueueCount = 0;
            }

            return isAnyHit;
        }

        // Rounded up, so a hit always hurts.
        private int ReduceAsleep(RoguelikeEnemyState enemy, int damage)
        {
            int percent = _definitions.Enemies[enemy.EnemyId].AsleepDamage;
            return percent > 0 && enemy.Mood == RoguelikeEnemyMood.Asleep ? Mathf.CeilToInt(damage * percent / 100f) : damage;
        }

        private int GetArmorClass(RoguelikeEnemyState enemy)
        {
            return _definitions.Enemies[enemy.EnemyId].ArmorClass + _statusLogic.GetArmorClass(enemy);
        }

        /// <summary>After several misses in a row the next attack hits whatever the numbers are.</summary>
        public bool IsSureHit(RoguelikeRaidState raid)
        {
            return raid.MissCount >= _definitions.Rules.MissesBeforeSureHit;
        }
    }
}
