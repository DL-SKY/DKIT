using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Roguelike.Scripts.Implementation.State.Actions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Rules of a turn: the hero acts, prepared strikes land, the other enemies act one by one, then statuses and cooldowns go on.
    /// </summary>
    public sealed class RoguelikeTurnLogic
    {
        private const int PERCENT = 100;

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeHeroAttackLogic _attackLogic;
        private readonly RoguelikeEnemyLogic _enemyLogic;
        private readonly RoguelikeStatusLogic _statusLogic;
        private readonly RoguelikeHeroItemLogic _itemLogic;
        private readonly RoguelikeEquipmentRules _equipmentRules;
        private readonly RoguelikeRewardLogic _rewardLogic;
        private readonly RoguelikeLevelMapCache _maps;
        private readonly RoguelikeQuestLogic _questLogic;

        public RoguelikeTurnLogic(
            RoguelikeDefinitionsManager definitions,
            RoguelikeCharacterCalculator calculator,
            RoguelikeHeroAttackLogic attackLogic,
            RoguelikeEnemyLogic enemyLogic,
            RoguelikeStatusLogic statusLogic,
            RoguelikeHeroItemLogic itemLogic,
            RoguelikeEquipmentRules equipmentRules,
            RoguelikeRewardLogic rewardLogic,
            RoguelikeLevelMapCache maps,
            RoguelikeQuestLogic questLogic)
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
            _questLogic = questLogic;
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
            RoguelikeCellState oldCell = raid.Hero.Cell;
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
                    bool isAttack = skill.Definition.Shape != RoguelikeSkillShape.Leap && skill.Definition.Shape != RoguelikeSkillShape.Self;
                    turn.WeaponUid = isAttack ? skill.WeaponUid : null;
                    // The hero attacks from the old cell and jumps back only then. A leap has no attack.
                    if (isAttack)
                        raid.Hero.Cell = oldCell;

                    _attackLogic.UseSkill(context, skill, move.TargetId);
                    raid.Hero.Cell = RoguelikeCellState.From(move.Cell);
                    break;
                case RoguelikeHeroMoveKind.Wait:
                    if (_statusLogic.TrySkipAction(raid.Hero))
                        context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.HeroSkipped, 0));

                    break;
                case RoguelikeHeroMoveKind.Guard:
                    context.GuardArmorClass = _definitions.Items[context.Character.FindItem(move.ItemUid).ItemId].Activation.ArmorClass;
                    context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.HeroGuarded, 0, context.GuardArmorClass));
                    break;
                case RoguelikeHeroMoveKind.UseItem:
                    _itemLogic.Drink(context, move.ItemUid);
                    break;
                case RoguelikeHeroMoveKind.Equip:
                    RoguelikePropertyDef curse = _equipmentRules.Put(
                        context.Character, move.ItemUid, _equipmentRules.FindSlots(context.Character, move.ItemUid));
                    if (curse != null)
                        AddLearned(context, RoguelikeTurnEventKind.CurseFound, context.Character.FindItem(move.ItemUid), curse.Id);

                    ChangeStats(context);
                    break;
                case RoguelikeHeroMoveKind.TakeOff:
                    RoguelikeEquipmentRules.TakeOff(context.Character, move.ItemUid);
                    ChangeStats(context);
                    break;
                case RoguelikeHeroMoveKind.Identify:
                    _itemLogic.Identify(context, move.ItemUid, move.SourceUid);
                    AddLearned(context, RoguelikeTurnEventKind.ItemIdentified, context.Character.FindItem(move.ItemUid), null);
                    break;
                case RoguelikeHeroMoveKind.RemoveCurse:
                    _itemLogic.RemoveCurse(context, move.ItemUid, move.SourceUid);
                    AddLearned(context, RoguelikeTurnEventKind.CurseRemoved, context.Character.FindItem(move.ItemUid), null);
                    break;
                case RoguelikeHeroMoveKind.Return:
                    _itemLogic.ReturnHome(context, move.ItemUid);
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

            if (move.Kind == RoguelikeHeroMoveKind.Return)
            {
                turn.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.HeroReturned, 0));
                new FinishRoguelikeRaidStateAction(CreateHomeChoice(raid, context.Character), _definitions).Execute(profile);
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
            context.HealHero(GetBonusHealing(context.Raid, context.Stats), context.Stats.MaxHealth);
            LearnProperties(context);
            turn.ChestItems = _itemLogic.CollectFromCell(context, hasMoved);
            if (_rewardLogic.TryLevelUp(context.Raid, context.Character, context.Random))
                context.Events.Add(new RoguelikeTurnEvent(
                    RoguelikeTurnEventKind.LevelUp, 0, context.Character.Level, healthLeft: context.Raid.Hero.Health));
        }

        /// <summary>
        /// Health that perks and worn items give at the end of the current turn. In the descent, which is a turn too, only this and cooldowns work.
        /// </summary>
        public static int GetBonusHealing(RoguelikeRaidState raid, RoguelikeCharacterStats stats)
        {
            int health = raid.Hero.Health;
            foreach (RoguelikeBonusDef bonus in stats.Bonuses)
            {
                if (bonus.HealEvery > 0 && raid.TurnCount % bonus.HealEvery == 0)
                    health = Mathf.Max(health, Mathf.Min(health + bonus.HealAmount, stats.MaxHealth * bonus.HealLimit / 100));
            }

            return health - raid.Hero.Health;
        }

        // Every worn item with unknown properties has its own chance, and only one property of it becomes known at a time.
        private void LearnProperties(RoguelikeTurnContext context)
        {
            int chance = _definitions.Rules.GetLearnChance(context.Stats.Stats.Magic);
            foreach (RoguelikeItemState item in context.Stats.Equipped)
            {
                if (!RoguelikeItemProperties.HasUnknown(item, _definitions) || context.Random.Next(PERCENT) >= chance)
                    continue;

                RoguelikePropertyDef property = RoguelikeItemProperties.LearnNext(item, _definitions);
                AddLearned(context, RoguelikeTurnEventKind.PropertyLearned, item, property.Id);
            }
        }

        private static void AddLearned(RoguelikeTurnContext context, RoguelikeTurnEventKind kind, RoguelikeItemState item, string propertyId)
        {
            context.Events.Add(new RoguelikeTurnEvent(kind, 0, itemId: item.ItemId, count: item.Count, propertyId: propertyId));
        }

        // Other worn items give other numbers. The health never grows from it, or the hero would heal by changing clothes.
        private void ChangeStats(RoguelikeTurnContext context)
        {
            context.Stats = _calculator.Calculate(context.Character);
            context.Raid.Hero.Health = Mathf.Min(context.Raid.Hero.Health, context.Stats.MaxHealth);
        }

        private void OnEnemyDied(RoguelikeTurnContext context, RoguelikeEnemyState enemy)
        {
            int experience = _definitions.Enemies[enemy.EnemyId].Experience;
            RoguelikeRewardLogic.AddExperience(context.Character, experience);
            context.Events.Add(new RoguelikeTurnEvent(RoguelikeTurnEventKind.EnemyDied, enemy.Id, experience));
            _itemLogic.DropLoot(context, enemy);
            _questLogic.TryCompleteKill(context.Raid, enemy);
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
            // The player sees only what is known about the worn items.
            RoguelikeCharacterStats known = _calculator.CalculateKnown(profile.FindCharacter(raid.CharacterId));
            bool isUnsure = known.HasUnknown && !_attackLogic.IsSureHit(raid);
            // The chance of the first weapon that reaches, in the order of the buttons.
            RoguelikeWeaponStats reaching = known.Weapons.Find(weapon => FindTargets(profile, weapon.ItemUid).Contains(enemy));
            int percent;
            if (reaching != null)
            {
                percent = _attackLogic.GetHitPercent(raid, enemy, reaching.AttackBonus);
            }
            else
            {
                RoguelikeSkillStats skill = FindTargetSkills(profile).First(item => FindSkillTargets(raid, item).Contains(enemy));
                int attackBonus = known.FindSkill(skill.Definition.Id, skill.ItemUid).AttackBonus;
                percent = skill.Definition.IsSureHit ? PERCENT : _attackLogic.GetHitPercent(raid, enemy, attackBonus);
                isUnsure &= !skill.Definition.IsSureHit;
            }

            target = new RoguelikeTarget(enemy.Id, enemy.Health, definition.MaxHealth, percent, isUnsure, canAttack);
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
            {
                RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
                // Before the tick: the last turn of a fire stops the healing too.
                bool isHealing = definition.HealPerTurn > 0
                    && !enemy.Statuses.Exists(status => definition.HealStoppedBy?.Contains(status.StatusId) == true);
                TickStatuses(context, enemy, (damage, statusId) => context.DamageEnemy(enemy, damage, false, statusId));
                if (isHealing && enemy.Health > 0)
                    context.HealEnemy(enemy, definition.HealPerTurn, definition.MaxHealth);
            }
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

        private RoguelikeRaidChoice CreateHomeChoice(RoguelikeRaidState raid, RoguelikeCharacterState character)
        {
            bool isLastLevel = _definitions.Raids.TryGetValue(raid.RaidId, out RoguelikeRaidDef definition)
                && raid.Depth >= definition.Levels.Count
                && _maps.Get(raid.Level).Level.GetSymbol(raid.Hero.Cell.ToVector()) == RoguelikeRoomSymbols.DESCENT;
            return new RoguelikeRaidChoice
            {
                IsHome = true,
                IsLastLevel = isLastLevel,
                Depth = raid.Depth,
                Turn = raid.TurnCount,
                Health = raid.Hero.Health,
                MaxHealth = _calculator.Calculate(character)?.MaxHealth ?? 0,
                HealingPotions = CountPotions(character, potion => potion.Heal != null),
                CooldownPotions = CountPotions(character, potion => potion.CooldownCut > 0),
            };
        }

        private int CountPotions(RoguelikeCharacterState character, System.Func<RoguelikePotionDef, bool> isRight)
        {
            return character?.Items
                .Where(item => _definitions.Items.TryGetValue(item.ItemId, out RoguelikeItemDef definition) && definition.Potion != null && isRight(definition.Potion))
                .Sum(item => item.Count) ?? 0;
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
