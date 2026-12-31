using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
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
        public const string RAGE_SPRITE = "Statuses/Roguelike/Rage";
        public const string GUARD_SPRITE = "Statuses/Roguelike/Guard";
        public const string SKIP_SPRITE = "Statuses/Roguelike/Skip";

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeEnemyLogic _enemyLogic;
        private readonly RoguelikeLocalization _localization;

        public RoguelikeSignDescriber(RoguelikeDefinitionsManager definitions, RoguelikeEnemyLogic enemyLogic, RoguelikeLocalization localization)
        {
            _definitions = definitions;
            _enemyLogic = enemyLogic;
            _localization = localization;
        }

        /// <summary>The most urgent signs go first: there is little room over the head.</summary>
        public List<RoguelikeSign> GetEnemySigns(RoguelikeEnemyState enemy)
        {
            RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
            List<RoguelikeSign> signs = new List<RoguelikeSign>();
            if (enemy.StrikeCell.HasValue)
                signs.Add(new RoguelikeSign(
                    STRIKE_ID,
                    _localization.Get(RoguelikeTextKeys.SIGN_STRIKE),
                    _localization.Get(RoguelikeTextKeys.SIGN_STRIKE_TEXT, definition.StrongDamage),
                    STRIKE_SPRITE));

            // A strike is the whole turn.
            if (!enemy.StrikeCell.HasValue && _enemyLogic.ActsTwiceNext(enemy))
                signs.Add(new RoguelikeSign(
                    "DoubleAction",
                    _localization.Get(RoguelikeTextKeys.SIGN_DOUBLE_ACTION),
                    _localization.Get(RoguelikeTextKeys.SIGN_DOUBLE_ACTION_TEXT),
                    DOUBLE_ACTION_SPRITE));

            if (RoguelikeEnemyFightLogic.IsEnraged(enemy, definition))
                signs.Add(new RoguelikeSign(
                    "Rage",
                    _localization.Get(RoguelikeTextKeys.SIGN_RAGE),
                    _localization.Get(RoguelikeTextKeys.SIGN_RAGE_TEXT, definition.RageDamage),
                    RAGE_SPRITE));

            signs.AddRange(GetStatusSigns(enemy));
            switch (enemy.Mood)
            {
                case RoguelikeEnemyMood.Asleep:
                    signs.Add(new RoguelikeSign(
                        ASLEEP_ID,
                        _localization.Get(RoguelikeTextKeys.SIGN_ASLEEP),
                        _localization.Get(RoguelikeTextKeys.SIGN_ASLEEP_TEXT),
                        ASLEEP_SPRITE));
                    break;
                case RoguelikeEnemyMood.OnGuard:
                    signs.Add(new RoguelikeSign(
                        "OnGuard",
                        _localization.Get(RoguelikeTextKeys.SIGN_ON_GUARD),
                        _localization.Get(RoguelikeTextKeys.SIGN_ON_GUARD_TEXT),
                        ON_GUARD_SPRITE,
                        isOverHead: false));
                    break;
                case RoguelikeEnemyMood.Chasing:
                    signs.Add(new RoguelikeSign(
                        "Chasing",
                        _localization.Get(RoguelikeTextKeys.SIGN_CHASING),
                        _localization.Get(RoguelikeTextKeys.SIGN_CHASING_TEXT),
                        CHASING_SPRITE,
                        isOverHead: false));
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
        public RoguelikeSign GetGuardSign(int armorClass)
        {
            return new RoguelikeSign(GUARD_ID, _localization.Get(RoguelikeTextKeys.SIGN_GUARD), _localization.Get(RoguelikeTextKeys.SIGN_GUARD_TEXT, armorClass), GUARD_SPRITE);
        }

        private string Describe(RoguelikeStatusDef definition, int turnsLeft)
        {
            List<string> parts = new List<string> { _localization.Get(definition.Description) };
            if (definition.Damage != null)
                parts.Add(_localization.Get(RoguelikeTextKeys.STATUS_DAMAGE, definition.Damage));

            if (definition.ArmorClass != 0)
                parts.Add(_localization.Get(RoguelikeTextKeys.STATUS_ARMOR, definition.ArmorClass.ToString("+0;-0")));

            if (definition.AttackBonus != 0)
                parts.Add(_localization.Get(RoguelikeTextKeys.STATUS_ATTACK, definition.AttackBonus.ToString("+0;-0")));

            if (definition.NextStatus != null && _definitions.Statuses.TryGetValue(definition.NextStatus, out RoguelikeStatusDef next))
                parts.Add(_localization.Get(RoguelikeTextKeys.STATUS_NEXT, _localization.Get(next.Name), next.Turns));

            string left = _localization.Get(definition.SkipsAction ? RoguelikeTextKeys.STATUS_ACTIONS_LEFT : RoguelikeTextKeys.STATUS_TURNS_LEFT, turnsLeft);
            return $"{string.Join(" ", parts)}\n\n{left}";
        }

        // The name continues a phrase in messages, so in the tables it begins with a small letter.
        private string GetTitle(RoguelikeStatusDef definition)
        {
            string name = _localization.Get(definition.Name);
            return name.Length == 0 ? name : char.ToUpper(name[0]) + name.Substring(1);
        }
    }
}
