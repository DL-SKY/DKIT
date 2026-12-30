using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Collects the screen of a dead hero from the report of the raid and the character that has just left the profile.
    /// </summary>
    public static class RoguelikeDeathDescriber
    {
        public static RoguelikeDeathInfo Create(
            RoguelikeCharacterState character,
            RoguelikeRaidReport report,
            RoguelikeDefinitionsManager definitions,
            RoguelikeItemDescriber describer)
        {
            string className = definitions.Classes.TryGetValue(report.ClassId ?? string.Empty, out RoguelikeClassDef heroClass)
                ? heroClass.Name
                : report.ClassId;
            string hero = $"{className} {report.CharacterLevel} уровня";
            RoguelikeDeathInfo info = new RoguelikeDeathInfo
            {
                Hero = string.IsNullOrEmpty(character?.Name) ? hero : $"{character.Name}, {hero}",
                KillerCaption = "Убийца",
                KillerName = "Неизвестен",
                Items = character == null
                    ? new RoguelikeItemInfo[0]
                    : character.Items
                        .OrderBy(item => character.IsEquipped(item.Uid) ? 0 : 1)
                        .Select(item => new RoguelikeItemInfo(item.Uid, describer.Find(item.ItemId)?.Sprite, item.Count))
                        .ToArray(),
                Gold = report.Gold,
                Depth = report.Depth,
                TurnCount = report.TurnCount,
                KillCount = report.Statistics.KillCount,
            };

            string killer = report.KilledBy ?? string.Empty;
            if (definitions.Enemies.TryGetValue(killer, out RoguelikeEnemyDef enemy))
            {
                info.KillerName = enemy.Name;
                info.KillerSprite = enemy.Sprite;
            }
            else if (definitions.Statuses.TryGetValue(killer, out RoguelikeStatusDef status))
            {
                info.KillerCaption = "Погиб от состояния";
                info.KillerName = status.Name;
                info.KillerSprite = status.Sprite;
            }

            return info;
        }
    }
}
