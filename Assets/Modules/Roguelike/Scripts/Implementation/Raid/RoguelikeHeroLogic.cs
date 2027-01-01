using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Carries out commands of the player: checks the rules, plays the turn and tells what has happened.
    /// It knows nothing about the scene.
    /// </summary>
    public sealed class RoguelikeHeroLogic
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeTurnLogic _turnLogic;
        private readonly RoguelikeLevelMapCache _maps;
        private readonly RoguelikeHeroItemLogic _itemLogic;
        private readonly RoguelikeEquipmentRules _equipmentRules;
        private readonly RoguelikeRewardLogic _rewardLogic;

        public RoguelikeHeroLogic(
            RoguelikeStateManager stateManager,
            RoguelikeTurnLogic turnLogic,
            RoguelikeLevelMapCache maps,
            RoguelikeHeroItemLogic itemLogic,
            RoguelikeEquipmentRules equipmentRules,
            RoguelikeRewardLogic rewardLogic)
        {
            _turnLogic = turnLogic;
            _stateManager = stateManager;
            _maps = maps;
            _itemLogic = itemLogic;
            _equipmentRules = equipmentRules;
            _rewardLogic = rewardLogic;
        }

        /// <summary>False when there is no raid to act in.</summary>
        public bool TryExecute(RoguelikeHeroAction action, out RoguelikeTurn turn)
        {
            turn = null;
            RoguelikeRaidState raid = FindRaid();
            if (raid == null)
                return false;

            RoguelikeHeroMove move = Resolve(raid, action);
            // A stunned hero may only look around. Everything else becomes the skipped action.
            if (move.SpendsTurn && _turnLogic.IsHeroStunned(raid))
                move = Resolve(raid, RoguelikeHeroCommand.Wait);

            if (move.Kind != RoguelikeHeroMoveKind.Blocked)
                return _stateManager.PlayTurn(_turnLogic, move, out turn);

            turn = new RoguelikeTurn(move);
            return true;
        }

        /// <summary>False when a status takes the next action of the hero or holds him in the cell.</summary>
        public bool CanLeaveCell()
        {
            RoguelikeRaidState raid = FindRaid();
            return raid != null && !_turnLogic.IsHeroStunned(raid) && _turnLogic.CanHeroMove(raid);
        }

        /// <summary>The hero looks at a secret wall and can open it.</summary>
        public bool CanOpenWall()
        {
            return Is(RoguelikeHeroCommand.OpenWall, RoguelikeHeroMoveKind.OpenWall);
        }

        /// <summary>
        /// The action was asked for a certain enemy that is dead or out of reach now, so it would go to somebody else.
        /// </summary>
        public bool IsTargetLost(RoguelikeHeroAction action)
        {
            RoguelikeRaidState raid = FindRaid();
            if (raid == null || action.TargetId == 0)
                return false;

            if (action.Command == RoguelikeHeroCommand.Attack)
                return !FindTargets(action.ItemUid).Exists(enemy => enemy.Id == action.TargetId);

            if (action.Command != RoguelikeHeroCommand.UseSkill)
                return false;

            RoguelikeSkillDef skill = _turnLogic.GetHeroStats(_stateManager.State)?.FindSkill(action.SkillId, action.ItemUid)?.Definition;
            return skill != null
                && RoguelikeTargeting.HasChosenTarget(skill)
                && !RoguelikeTargeting.FindTargets(raid, _maps.Get(raid.Level), skill.Range).Exists(enemy => enemy.Id == action.TargetId);
        }

        /// <summary>Whom the player can choose: reached by a weapon or by a skill, even when it is not ready. Empty without a raid.</summary>
        public List<RoguelikeEnemyState> FindChoices()
        {
            return FindRaid() == null ? new List<RoguelikeEnemyState>() : _turnLogic.FindChoices(_stateManager.State);
        }

        /// <summary>Whom an attack with the weapon reaches, the nearest first. Empty without a raid.</summary>
        /// <param name="weaponUid">Null for the first held weapon.</param>
        public List<RoguelikeEnemyState> FindTargets(string weaponUid = null)
        {
            RoguelikeRaidState raid = FindRaid();
            return raid == null ? new List<RoguelikeEnemyState>() : _turnLogic.FindTargets(_stateManager.State, weaponUid);
        }

        /// <summary>False when neither a weapon nor a skill reaches anybody.</summary>
        /// <param name="targetId">Zero or an enemy out of reach means the nearest one.</param>
        public bool TryGetTarget(out RoguelikeTarget target, int targetId = 0)
        {
            return _turnLogic.TryGetTarget(_stateManager.State, targetId, out target);
        }

        /// <summary>Skills of the hero in the raid. Empty without a raid.</summary>
        /// <param name="targetId">The chosen enemy. Zero means the nearest one.</param>
        public List<RoguelikeSkillInfo> GetSkills(int targetId = 0)
        {
            RoguelikeRaidState raid = FindRaid();
            RoguelikeCharacterStats stats = raid == null ? null : _turnLogic.GetHeroStats(_stateManager.State);
            if (stats == null)
                return new List<RoguelikeSkillInfo>();

            return stats.Skills
                .Select(skill => new RoguelikeSkillInfo(
                    skill.Definition.Id,
                    skill.Definition.Name,
                    raid.GetCooldown(skill.Definition.Id),
                    FindReason(raid, skill, targetId)))
                .ToList();
        }

        /// <summary>Numbers of a skill of the hero. Null when it is not known.</summary>
        public RoguelikeSkillStats FindSkill(string skillId)
        {
            return FindRaid() == null ? null : _turnLogic.GetHeroStats(_stateManager.State)?.FindSkill(skillId);
        }

        /// <summary>Worn items with a button, in the order of the slots. Empty without a raid.</summary>
        /// <param name="targetId">The chosen enemy. Zero means the nearest one.</param>
        public List<RoguelikeActivationInfo> GetActivations(int targetId = 0)
        {
            List<RoguelikeActivationInfo> result = new List<RoguelikeActivationInfo>();
            RoguelikeCharacterState character = FindCharacter();
            RoguelikeCharacterStats stats = character == null ? null : _turnLogic.GetHeroStats(_stateManager.State);
            if (stats == null)
                return result;

            foreach (RoguelikeItemState item in stats.Equipped)
            {
                RoguelikeItemDef definition = _itemLogic.FindDefinition(item.ItemId);
                if (definition?.Activation == null)
                    continue;

                RoguelikeActivationInfo? info = CreateActivation(character, stats, item, definition, targetId);
                if (info.HasValue)
                    result.Add(info.Value);
            }

            return result;
        }

        /// <summary>The command of the button of a worn item. False when there is no such button.</summary>
        public bool TryCreateActivation(string itemUid, int targetId, out RoguelikeHeroAction action)
        {
            action = default;
            foreach (RoguelikeActivationInfo info in GetActivations())
            {
                if (info.ItemUid != itemUid)
                    continue;

                switch (info.Kind)
                {
                    case RoguelikeActivationKind.Attack:
                        action = new RoguelikeHeroAction(RoguelikeHeroCommand.Attack, targetId, itemUid: itemUid);
                        return true;
                    case RoguelikeActivationKind.Skill:
                        action = new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, targetId, info.SkillId, itemUid);
                        return true;
                    default:
                        action = new RoguelikeHeroAction(RoguelikeHeroCommand.Guard, itemUid: itemUid);
                        return true;
                }
            }

            return false;
        }

        // Null when the skill of the item does not exist.
        private RoguelikeActivationInfo? CreateActivation(
            RoguelikeCharacterState character, RoguelikeCharacterStats stats, RoguelikeItemState item, RoguelikeItemDef definition, int targetId)
        {
            RoguelikeActivationKind kind = definition.Activation.Kind;
            switch (kind)
            {
                case RoguelikeActivationKind.Attack:
                    string ammo = definition.Weapon?.Ammo;
                    int? count = ammo == null
                        ? (int?)null
                        : character.CountItems(ammo);
                    RoguelikeBlockReason reason = stats.FindWeapon(item.Uid) == null
                        ? RoguelikeBlockReason.NoAmmo
                        : FindTargetReason(FindTargets(item.Uid), targetId);
                    return new RoguelikeActivationInfo(item.Uid, item.ItemId, kind, reason, count);
                case RoguelikeActivationKind.Skill:
                    RoguelikeSkillStats skill = stats.FindSkill(definition.Activation.Skill, item.Uid);
                    if (skill == null)
                        return null;

                    RoguelikeRaidState raid = FindRaid();
                    return new RoguelikeActivationInfo(
                        item.Uid,
                        item.ItemId,
                        kind,
                        FindReason(raid, skill, targetId),
                        skillId: skill.Definition.Id,
                        turnsLeft: raid.GetItemCooldown(item.Uid));
                default:
                    return new RoguelikeActivationInfo(item.Uid, item.ItemId, kind, RoguelikeBlockReason.None);
            }
        }

        /// <summary>It is a potion and it would do something now.</summary>
        public bool CanDrink(string itemUid)
        {
            return FindRaid() != null && _itemLogic.CanDrink(_stateManager.State, itemUid);
        }

        /// <summary>The item has unknown properties and there is a scroll that shows them.</summary>
        public bool CanIdentify(string itemUid, string sourceUid = null)
        {
            return FindRaid() != null && _itemLogic.CanIdentify(_stateManager.State, itemUid, sourceUid);
        }

        /// <summary>The chosen stack is a scroll of return.</summary>
        public bool CanReturn(string itemUid)
        {
            return FindRaid() != null && _itemLogic.CanReturn(_stateManager.State, itemUid);
        }

        /// <summary>The item is known to be cursed and there is holy water.</summary>
        public bool CanRemoveCurse(string itemUid, string sourceUid = null)
        {
            return FindRaid() != null && _itemLogic.CanRemoveCurse(_stateManager.State, itemUid, sourceUid);
        }

        /// <summary>See <see cref="RoguelikeEquipmentRules.IsHeld"/>.</summary>
        public bool IsHeld(string itemUid)
        {
            RoguelikeCharacterState character = FindCharacter();
            return character != null && _equipmentRules.IsHeld(character, itemUid);
        }

        /// <summary>See <see cref="RoguelikeEquipmentRules.IsBlockedByCurse"/>.</summary>
        public bool IsBlockedByCurse(string itemId)
        {
            RoguelikeCharacterState character = FindCharacter();
            return character != null && _equipmentRules.IsBlockedByCurse(character, itemId);
        }

        /// <summary>The item is worn and the backpack has a place for what it replaces.</summary>
        public bool CanEquip(string itemUid)
        {
            RoguelikeCharacterState character = FindCharacter();
            return character != null && !character.IsEquipped(itemUid) && _equipmentRules.FindSlots(character, itemUid) != null;
        }

        /// <summary>See <see cref="RoguelikeEquipmentRules.HasSlotsFor"/>.</summary>
        public bool HasSlotsFor(string itemId)
        {
            return _equipmentRules.HasSlotsFor(FindCharacter(), itemId);
        }

        /// <summary>See <see cref="RoguelikeEquipmentRules.IsFor"/>.</summary>
        public bool IsFor(string itemId)
        {
            return _equipmentRules.IsFor(FindCharacter(), itemId);
        }

        public bool CanTakeOff(string itemUid)
        {
            RoguelikeCharacterState character = FindCharacter();
            return character != null && _equipmentRules.CanTakeOff(character, itemUid);
        }

        /// <summary>Throws a stack from the backpack to the floor. It is free. False when it is worn or the level is full.</summary>
        public bool TryThrow(string itemUid)
        {
            return FindRaid() != null && _stateManager.ThrowItem(_itemLogic, itemUid);
        }

        /// <summary>The oldest choice for a new level. Null when there is none.</summary>
        public RoguelikeRewardState FindReward()
        {
            return FindCharacter()?.Rewards.FirstOrDefault();
        }

        /// <summary>A choice is ready and nobody hunts the hero in sight, so the player may think.</summary>
        public bool CanChooseReward()
        {
            return FindReward() != null && FindVisibleEnemies().All(enemy => enemy.Mood != RoguelikeEnemyMood.Chasing);
        }

        public bool TryChooseReward(string option)
        {
            return FindRaid() != null && _stateManager.ChooseReward(_rewardLogic, FindRaid().CharacterId, option);
        }

        /// <summary>Experience of the next level. Null at the last one or without a raid.</summary>
        public int? GetNextExperience()
        {
            RoguelikeCharacterState character = FindCharacter();
            return character == null ? null : _rewardLogic.GetNextExperience(character);
        }

        /// <summary>Enemies the hero can see by turning around. Empty without a raid.</summary>
        public List<RoguelikeEnemyState> FindVisibleEnemies()
        {
            RoguelikeRaidState raid = FindRaid();
            return raid == null ? new List<RoguelikeEnemyState>() : _turnLogic.FindVisibleEnemies(raid);
        }

        private RoguelikeRaidState FindRaid()
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            return raid?.Hero == null || raid.Level == null || raid.Enemies == null ? null : raid;
        }

        private RoguelikeHeroMove Resolve(RoguelikeRaidState raid, RoguelikeHeroAction action)
        {
            Vector2Int cell = raid.Hero.Cell.ToVector();
            RoguelikeDirection facing = raid.Hero.Facing;
            switch (action.Command)
            {
                case RoguelikeHeroCommand.Attack:
                    return new RoguelikeHeroMove(
                        FindTargetReason(FindTargets(action.ItemUid), action.TargetId) == RoguelikeBlockReason.None
                            ? RoguelikeHeroMoveKind.Attack
                            : RoguelikeHeroMoveKind.Blocked,
                        cell, facing, facing, action.TargetId, itemUid: action.ItemUid);
                case RoguelikeHeroCommand.UseSkill:
                    RoguelikeSkillStats skill = _turnLogic.GetHeroStats(_stateManager.State)?.FindSkill(action.SkillId, action.ItemUid);
                    bool canUse = skill != null && FindReason(raid, skill, action.TargetId) == RoguelikeBlockReason.None;
                    Vector2Int? newCell = canUse ? FindCellAfter(raid, skill) : null;
                    return new RoguelikeHeroMove(
                        canUse ? RoguelikeHeroMoveKind.UseSkill : RoguelikeHeroMoveKind.Blocked,
                        newCell ?? cell, facing, facing, action.TargetId, action.SkillId, action.ItemUid);
                case RoguelikeHeroCommand.Guard:
                    return ResolveItem(
                        RoguelikeHeroMoveKind.Guard,
                        GetActivations().Exists(info => info.ItemUid == action.ItemUid && info.Kind == RoguelikeActivationKind.Guard));
                case RoguelikeHeroCommand.UseItem:
                    return ResolveItem(RoguelikeHeroMoveKind.UseItem, CanDrink(action.ItemUid));
                case RoguelikeHeroCommand.Equip:
                    return ResolveItem(RoguelikeHeroMoveKind.Equip, CanEquip(action.ItemUid));
                case RoguelikeHeroCommand.TakeOff:
                    return ResolveItem(RoguelikeHeroMoveKind.TakeOff, CanTakeOff(action.ItemUid));
                case RoguelikeHeroCommand.Identify:
                    return ResolveItem(RoguelikeHeroMoveKind.Identify, CanIdentify(action.ItemUid, action.SourceUid));
                case RoguelikeHeroCommand.RemoveCurse:
                    return ResolveItem(RoguelikeHeroMoveKind.RemoveCurse, CanRemoveCurse(action.ItemUid, action.SourceUid));
                case RoguelikeHeroCommand.Return:
                    return ResolveItem(RoguelikeHeroMoveKind.Return, CanReturn(action.ItemUid));
                default:
                    RoguelikeHeroMove move = RoguelikeHeroRules.Resolve(_maps.Get(raid.Level).Level, raid, action.Command);
                    return move.Kind == RoguelikeHeroMoveKind.Step && !_turnLogic.CanHeroMove(raid)
                        ? new RoguelikeHeroMove(RoguelikeHeroMoveKind.Blocked, cell, facing, move.Way)
                        : move;
            }

            RoguelikeHeroMove ResolveItem(RoguelikeHeroMoveKind kind, bool isPossible)
            {
                return new RoguelikeHeroMove(
                    isPossible ? kind : RoguelikeHeroMoveKind.Blocked, cell, facing, facing, itemUid: action.ItemUid, sourceUid: action.SourceUid);
            }
        }

        // A living enemy that was chosen must not be replaced with another one.
        private RoguelikeBlockReason FindTargetReason(List<RoguelikeEnemyState> targets, int targetId)
        {
            if (targets.Count == 0)
                return RoguelikeBlockReason.NoTarget;

            bool isFar = !targets.Exists(enemy => enemy.Id == targetId) && FindRaid().Enemies.Exists(enemy => enemy.Id == targetId);
            return isFar ? RoguelikeBlockReason.TargetFar : RoguelikeBlockReason.None;
        }

        private RoguelikeBlockReason FindReason(RoguelikeRaidState raid, RoguelikeSkillStats skill, int targetId)
        {
            int turnsLeft = skill.ItemUid == null ? raid.GetCooldown(skill.Definition.Id) : raid.GetItemCooldown(skill.ItemUid);
            if (turnsLeft > 0)
                return RoguelikeBlockReason.Cooldown;

            if (!skill.HasAmmo)
                return RoguelikeBlockReason.NoAmmo;

            if (!skill.IsWeaponRight)
                return RoguelikeBlockReason.WrongWeapon;

            if (skill.Definition.Shape == RoguelikeSkillShape.Leap && !_turnLogic.CanHeroMove(raid))
                return RoguelikeBlockReason.CannotMove;

            if (skill.Definition.Shape == RoguelikeSkillShape.Leap)
                return FindLeapCell(raid, skill).HasValue ? RoguelikeBlockReason.None : RoguelikeBlockReason.NoWay;

            if (skill.Definition.Shape == RoguelikeSkillShape.Self)
                return IsHealUseless(raid, skill.Definition) ? RoguelikeBlockReason.Healthy : RoguelikeBlockReason.None;

            // Only a skill with a chosen target asks for the chosen enemy.
            return RoguelikeTargeting.HasChosenTarget(skill.Definition)
                ? FindTargetReason(RoguelikeTargeting.FindTargets(raid, _maps.Get(raid.Level), skill.Definition.Range), targetId)
                : FindTargetReason(RoguelikeTargeting.FindSkillTargets(raid, _maps.Get(raid.Level), skill.Definition, 0), 0);
        }

        // A skill that also gives a status is never useless.
        private bool IsHealUseless(RoguelikeRaidState raid, RoguelikeSkillDef skill)
        {
            return skill.SelfStatus == null
                && raid.Hero.Health >= skill.GetHealLimit(_turnLogic.GetHeroStats(_stateManager.State).MaxHealth);
        }

        // Where the skill moves the hero. Bound legs do not stop the attack of a skill with a jump back, only the jump.
        private Vector2Int? FindCellAfter(RoguelikeRaidState raid, RoguelikeSkillStats skill)
        {
            return skill.Definition.Retreat > 0 && _turnLogic.CanHeroMove(raid)
                ? RoguelikeTargeting.FindRetreatCell(raid, _maps.Get(raid.Level), skill.Definition.Retreat)
                : FindLeapCell(raid, skill);
        }

        private Vector2Int? FindLeapCell(RoguelikeRaidState raid, RoguelikeSkillStats skill)
        {
            return skill.Definition.Shape == RoguelikeSkillShape.Leap
                ? RoguelikeTargeting.FindLeapCell(raid, _maps.Get(raid.Level), skill.Definition.Range)
                : null;
        }

        private RoguelikeCharacterState FindCharacter()
        {
            return _stateManager.State?.FindCharacter(FindRaid()?.CharacterId);
        }

        private bool Is(RoguelikeHeroCommand command, RoguelikeHeroMoveKind kind)
        {
            RoguelikeRaidState raid = FindRaid();
            return raid != null && Resolve(raid, command).Kind == kind;
        }
    }
}
