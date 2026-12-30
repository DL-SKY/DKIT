using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Text about an enemy for the player.
    /// </summary>
    public sealed class RoguelikeEnemyDescriber
    {
        private readonly RoguelikeDefinitionsManager _definitions;

        public RoguelikeEnemyDescriber(RoguelikeDefinitionsManager definitions)
        {
            _definitions = definitions;
        }

        /// <param name="hitPercent">Null when no weapon and no skill with one target reaches the enemy.</param>
        public string Describe(RoguelikeEnemyState enemy, int? hitPercent)
        {
            RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
            List<string> lines = new List<string>
            {
                $"Здоровье {enemy.Health}/{definition.MaxHealth}. Защита {definition.ArmorClass}. {GetMood(enemy.Mood)}",
                definition.AttackRange > 1 ? $"Урон {definition.Damage}, дальность {definition.AttackRange}." : $"Урон {definition.Damage}.",
            };
            if (definition.StrongDamage != null)
                lines.Add($"Сильный удар после замаха: {definition.StrongDamage}. Отойди с отмеченной клетки.");

            if (definition.ExtraActionEvery > 0)
                lines.Add("В погоне иногда действует дважды за ход.");

            List<string> statuses = new List<string>();
            foreach (RoguelikeStatusState status in enemy.Statuses)
            {
                if (_definitions.Statuses.TryGetValue(status.StatusId, out RoguelikeStatusDef statusDefinition))
                    statuses.Add($"<color={statusDefinition.Color}>{statusDefinition.Name} {status.TurnsLeft}</color>");
            }

            if (statuses.Count > 0)
                lines.Add(string.Join(", ", statuses));

            lines.Add(hitPercent.HasValue ? $"\nШанс попасть: {hitPercent}%." : "\nПрицельно сейчас не достать.");
            return string.Join("\n", lines);
        }

        private static string GetMood(RoguelikeEnemyMood mood)
        {
            switch (mood)
            {
                case RoguelikeEnemyMood.Asleep:
                    return "Спит.";
                case RoguelikeEnemyMood.OnGuard:
                    return "Тебя не заметил.";
                default:
                    return "Охотится на тебя.";
            }
        }
    }
}
