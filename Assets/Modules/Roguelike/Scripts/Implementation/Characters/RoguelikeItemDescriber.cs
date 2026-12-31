using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Names and descriptions for windows.
    /// </summary>
    public sealed class RoguelikeItemDescriber
    {
        private const string STRENGTH_SPRITE = "Items/Roguelike/GreatSword";
        private const string DEXTERITY_SPRITE = "Items/Roguelike/LongBow";
        private const string MAGIC_SPRITE = "Items/Roguelike/BattleStaff";
        private const string LUCK_SPRITE = "Perks/Roguelike/Fortune";

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeLocalization _localization;

        public RoguelikeItemDescriber(RoguelikeDefinitionsManager definitions, RoguelikeLocalization localization)
        {
            _definitions = definitions;
            _localization = localization;
        }

        /// <summary>Null for an item without a definition.</summary>
        public RoguelikeItemDef Find(string itemId)
        {
            return itemId != null && _definitions.Items.TryGetValue(itemId, out RoguelikeItemDef item) ? item : null;
        }

        /// <summary>With the number of pieces when there are several.</summary>
        public string GetName(string itemId, int count = 1)
        {
            RoguelikeItemDef item = Find(itemId);
            string name = item == null ? itemId : _localization.Get(item.Name);
            return count > 1 ? $"{name} ×{count}" : name;
        }

        public string GetClassName(string classId)
        {
            return classId != null && _definitions.Classes.TryGetValue(classId, out RoguelikeClassDef definition)
                ? _localization.Get(definition.Name)
                : classId;
        }

        public string GetRaceName(string raceId)
        {
            return raceId != null && _definitions.Races.TryGetValue(raceId, out RoguelikeRaceDef definition)
                ? _localization.Get(definition.Name)
                : raceId;
        }

        /// <summary>The four stats in one line.</summary>
        public string DescribeStats(RoguelikeStatsDef stats)
        {
            return _localization.Get(RoguelikeTextKeys.COMMON_STATS, stats.Strength, stats.Dexterity, stats.Magic, stats.Luck);
        }

        /// <param name="cooldown">It depends on who uses the skill, a character or an item.</param>
        public string DescribeSkill(RoguelikeSkillDef definition, int cooldown)
        {
            List<string> parts = new List<string> { _localization.Get(definition.Description) };
            if (definition.Shape == RoguelikeSkillShape.Leap)
                parts.Add(_localization.Get(RoguelikeTextKeys.SKILL_LEAP_RANGE, definition.Range));
            else if (definition.Shape != RoguelikeSkillShape.Self)
                parts.Add(definition.Damage == null
                    ? _localization.Get(RoguelikeTextKeys.SKILL_WEAPON_DAMAGE)
                    : _localization.Get(RoguelikeTextKeys.SKILL_DAMAGE, definition.Damage));

            if (RoguelikeTargeting.HasChosenTarget(definition) || definition.Shape == RoguelikeSkillShape.Line)
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_RANGE, definition.Range));

            if (definition.AmmoPerShot > 0)
                parts.Add(_localization.Get(RoguelikeTextKeys.SKILL_AMMO, definition.AmmoPerShot));

            if (definition.Heal != null)
                parts.Add(definition.HealLimit == 100
                    ? _localization.Get(RoguelikeTextKeys.SKILL_HEAL_FULL, definition.Heal)
                    : _localization.Get(RoguelikeTextKeys.SKILL_HEAL, definition.Heal, definition.HealLimit));

            if (definition.Status != null && _definitions.Statuses.TryGetValue(definition.Status, out RoguelikeStatusDef status))
            {
                parts.Add(_localization.Get(
                    status.SkipsAction ? RoguelikeTextKeys.SKILL_ENEMY_STATUS_SKIP : RoguelikeTextKeys.SKILL_ENEMY_STATUS,
                    _localization.Get(status.Name),
                    status.Turns));
                if (status.NextStatus != null && _definitions.Statuses.TryGetValue(status.NextStatus, out RoguelikeStatusDef next))
                    parts.Add(_localization.Get(RoguelikeTextKeys.STATUS_NEXT, _localization.Get(next.Name), next.Turns));
            }

            if (definition.SelfStatus != null)
                parts.Add(DescribeStatus(definition.SelfStatus));

            parts.Add(_localization.Get(RoguelikeTextKeys.SKILL_COOLDOWN, cooldown));
            return string.Join(" ", parts);
        }

        public string Describe(string itemId)
        {
            RoguelikeItemDef item = Find(itemId);
            if (item == null)
                return _localization.Get(RoguelikeTextKeys.ITEM_UNKNOWN);

            List<string> parts = new List<string>();
            RoguelikeWeaponDef weapon = item.Weapon;
            if (weapon != null)
            {
                string stats = weapon.AttackStats
                    .Select(GetStatName)
                    .DefaultIfEmpty(string.Empty)
                    .Aggregate((first, next) => _localization.Get(RoguelikeTextKeys.COMMON_OR, first, next));
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_WEAPON_DAMAGE, weapon.Damage, stats));
                if (weapon.Range > 1)
                    parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_RANGE, weapon.Range));

                if (weapon.Ammo != null)
                    parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_AMMO, GetName(weapon.Ammo), weapon.AmmoPerShot));
            }

            if (item.ArmorClass != 0)
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_ARMOR, item.ArmorClass));

            if (item.Activation?.Kind == RoguelikeActivationKind.Guard)
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_GUARD, item.Activation.ArmorClass));

            if (item.Activation?.Kind == RoguelikeActivationKind.Skill
                && _definitions.Skills.TryGetValue(item.Activation.Skill ?? string.Empty, out RoguelikeSkillDef skill))
            {
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_SKILL, _localization.Get(skill.Name)));
                parts.Add(DescribeSkill(skill, item.Activation.Cooldown));
            }

            if (item.SlotCount > 1)
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_TWO_HANDS));

            RoguelikePotionDef potion = item.Potion;
            if (potion?.Heal != null)
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_HEAL, potion.Heal));

            if (potion != null && potion.CooldownCut > 0)
                parts.Add(potion.CooldownCut >= 100
                    ? _localization.Get(RoguelikeTextKeys.ITEM_COOLDOWN_FULL)
                    : _localization.Get(RoguelikeTextKeys.ITEM_COOLDOWN_CUT, potion.CooldownCut));

            if (potion?.Status != null)
                parts.Add(DescribeStatus(potion.Status));

            if (item.Type == RoguelikeItemType.Ammo)
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_STACK, item.StackSize));

            if (item.Classes?.Count > 0)
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_CLASSES, string.Join(", ", item.Classes.Select(GetClassName))));

            if (item.Races?.Count > 0)
                parts.Add(_localization.Get(RoguelikeTextKeys.ITEM_RACES, string.Join(", ", item.Races.Select(GetRaceName))));

            return string.Join(" ", parts);
        }

        // What the hero gets from a skill or a potion. Empty for a status without a definition.
        private string DescribeStatus(string statusId)
        {
            if (!_definitions.Statuses.TryGetValue(statusId, out RoguelikeStatusDef status))
                return string.Empty;

            List<string> parts = new List<string> { _localization.Get(RoguelikeTextKeys.SKILL_SELF_STATUS, _localization.Get(status.Name), status.Turns) };
            if (status.AttackBonus != 0)
                parts.Add(_localization.Get(RoguelikeTextKeys.STATUS_ATTACK, status.AttackBonus.ToString("+0;-0")));

            if (status.ArmorClass != 0)
                parts.Add(_localization.Get(RoguelikeTextKeys.STATUS_ARMOR, status.ArmorClass.ToString("+0;-0")));

            return string.Join(" ", parts);
        }

        /// <summary>Key of the text why a thing cannot be put on.</summary>
        public static string GetRefusalKey(bool isFor, bool hasSlots)
        {
            if (!isFor)
                return RoguelikeTextKeys.COMMON_NOT_FOR_YOU;

            return hasSlots ? RoguelikeTextKeys.COMMON_BACKPACK_FULL : RoguelikeTextKeys.COMMON_NO_SLOT;
        }

        /// <summary>Empty when the thing can be used.</summary>
        /// <param name="turnsLeft">Turns till it is ready.</param>
        public string GetReason(RoguelikeBlockReason reason, int turnsLeft)
        {
            switch (reason)
            {
                case RoguelikeBlockReason.Cooldown:
                    return _localization.Get(RoguelikeTextKeys.SKILL_TURNS_LEFT, turnsLeft);
                case RoguelikeBlockReason.WrongWeapon:
                    return _localization.Get(RoguelikeTextKeys.BLOCK_WRONG_WEAPON);
                case RoguelikeBlockReason.NoAmmo:
                    return _localization.Get(RoguelikeTextKeys.BLOCK_NO_AMMO);
                case RoguelikeBlockReason.NoTarget:
                    return _localization.Get(RoguelikeTextKeys.BLOCK_NO_TARGET);
                case RoguelikeBlockReason.TargetFar:
                    return _localization.Get(RoguelikeTextKeys.BLOCK_TARGET_FAR);
                case RoguelikeBlockReason.NoWay:
                    return _localization.Get(RoguelikeTextKeys.BLOCK_NO_WAY);
                case RoguelikeBlockReason.CannotMove:
                    return _localization.Get(RoguelikeTextKeys.BLOCK_CANNOT_MOVE);
                case RoguelikeBlockReason.Healthy:
                    return _localization.Get(RoguelikeTextKeys.BLOCK_HEALTHY);
                default:
                    return string.Empty;
            }
        }

        public string GetStatName(RoguelikeStat stat)
        {
            switch (stat)
            {
                case RoguelikeStat.Strength:
                    return _localization.Get(RoguelikeTextKeys.STAT_STRENGTH);
                case RoguelikeStat.Dexterity:
                    return _localization.Get(RoguelikeTextKeys.STAT_DEXTERITY);
                case RoguelikeStat.Magic:
                    return _localization.Get(RoguelikeTextKeys.STAT_MAGIC);
                case RoguelikeStat.Luck:
                    return _localization.Get(RoguelikeTextKeys.STAT_LUCK);
                default:
                    return stat.ToString();
            }
        }

        public string GetStatDescription(RoguelikeStat stat)
        {
            switch (stat)
            {
                case RoguelikeStat.Strength:
                    return _localization.Get(RoguelikeTextKeys.STAT_STRENGTH_TEXT);
                case RoguelikeStat.Dexterity:
                    return _localization.Get(RoguelikeTextKeys.STAT_DEXTERITY_TEXT);
                case RoguelikeStat.Magic:
                    return _localization.Get(RoguelikeTextKeys.STAT_MAGIC_TEXT);
                case RoguelikeStat.Luck:
                    return _localization.Get(RoguelikeTextKeys.STAT_LUCK_TEXT);
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Path of the picture in Resources: the weapon that the stat helps to hit with. Null for an unknown stat.
        /// </summary>
        public string GetStatSprite(RoguelikeStat stat)
        {
            switch (stat)
            {
                case RoguelikeStat.Strength:
                    return STRENGTH_SPRITE;
                case RoguelikeStat.Dexterity:
                    return DEXTERITY_SPRITE;
                case RoguelikeStat.Magic:
                    return MAGIC_SPRITE;
                case RoguelikeStat.Luck:
                    return LUCK_SPRITE;
                default:
                    return null;
            }
        }

        public string GetSlotName(RoguelikeSlotDef slot)
        {
            if (slot.Type == RoguelikeSlotType.Body)
                return _localization.Get(RoguelikeTextKeys.SLOT_BODY);

            return _localization.Get(slot.Side == RoguelikeSlotSide.Left ? RoguelikeTextKeys.SLOT_LEFT_HAND : RoguelikeTextKeys.SLOT_RIGHT_HAND);
        }
    }
}
