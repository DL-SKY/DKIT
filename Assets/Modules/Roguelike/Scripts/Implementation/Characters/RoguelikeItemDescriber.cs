using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Names and descriptions for windows.
    /// </summary>
    public sealed class RoguelikeItemDescriber
    {
        private readonly RoguelikeDefinitionsManager _definitions;

        public RoguelikeItemDescriber(RoguelikeDefinitionsManager definitions)
        {
            _definitions = definitions;
        }

        /// <summary>Null for an item without a definition.</summary>
        public RoguelikeItemDef Find(string itemId)
        {
            return itemId != null && _definitions.Items.TryGetValue(itemId, out RoguelikeItemDef item) ? item : null;
        }

        /// <summary>With the number of pieces when there are several.</summary>
        public string GetName(string itemId, int count = 1)
        {
            string name = Find(itemId)?.Name ?? itemId;
            return count > 1 ? $"{name} ×{count}" : name;
        }

        public string DescribeSkill(RoguelikeSkillStats skill)
        {
            RoguelikeSkillDef definition = skill.Definition;
            List<string> parts = new List<string> { definition.Description };
            if (definition.Shape == RoguelikeSkillShape.Leap)
                parts.Add($"До {definition.Range} клеток.");
            else
                parts.Add($"Урон {definition.Damage ?? "как у оружия"}.");

            if (definition.Shape == RoguelikeSkillShape.Target || definition.Shape == RoguelikeSkillShape.Line)
                parts.Add($"Дальность {definition.Range}.");

            parts.Add($"Перезарядка, ходов: {skill.Cooldown}.");
            return string.Join(" ", parts);
        }

        public string Describe(string itemId)
        {
            RoguelikeItemDef item = Find(itemId);
            if (item == null)
                return "Предмет из другой версии игры.";

            List<string> parts = new List<string>();
            RoguelikeWeaponDef weapon = item.Weapon;
            if (weapon != null)
            {
                parts.Add($"Урон {weapon.Damage}, бонус от: {string.Join(" или ", weapon.AttackStats.Select(GetStatName))}.");
                if (weapon.Range > 1)
                    parts.Add($"Дальность {weapon.Range}.");

                if (weapon.Ammo != null)
                    parts.Add($"Тратит: {GetName(weapon.Ammo)}.");
            }

            if (item.ArmorClass != 0)
                parts.Add($"Защита +{item.ArmorClass}.");

            if (item.Activation?.Kind == RoguelikeActivationKind.Guard)
                parts.Add($"Закрыться: ещё +{item.Activation.ArmorClass} к защите на ответный ход врагов.");

            if (item.SlotCount > 1)
                parts.Add("Занимает обе руки.");

            RoguelikePotionDef potion = item.Potion;
            if (potion?.Heal != null)
                parts.Add($"Лечит {potion.Heal}.");

            if (potion != null && potion.CooldownCut > 0)
                parts.Add(potion.CooldownCut >= 100 ? "Все умения сразу готовы." : $"Перезарядка умений короче на {potion.CooldownCut}%.");

            if (item.Type == RoguelikeItemType.Ammo)
                parts.Add($"До {item.StackSize} в одной ячейке.");

            return string.Join(" ", parts);
        }

        /// <summary>Empty when the thing can be used.</summary>
        public static string GetReason(RoguelikeBlockReason reason)
        {
            switch (reason)
            {
                case RoguelikeBlockReason.Cooldown:
                    return "Ещё перезаряжается.";
                case RoguelikeBlockReason.WrongWeapon:
                    return "Не подходит оружие в руках.";
                case RoguelikeBlockReason.NoAmmo:
                    return "Кончились стрелы.";
                case RoguelikeBlockReason.NoTarget:
                    return "Сейчас ни до кого не достать.";
                case RoguelikeBlockReason.TargetFar:
                    return "До выбранной цели не достать.";
                case RoguelikeBlockReason.NoWay:
                    return "Впереди нет свободного места.";
                case RoguelikeBlockReason.Useless:
                    return "Сейчас не поможет.";
                default:
                    return string.Empty;
            }
        }

        public static string GetStatName(RoguelikeStat stat)
        {
            switch (stat)
            {
                case RoguelikeStat.Strength:
                    return "Сила";
                case RoguelikeStat.Dexterity:
                    return "Ловкость";
                case RoguelikeStat.Magic:
                    return "Магия";
                case RoguelikeStat.Luck:
                    return "Удача";
                default:
                    return stat.ToString();
            }
        }

        public static string GetStatDescription(RoguelikeStat stat)
        {
            switch (stat)
            {
                case RoguelikeStat.Strength:
                    return "+1: чаще попадаешь мечом, +1 ячейка рюкзака";
                case RoguelikeStat.Dexterity:
                    return "+1: чаще попадаешь из лука, +1 к защите";
                case RoguelikeStat.Magic:
                    return "+1: чаще попадаешь посохом и заклинаниями";
                case RoguelikeStat.Luck:
                    return "+1: чаще критические удары и редкие находки";
                default:
                    return string.Empty;
            }
        }

        public static string GetSlotName(RoguelikeSlotDef slot)
        {
            if (slot.Type == RoguelikeSlotType.Body)
                return "Тело";

            if (slot.Type == RoguelikeSlotType.Belt)
                return "Пояс";

            return slot.Side == RoguelikeSlotSide.Left ? "Левая рука" : "Правая рука";
        }
    }
}
