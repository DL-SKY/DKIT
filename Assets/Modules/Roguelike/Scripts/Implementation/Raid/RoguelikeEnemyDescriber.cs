using System.Collections.Generic;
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

        /// <param name="hitPercent">Null when no weapon and no skill with one target reaches the enemy.</param>
        /// <param name="isHitUnsure">See <see cref="RoguelikeTarget.IsHitUnsure"/>.</param>
        public string Describe(RoguelikeEnemyState enemy, int? hitPercent, bool isHitUnsure = false)
        {
            RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
            List<string> lines = new List<string>
            {
                _localization.Get(RoguelikeTextKeys.ENEMY_LEVEL, definition.Level),
                _localization.Get(RoguelikeTextKeys.ENEMY_HEALTH, enemy.Health, definition.MaxHealth, definition.ArmorClass) + " " + GetMood(enemy.Mood),
                definition.AttackRange > 1
                    ? _localization.Get(RoguelikeTextKeys.ENEMY_DAMAGE_RANGE, definition.Damage, definition.AttackRange)
                    : _localization.Get(RoguelikeTextKeys.ENEMY_DAMAGE, definition.Damage),
            };
            if (definition.StrongDamage != null)
                lines.Add(_localization.Get(RoguelikeTextKeys.ENEMY_STRONG_DAMAGE, definition.StrongDamage));

            if (definition.ExtraActionEvery > 0)
                lines.Add(_localization.Get(RoguelikeTextKeys.ENEMY_DOUBLE_ACTION));

            lines.Add("\n" + (hitPercent.HasValue
                ? _localization.Get(isHitUnsure ? RoguelikeTextKeys.ENEMY_HIT_CHANCE_UNSURE : RoguelikeTextKeys.ENEMY_HIT_CHANCE, hitPercent)
                : _localization.Get(RoguelikeTextKeys.ENEMY_OUT_OF_REACH)));
            return string.Join("\n", lines);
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
