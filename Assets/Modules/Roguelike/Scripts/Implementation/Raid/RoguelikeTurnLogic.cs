using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Rules of a turn: the hero acts, prepared strikes land, the other enemies act one by one, then statuses and cooldowns go on.
    /// </summary>
    public sealed class RoguelikeTurnLogic
    {
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeHeroAttackLogic _attackLogic;
        private readonly RoguelikeEnemyLogic _enemyLogic;
        private readonly RoguelikeStatusLogic _statusLogic;
        private readonly RoguelikeHeroItemLogic _itemLogic;
        private readonly RoguelikeEquipmentRules _equipmentRules;
        private readonly RoguelikeRewardLogic _rewardLogic;
        private readonly RoguelikeLevelMapCache _maps;

        public RoguelikeTurnLogic(
            RoguelikeDefinitionsManager definitions,
            RoguelikeCharacterCalculator calculator,
            RoguelikeHeroAttackLogic attackLogic,
            RoguelikeEnemyLogic enemyLogic,
            RoguelikeStatusLogic statusLogic,
            RoguelikeHeroItemLogic itemLogic,
            RoguelikeEquipmentRules equipmentRules,
            RoguelikeRewardLogic rewardLogic,
            RoguelikeLevelMapCache maps)
        {
            _definitions = definitions;
            _calculator = calculator;
            _attackLogic = attackLogic;
            _enemyLogic = enemyLogic;
            _statusLogic = statusLogic;
            _itemLogic = itemLogic;
            _equipmentRules = equipmentRules;
            _rewardLogic = rewardLogic;
            _maps = maps;
        }

        /// <summary>
        /// Changes the profile, so it is called only by <see cref="State.Actions.PlayRoguelikeTurnStateAction"/>.
        /// </summary>
        public RoguelikeTurn Play(RoguelikeProfile profile, RoguelikeHeroMove move)
        {
            RoguelikeRaidState raid = profile.Raid;
            RoguelikeTurn turn = new RoguelikeTurn(move);
            List<RoguelikeEnemyState> visibleBefore = FindVisibleEnemies(raid);
            bool hasMoved = raid.Hero.Cell.ToVector() != move.Cell;
            raid.Hero.Cell = RoguelikeCellState.From(move.Cell);
            raid.Hero.Facing = move.Facing;
            if (!move.SpendsTurn)
                return turn;

            RoguelikeTurnContext context = new RoguelikeTurnContext(
                profile,
                _calculator.Calculate(profile.FindCharacter(raid.CharacterId)),
                RoguelikeRandom.FromState(raid.RandomState),
                _maps,
                turn.Events,
                OnEnemyDied);
            raid.TurnCount++;
            switch (move.Kind)
            {
                case RoguelikeHeroMoveKind.Attack:
                    RoguelikeWeaponStats weapon = context.Stats.FindWeapon(move.ItemUid);
                    turn.WeaponUid = weapon.ItemUid;
                    _attackLogic.Attack(context, weapon, move.TargetId);
                    break;
                case RoguelikeHeroMoveKind.UseSkill:
                    RoguelikeSkillStats skill = context.Stats.FindSkill(move.SkillId, move.ItemUid);
                    turn.WeaponUid = hasMoved || skill.Definition.Shape == RoguelikeSkillShape.Self ? null : skill.WeaponUid;
                    _attackLogic.UseSkill(context, skill, move.TargetId);
                    break;
                case RoguelikeHeroMoveKind.Wait:
                    _statusLogic.TrySkipAction(raid.Hero);
                    break;
                case RoguelikeHeroMoveKind.Guard:
                    context.GuardArmorClass = _definitions.Items[context.Character.FindItem(move.ItemUid).ItemId].Activation.ArmorClass;
                    context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.HeroGuarded, 0, context.GuardArmorClass));
                    break;
                case RoguelikeHeroMoveKind.UseItem:
                    _itemLogic.Drink(context, move.ItemUid);
                    break;
                case RoguelikeHeroMoveKind.Equip:
                    RoguelikeEquipmentRules.Put(context.Character, move.ItemUid, _equipmentRules.FindSlots(context.Character, move.ItemUid));
                    context.Stats = _calculator.Calculate(context.Character);
                    break;
                case RoguelikeHeroMoveKind.TakeOff:
                    RoguelikeEquipmentRules.TakeOff(context.Character, move.ItemUid);
                    context.Stats = _calculator.Calculate(context.Character);
                    break;
                case RoguelikeHeroMoveKind.OpenWall:
                    OpenWall(context);
                    break;
            }

            PlayEnemies(context);
            if (raid.Hero.Health > 0)
                TickStatuses(context);

            TickCooldowns(raid);
            if (raid.Hero.Health > 0)
                EndTurn(context, turn, hasMoved);

            raid.RandomState = context.Random.State;
            RoguelikeStatisticsLogic.CountTurn(raid, turn, context.Map);
            if (raid.Hero.Health <= 0)
            {
                RoguelikeStatisticsLogic.Finish(profile, RoguelikeStatisticsLogic.FindKiller(raid, turn));
                turn.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.HeroDied, 0));
                profile.Characters.RemoveAll(character => character.Id == raid.CharacterId);
                profile.Raid = null;
                profile.Candidates = null;
                return turn;
            }

            RoguelikeExploration.Explore(raid, context.Map, _definitions.Rules.SightRange);
            bool isDescentReached = hasMoved && context.Map.Level.GetSymbol(move.Cell) == RoguelikeRoomSymbols.DESCENT;
            turn.StopsWalking = isDescentReached
                || FindVisibleEnemies(raid).Exists(enemy => !visibleBefore.Contains(enemy));
            return turn;
        }

        // The hero is alive.
        private void EndTurn(RoguelikeTurnContext context, RoguelikeTurn turn, bool hasMoved)
        {
            context.HealHero(GetPerkHealing(context.Raid, context.Stats), context.Stats.MaxHealth);
            turn.ChestItems = _itemLogic.CollectFromCell(context, hasMoved);
            if (_rewardLogic.TryLevelUp(context.Raid, context.Character, context.Random))
                context.Events.Add(new RoguelikeTurnEvent(
                    RoguelikeTurnEventKind.LevelUp, 0, context.Character.Level, healthLeft: context.Raid.Hero.Health));
        }

        /// <summary>
        /// Health that perks give at the end of the current turn. In the descent, which is a turn too, only this and cooldowns work.
        /// </summary>
        public static int GetPerkHealing(RoguelikeRaidState raid, RoguelikeCharacterStats stats)
        {
            int health = raid.Hero.Health;
            foreach (RoguelikePerkDef perk in stats.Perks)
            {
                if (perk.HealEvery > 0 && raid.TurnCount % perk.HealEvery == 0)
                    health = Mathf.Max(health, Mathf.Min(health + perk.HealAmount, stats.MaxHealth * perk.HealLimit / 100));
            }

            return health - raid.Hero.Health;
        }

        private void OnEnemyDied(RoguelikeTurnContext context, RoguelikeEnemyState enemy)
        {
            int experience = _definitions.Enemies[enemy.EnemyId].Experience;
            context.Character.Experience += experience;
            context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.EnemyDied, enemy.Id, experience));
            _itemLogic.DropLoot(context, enemy);
        }

        /// <summary>Enemies the hero can see by turning around.</summary>
        public List<RoguelikeEnemyState> FindVisibleEnemies(RoguelikeRaidState raid)
        {
            return _maps.Get(raid.Level).FindVisibleEnemies(raid, _definitions.Rules.SightRange);
        }

        public bool IsHeroStunned(RoguelikeRaidState raid)
        {
            return _statusLogic.IsStunned(raid.Hero);
        }

        /// <summary>False when a status does not let the hero step or leap.</summary>
        public bool CanHeroMove(RoguelikeRaidState raid)
        {
            return _statusLogic.CanMove(raid.Hero);
        }

        /// <summary>Null when the character of the raid cannot be calculated.</summary>
        public RoguelikeCharacterStats GetHeroStats(RoguelikeProfile profile)
        {
            return _calculator.Calculate(profile.FindCharacter(profile.Raid.CharacterId));
        }

        /// <summary>Whom the weapon reaches, the nearest first.</summary>
        /// <param name="weaponUid">Null for the first held weapon.</param>
        public List<RoguelikeEnemyState> FindTargets(RoguelikeProfile profile, string weaponUid = null)
        {
            RoguelikeWeaponStats weapon = GetHeroStats(profile)?.FindWeapon(weaponUid);
            return weapon == null
                ? new List<RoguelikeEnemyState>()
                : RoguelikeTargeting.FindTargets(profile.Raid, _maps.Get(profile.Raid.Level), weapon.Range);
        }

        /// <summary>
        /// Whom a held weapon or a skill with one target reaches. Targets of the first weapon go first.
        /// A cooldown does not matter: the chosen enemy must stay chosen after the skill is used.
        /// </summary>
        public List<RoguelikeEnemyState> FindChoices(RoguelikeProfile profile)
        {
            List<RoguelikeEnemyState> result = new List<RoguelikeEnemyState>();
            RoguelikeCharacterStats stats = GetHeroStats(profile);
            if (stats == null)
                return result;

            foreach (RoguelikeWeaponStats weapon in stats.Weapons)
                result.AddRange(FindTargets(profile, weapon.ItemUid).Where(enemy => !result.Contains(enemy)).ToList());

            foreach (RoguelikeSkillStats skill in FindTargetSkills(profile))
            {
                foreach (RoguelikeEnemyState enemy in FindSkillTargets(profile.Raid, skill))
                {
                    if (!result.Contains(enemy))
                        result.Add(enemy);
                }
            }

            return result;
        }

        private List<RoguelikeEnemyState> FindSkillTargets(RoguelikeRaidState raid, RoguelikeSkillStats skill)
        {
            return RoguelikeTargeting.FindTargets(raid, _maps.Get(raid.Level), skill.Definition.Range);
        }

        private IEnumerable<RoguelikeSkillStats> FindTargetSkills(RoguelikeProfile profile)
        {
            RoguelikeCharacterStats stats = GetHeroStats(profile);
            return stats == null
                ? Enumerable.Empty<RoguelikeSkillStats>()
                : stats.Skills.Concat(stats.ItemSkills).Where(skill => skill.IsWeaponRight
                    && RoguelikeTargeting.HasChosenTarget(skill.Definition));
        }

        /// <summary>False when neither a weapon nor a skill reaches anybody.</summary>
        public bool TryGetTarget(RoguelikeProfile profile, int targetId, out RoguelikeTarget target)
        {
            target = default;
            RoguelikeRaidState raid = profile?.Raid;
            if (raid?.Hero == null || raid.Level == null || raid.Enemies == null)
                return false;

            RoguelikeEnemyState enemy = RoguelikeTargeting.Choose(FindChoices(profile), targetId);
            if (enemy == null)
                return false;

            RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
            bool canAttack = FindTargets(profile).Contains(enemy);
            // The chance of the first weapon that reaches, in the order of the buttons.
            RoguelikeWeaponStats reaching = GetHeroStats(profile).Weapons.Find(weapon => FindTargets(profile, weapon.ItemUid).Contains(enemy));
            int percent;
            if (reaching != null)
            {
                percent = _attackLogic.GetHitPercent(raid, enemy, reaching.AttackBonus);
            }
            else
            {
                RoguelikeSkillStats skill = FindTargetSkills(profile).First(item => FindSkillTargets(raid, item).Contains(enemy));
                percent = skill.Definition.IsSureHit ? 100 : _attackLogic.GetHitPercent(raid, enemy, skill.AttackBonus);
            }

            target = new RoguelikeTarget(enemy.Id, enemy.Health, definition.MaxHealth, percent, canAttack);
            return true;
        }

        private void PlayEnemies(RoguelikeTurnContext context)
        {
            List<RoguelikeEnemyState> others = new List<RoguelikeEnemyState>();
            foreach (RoguelikeEnemyState enemy in context.Raid.Enemies)
            {
                if (enemy.StrikeCell.HasValue)
                    _enemyLogic.PlayStrike(context, enemy);
                else if (!context.SurprisedIds.Contains(enemy.Id))
                    others.Add(enemy);

                if (context.Raid.Hero.Health <= 0)
                    return;
            }

            foreach (RoguelikeEnemyState enemy in others)
            {
                _enemyLogic.Play(context, enemy);
                if (context.Raid.Hero.Health <= 0)
                    return;
            }
        }

        private void TickStatuses(RoguelikeTurnContext context)
        {
            TickStatuses(context, context.Raid.Hero, (damage, statusId) => context.DamageHero(0, damage, false, statusId));
            // The raid is over, as after a deadly strike of an enemy.
            if (context.Raid.Hero.Health <= 0)
                return;

            // The dead leave the list.
            foreach (RoguelikeEnemyState enemy in new List<RoguelikeEnemyState>(context.Raid.Enemies))
                TickStatuses(context, enemy, (damage, statusId) => context.DamageEnemy(enemy, damage, false, statusId));
        }

        private void TickStatuses(RoguelikeTurnContext context, RoguelikeCreatureState creature, Action<int, string> hurt)
        {
            foreach (RoguelikeStatusState status in new List<RoguelikeStatusState>(creature.Statuses))
            {
                int damage = _statusLogic.Tick(creature, status, context.Random);
                if (damage > 0)
                    hurt(damage, status.StatusId);

                if (creature.Health <= 0)
                    return;
            }
        }

        /// <summary>One turn has passed. Called only by state-actions.</summary>
        public static void TickCooldowns(RoguelikeRaidState raid)
        {
            Tick(raid.Cooldowns);
            Tick(raid.ItemCooldowns);
        }

        private static void Tick(Dictionary<string, int> cooldowns)
        {
            foreach (string id in new List<string>(cooldowns.Keys))
            {
                if (--cooldowns[id] <= 0)
                    cooldowns.Remove(id);
            }
        }

        // The secret wall becomes ordinary floor for good.
        private static void OpenWall(RoguelikeTurnContext context)
        {
            Vector2Int cell = context.HeroCell + context.Raid.Hero.Facing.ToOffset();
            List<string> rows = new List<string>(context.Raid.Level.Rows);
            char[] row = rows[cell.y].ToCharArray();
            row[cell.x] = RoguelikeRoomSymbols.FLOOR;
            rows[cell.y] = new string(row);
            context.Raid.Level.Rows = rows;
            context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.WallOpened, 0, cell: cell));
        }
    }
}
