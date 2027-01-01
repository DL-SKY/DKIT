using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Text about an enemy for the player.
    /// </summary>
    public sealed class RoguelikeEnemyDescriber
    {
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeLocalization _localization;

        public RoguelikeEnemyDescriber(RoguelikeDefinitionsManager definitions, RoguelikeLocalization localization)
        {
            _definitions = definitions;
            _localization = localization;
        }

        /// <summary>Stats of the enemy definition, without mood, live health or the chance to hit.</summary>
        public string DescribeDefinition(RoguelikeEnemyDef definition)
        {
            return Describe(
                new RoguelikeEnemyState
                {
                    EnemyId = definition.Id,
                    Health = definition.MaxHealth,
                },
                null,
                false,
                false,
                false);
        }

        /// <param name="hitPercent">Null when no weapon and no skill with one target reaches the enemy.</param>
        /// <param name="isHitUnsure">See <see cref="RoguelikeTarget.IsHitUnsure"/>.</param>
        public string Describe(RoguelikeEnemyState enemy, int? hitPercent, bool isHitUnsure = false)
        {
            return Describe(enemy, hitPercent, isHitUnsure, true, true);
        }

        private string Describe(RoguelikeEnemyState enemy, int? hitPercent, bool isHitUnsure, bool showReach, bool showMood)
        {
            RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
            List<string> lines = new List<string>
            {
                _localization.Get(RoguelikeTextKeys.ENEMY_LEVEL, definition.Level),
                _localization.Get(RoguelikeTextKeys.ENEMY_HEALTH, enemy.Health, definition.MaxHealth, definition.ArmorClass)
                    + (showMood ? " " + GetMood(enemy.Mood) : string.Empty),
                definition.AttackRange > 1
                    ? _localization.Get(RoguelikeTextKeys.ENEMY_DAMAGE_RANGE, definition.Damage, definition.AttackRange)
                    : _localization.Get(RoguelikeTextKeys.ENEMY_DAMAGE, definition.Damage),
            };
            if (FindStatus(definition.HitStatus) is RoguelikeStatusDef hitStatus)
                lines.Add(_localization.Get(RoguelikeTextKeys.ENEMY_HIT_STATUS, _localization.Get(hitStatus.Name), definition.HitStatusChance));

            if (definition.StrongDamage != null)
                lines.Add(_localization.Get(RoguelikeTextKeys.ENEMY_STRONG_DAMAGE, definition.StrongDamage));

            if (FindStatus(definition.StrongStatus) is RoguelikeStatusDef strongStatus)
                lines.Add(_localization.Get(RoguelikeTextKeys.ENEMY_STRONG_STATUS, _localization.Get(strongStatus.Name)));

            if (definition.RageDamage != null)
                lines.Add(_localization.Get(RoguelikeTextKeys.ENEMY_RAGE, definition.RageHealth, definition.RageDamage));

            if (definition.HealPerTurn > 0)
                lines.Add(DescribeHealing(definition));

            if (definition.AsleepDamage > 0)
                lines.Add(_localization.Get(RoguelikeTextKeys.ENEMY_ASLEEP_DAMAGE, definition.AsleepDamage));

            if (definition.ExtraActionEvery > 0)
                lines.Add(_localization.Get(RoguelikeTextKeys.ENEMY_DOUBLE_ACTION));

            if (showReach)
            {
                lines.Add("\n" + (hitPercent.HasValue
                    ? _localization.Get(isHitUnsure ? RoguelikeTextKeys.ENEMY_HIT_CHANCE_UNSURE : RoguelikeTextKeys.ENEMY_HIT_CHANCE, hitPercent)
                    : _localization.Get(RoguelikeTextKeys.ENEMY_OUT_OF_REACH)));
            }

            return string.Join("\n", lines);
        }

        private string DescribeHealing(RoguelikeEnemyDef definition)
        {
            string text = _localization.Get(RoguelikeTextKeys.ENEMY_HEAL, definition.HealPerTurn);
            List<string> names = (definition.HealStoppedBy ?? new List<string>())
                .Select(FindStatus)
                .Where(status => status != null)
                .Select(status => _localization.Get(status.Name))
                .ToList();
            return names.Count == 0 ? text : text + " " + _localization.Get(RoguelikeTextKeys.ENEMY_HEAL_STOP, string.Join(", ", names));
        }

        private RoguelikeStatusDef FindStatus(string statusId)
        {
            return statusId != null && _definitions.Statuses.TryGetValue(statusId, out RoguelikeStatusDef status) ? status : null;
        }

        private string GetMood(RoguelikeEnemyMood mood)
        {
            switch (mood)
            {
                case RoguelikeEnemyMood.Asleep:
                    return _localization.Get(RoguelikeTextKeys.ENEMY_ASLEEP);
                case RoguelikeEnemyMood.OnGuard:
                    return _localization.Get(RoguelikeTextKeys.ENEMY_ON_GUARD);
                default:
                    return _localization.Get(RoguelikeTextKeys.ENEMY_CHASING);
            }
        }
    }
}
