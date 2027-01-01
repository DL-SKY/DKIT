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
            RoguelikeEnemyState chosen = RoguelikeTargeting.Choose(
                RoguelikeTargeting.FindTargets(context.Raid, context.Map, weapon.Range), targetId);
            int chosenId = chosen.Id;
            bool isAnyHit = false;
            int strikeIndex = 0;
            foreach (RoguelikeWeaponStats strike in FindAttackWeapons(context.Stats, weapon))
            {
                RoguelikeEnemyState enemy = FindLivingEnemy(context.Raid, chosenId);
                // The chosen enemy is dead: leftover strikes of the chain are dropped.
                if (enemy == null)
                    break;

                if (!Reaches(context, strike, chosenId) || !HasAmmo(context, strike))
                    continue;

                int attackBonus = strike.AttackBonus - _definitions.Rules.GetPairedHitPenalty(strikeIndex);
                isAnyHit |= Shoot(
                    context,
                    new List<RoguelikeEnemyState> { enemy },
                    strike.Ammo,
                    strike.AmmoPerShot,
                    attackBonus,
                    strike.Damage,
                    isSure,
                    null,
                    strike.Shot);
                strikeIndex++;
            }

            CountMiss(context.Raid, isAnyHit);
        }

        // The weapon of the command strikes first. Other worn paired weapons follow in the order of the slots.
        private static List<RoguelikeWeaponStats> FindAttackWeapons(RoguelikeCharacterStats stats, RoguelikeWeaponStats weapon)
        {
            List<RoguelikeWeaponStats> result = new List<RoguelikeWeaponStats> { weapon };
            if (!weapon.Paired)
                return result;

            foreach (RoguelikeWeaponStats other in stats.Weapons)
            {
                if (other.Paired && other.ItemUid != weapon.ItemUid)
                    result.Add(other);
            }

            return result;
        }

        private static RoguelikeEnemyState FindLivingEnemy(RoguelikeRaidState raid, int enemyId)
        {
            return raid.Enemies.Find(enemy => enemy.Id == enemyId);
        }

        private static bool Reaches(RoguelikeTurnContext context, RoguelikeWeaponStats weapon, int enemyId)
        {
            return RoguelikeTargeting.FindTargets(context.Raid, context.Map, weapon.Range).Exists(enemy => enemy.Id == enemyId);
        }

        private static bool HasAmmo(RoguelikeTurnContext context, RoguelikeWeaponStats weapon)
        {
            return weapon.Ammo == null || context.Character.CountItems(weapon.Ammo) >= weapon.AmmoPerShot;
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
