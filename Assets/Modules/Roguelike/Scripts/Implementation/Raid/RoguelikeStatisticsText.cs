using System.Collections.Generic;
using System.Linq;
using System.Text;
using Modules.Roguelike.Scripts.Implementation.State;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// The playtest numbers as text: totals for people and every raid as JSON.
    /// </summary>
    public static class RoguelikeStatisticsText
    {
        public static string CreateFull(RoguelikeProfile profile)
        {
            string text = CreateSummary(profile.Reports) + "\n" + JsonConvert.SerializeObject(profile.Reports);
            RoguelikeRaidState raid = profile.Raid;
            // A raid the player has given up says the most.
            return raid == null
                ? text
                : text + $"\nНезаконченная вылазка: {profile.FindCharacter(raid.CharacterId)?.ClassId}, уровень {raid.Depth}, ход {raid.TurnCount}.\n"
                    + JsonConvert.SerializeObject(raid.Statistics);
        }

        public static string CreateSummary(IReadOnlyList<RoguelikeRaidReport> all)
        {
            List<RoguelikeRaidReport> reports = all.Where(report => !report.IsBroken).ToList();
            if (reports.Count == 0)
                return "Законченных вылазок нет.";

            List<RoguelikeRaidReport> deaths = reports.Where(report => !report.IsHome).ToList();
            List<long> pauses = deaths
                .Where(report => report.NextRaidMs.HasValue)
                .Select(report => report.NextRaidMs.Value)
                .OrderBy(milliseconds => milliseconds)
                .ToList();
            StringBuilder text = new StringBuilder();
            text.AppendLine($"Вылазок: {reports.Count}, выходов домой: {reports.Count - deaths.Count}, гибелей: {deaths.Count}.");
            if (deaths.Count > 0)
            {
                text.Append($"Новая вылазка после гибели: {pauses.Count} из {deaths.Count}");
                text.AppendLine(pauses.Count > 0 ? $", обычно через {pauses[pauses.Count / 2] / 1000.0:0} с." : ".");
                text.AppendLine("Кто убил: " + Count(deaths.Select(report => report.KilledBy)) + ".");
            }

            if (all.Count > reports.Count)
                text.AppendLine($"Не открылись после загрузки: {all.Count - reports.Count}, в остальные числа не входят.");

            int turns = reports.Sum(report => report.TurnCount);
            text.AppendLine($"Средняя глубина: {reports.Average(report => report.Depth):0.0}, "
                + $"ходов: {reports.Average(report => report.TurnCount):0}, минут: {reports.Average(report => report.Statistics.PlayMs) / 60000:0.0}.");
            text.AppendLine($"Ожидание: {GetPercent(reports.Sum(report => report.Statistics.WaitTurnCount), turns)}% ходов. "
                + $"Бои у входа: {GetPercent(reports.Sum(report => report.Statistics.EntranceFightTurnCount), reports.Sum(report => report.Statistics.FightTurnCount))}% ходов боя.");
            text.AppendLine("Классы: " + Count(reports.Select(report => report.ClassId)) + ".");
            string skills = string.Join(", ", reports
                .SelectMany(report => report.Statistics.Skills)
                .GroupBy(pair => pair.Key)
                .Select(group => $"{group.Key} {group.Sum(pair => pair.Value)}"));
            if (skills.Length > 0)
                text.AppendLine($"Умения: {skills}.");

            List<RoguelikeRaidChoice> choices = reports.SelectMany(report => report.Statistics.Choices).ToList();
            AppendChoices(text, "Дальше", choices.FindAll(choice => !choice.IsHome));
            AppendChoices(text, "Домой раньше конца", choices.FindAll(choice => choice.IsHome && !choice.IsLastLevel));
            AppendChoices(text, "Прошли всё", choices.FindAll(choice => choice.IsLastLevel));
            return text.ToString();
        }

        private static void AppendChoices(StringBuilder text, string title, List<RoguelikeRaidChoice> choices)
        {
            if (choices.Count > 0)
                text.AppendLine($"{title}: {choices.Count} раз, здоровье {choices.Average(choice => GetPercent(choice.Health, choice.MaxHealth)):0}%, "
                    + $"зелий лечения {choices.Average(choice => choice.HealingPotions):0.0}, "
                    + $"перезарядки {choices.Average(choice => choice.CooldownPotions):0.0}.");
        }

        private static int GetPercent(int part, int whole)
        {
            return whole > 0 ? part * 100 / whole : 0;
        }

        private static string Count(IEnumerable<string> ids)
        {
            return string.Join(", ", ids.GroupBy(id => id ?? "?").OrderByDescending(group => group.Count()).Select(group => $"{group.Key} {group.Count()}"));
        }
    }
}
