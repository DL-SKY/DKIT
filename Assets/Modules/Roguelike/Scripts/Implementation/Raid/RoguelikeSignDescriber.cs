using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Icons of everything that is with a creature now. The numbers in the texts come from the definitions.
    /// </summary>
    public sealed class RoguelikeSignDescriber
    {
        public const string GUARD_ID = "Guard";
        public const string ASLEEP_ID = "Asleep";
        public const string STRIKE_ID = "Strike";
        public const string ASLEEP_SPRITE = "Statuses/Roguelike/Asleep";
        public const string ON_GUARD_SPRITE = "Statuses/Roguelike/OnGuard";
        public const string CHASING_SPRITE = "Statuses/Roguelike/Chasing";
        public const string STRIKE_SPRITE = "Statuses/Roguelike/Strike";
        public const string DOUBLE_ACTION_SPRITE = "Statuses/Roguelike/DoubleAction";
        public const string GUARD_SPRITE = "Statuses/Roguelike/Guard";
        public const string SKIP_SPRITE = "Statuses/Roguelike/Skip";

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeEnemyLogic _enemyLogic;

        public RoguelikeSignDescriber(RoguelikeDefinitionsManager definitions, RoguelikeEnemyLogic enemyLogic)
        {
            _definitions = definitions;
            _enemyLogic = enemyLogic;
        }

        /// <summary>The most urgent signs go first: there is little room over the head.</summary>
        public List<RoguelikeSign> GetEnemySigns(RoguelikeEnemyState enemy)
        {
            RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
            List<RoguelikeSign> signs = new List<RoguelikeSign>();
            if (enemy.StrikeCell.HasValue)
                signs.Add(new RoguelikeSign(
                    STRIKE_ID, "Замах", $"Следующим ходом ударит по отмеченной клетке. Урон {definition.StrongDamage}. Уйди с неё. Оглушение срывает замах.", STRIKE_SPRITE));

            // A strike is the whole turn.
            if (!enemy.StrikeCell.HasValue && _enemyLogic.IsExtraActionNext(enemy))
                signs.Add(new RoguelikeSign("DoubleAction", "Двойное действие", "В следующий ход действует дважды.", DOUBLE_ACTION_SPRITE));

            signs.AddRange(GetStatusSigns(enemy));
            switch (enemy.Mood)
            {
                case RoguelikeEnemyMood.Asleep:
                    signs.Add(new RoguelikeSign(ASLEEP_ID, "Спит", "Не двигается и не бьёт. Может проснуться, если ты рядом, и просыпается от удара.", ASLEEP_SPRITE));
                    break;
                case RoguelikeEnemyMood.OnGuard:
                    signs.Add(new RoguelikeSign("OnGuard", "Не заметил", "Не спит, но сейчас тебя не видит.", ON_GUARD_SPRITE, isOverHead: false));
                    break;
                case RoguelikeEnemyMood.Chasing:
                    signs.Add(new RoguelikeSign("Chasing", "Заметил", "Нападает. Если потерял тебя из виду — ищет.", CHASING_SPRITE, isOverHead: false));
                    break;
            }

            return signs;
        }

        public List<RoguelikeSign> GetStatusSigns(RoguelikeCreatureState creature)
        {
            List<RoguelikeSign> signs = new List<RoguelikeSign>();
            foreach (RoguelikeStatusState status in creature.Statuses)
            {
                if (status.StatusId != null && _definitions.Statuses.TryGetValue(status.StatusId, out RoguelikeStatusDef definition))
                    signs.Add(new RoguelikeSign(definition.Id, GetTitle(definition), Describe(definition, status.TurnsLeft), definition.Sprite, status.TurnsLeft));
            }

            return signs;
        }

        /// <summary>The shield is up till the end of the turn, the state does not keep it.</summary>
        public static RoguelikeSign GetGuardSign(int armorClass)
        {
            return new RoguelikeSign(GUARD_ID, "Защита щитом", $"Защита +{armorClass} на ответный ход врагов.", GUARD_SPRITE);
        }

        private string Describe(RoguelikeStatusDef definition, int turnsLeft)
        {
            List<string> parts = new List<string> { definition.Description };
            if (definition.Damage != null)
                parts.Add($"Урон за ход: {definition.Damage}.");

            if (definition.ArmorClass != 0)
                parts.Add($"Защита {definition.ArmorClass:+0;-0}.");

            if (definition.NextStatus != null && _definitions.Statuses.TryGetValue(definition.NextStatus, out RoguelikeStatusDef next))
                parts.Add($"Потом: {next.Name}, ходов: {next.Turns}.");

            return $"{string.Join(" ", parts)}\n\n{(definition.SkipsAction ? "Осталось пропустить действий" : "Осталось ходов")}: {turnsLeft}.";
        }

        // In the definition the name continues a phrase, so it begins with a small letter.
        private static string GetTitle(RoguelikeStatusDef definition)
        {
            return char.ToUpper(definition.Name[0]) + definition.Name.Substring(1);
        }
    }
}
