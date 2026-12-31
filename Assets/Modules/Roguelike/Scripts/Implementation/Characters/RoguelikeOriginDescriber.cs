using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Explains races and classes: what they give at once and what they may give later.
    /// </summary>
    public sealed class RoguelikeOriginDescriber
    {
        // The definition lists levels after the first one.
        private const int FIRST_LISTED_LEVEL = 2;

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeLocalization _localization;

        public RoguelikeOriginDescriber(RoguelikeDefinitionsManager definitions, RoguelikeItemDescriber describer, RoguelikeLocalization localization)
        {
            _definitions = definitions;
            _describer = describer;
            _localization = localization;
        }

        public bool HasRace(string raceId)
        {
            return raceId != null && _definitions.Races.ContainsKey(raceId);
        }

        public bool HasClass(string classId)
        {
            return classId != null && _definitions.Classes.ContainsKey(classId);
        }

        /// <summary>Null for a race without a definition.</summary>
        public RoguelikeOriginInfo DescribeRace(string raceId)
        {
            if (!HasRace(raceId))
                return null;

            RoguelikeRaceDef race = _definitions.Races[raceId];
            List<RoguelikePerkDef> perks = Find(_definitions.Perks, race.Perks);
            List<RoguelikeSkillDef> skills = Find(_definitions.Skills, race.Skills);
            List<string> lines = perks
                .Select(perk => _localization.Get(RoguelikeTextKeys.ORIGIN_RACE_PERK, _localization.Get(perk.Name), _localization.Get(perk.Description)))
                .ToList();
            if (skills.Count > 0)
                lines.Add(_localization.Get(RoguelikeTextKeys.MENU_SKILLS, JoinNames(skills.Select(skill => skill.Name))));

            lines.AddRange(FindMissingSlots(race).Select(slot => _localization.Get(RoguelikeTextKeys.ORIGIN_RACE_NO_SLOT, _describer.GetSlotName(slot))));
            if (lines.Count == 0)
                lines.Add(_localization.Get(RoguelikeTextKeys.ORIGIN_RACE_PLAIN));

            return Create(race.Name, lines, skills, perks);
        }

        /// <summary>Null for a class without a definition.</summary>
        public RoguelikeOriginInfo DescribeClass(string classId)
        {
            if (!HasClass(classId))
                return null;

            RoguelikeClassDef definition = _definitions.Classes[classId];
            List<RoguelikeSkillDef> skills = Find(_definitions.Skills, definition.Skills);
            List<RoguelikePerkDef> perks = new List<RoguelikePerkDef>();
            List<string> lines = new List<string>
            {
                _localization.Get(RoguelikeTextKeys.ORIGIN_CLASS_HEALTH, definition.MaxHealth, definition.HealthPerLevel, definition.BaseArmorClass),
                _describer.DescribeStats(definition.Stats),
            };
            if (skills.Count > 0)
                lines.Add(_localization.Get(RoguelikeTextKeys.MENU_SKILLS, JoinNames(skills.Select(skill => skill.Name))));

            for (int i = 0; i < definition.Levels.Count; i++)
            {
                RoguelikeClassLevelDef level = definition.Levels[i];
                List<RoguelikeSkillDef> levelSkills = Find(_definitions.Skills, level.GetSkills());
                skills.AddRange(levelSkills);
                string reward = levelSkills.Count > 0 ? JoinNames(levelSkills.Select(skill => skill.Name)) : null;
                if (level.Reward == RoguelikeRewardKind.Perk && _definitions.Perks.TryGetValue(level.RewardId ?? string.Empty, out RoguelikePerkDef perk))
                {
                    perks.Add(perk);
                    reward = _localization.Get(perk.Name);
                }

                if (reward != null)
                    lines.Add(_localization.Get(RoguelikeTextKeys.ORIGIN_CLASS_LEVEL, i + FIRST_LISTED_LEVEL, reward));
            }

            // The same perks as in the choice of a new level.
            List<RoguelikePerkDef> choices = _definitions.Perks.Values.Where(perk => perk.Weight > 0).OrderBy(perk => perk.Id, StringComparer.Ordinal).ToList();
            AddChoices(RoguelikeTextKeys.ORIGIN_CLASS_PERKS, choices.Where(perk => perk.Classes.Contains(classId)).ToList());
            AddChoices(RoguelikeTextKeys.ORIGIN_COMMON_PERKS, choices.Where(perk => perk.Classes.Count == 0).ToList());
            return Create(definition.Name, lines, skills, perks);

            void AddChoices(string key, List<RoguelikePerkDef> found)
            {
                if (found.Count == 0)
                    return;

                lines.Add(_localization.Get(key, JoinNames(found.Select(perk => perk.Name))));
                perks.AddRange(found);
            }
        }

        // One slot of every type that other races have and this one does not.
        private IEnumerable<RoguelikeSlotDef> FindMissingSlots(RoguelikeRaceDef race)
        {
            return _definitions.Races.Values
                .SelectMany(other => other.Slots)
                .Where(slot => slot != null && !race.Slots.Exists(own => own?.Type == slot.Type))
                .GroupBy(slot => slot.Type)
                .OrderBy(slots => slots.Key)
                .Select(slots => slots.First());
        }

        private RoguelikeOriginInfo Create(string nameKey, List<string> lines, List<RoguelikeSkillDef> skills, List<RoguelikePerkDef> perks)
        {
            List<RoguelikeSign> signs = skills
                .Distinct()
                .Select(skill => new RoguelikeSign(
                    "Skill." + skill.Id,
                    _localization.Get(skill.Name),
                    // Without perks: they belong to a character and not to a class.
                    _describer.DescribeSkill(skill, _definitions.Rules.GetCooldown(skill.Cooldown, 0)),
                    skill.Sprite))
                .Concat(perks.Distinct().Select(perk => new RoguelikeSign(
                    "Perk." + perk.Id, _localization.Get(perk.Name), _localization.Get(perk.Description), perk.Sprite)))
                .ToList();
            return new RoguelikeOriginInfo(_localization.Get(nameKey), string.Join("\n", lines), signs);
        }

        private string JoinNames(IEnumerable<string> keys)
        {
            return string.Join(", ", keys.Select(key => _localization.Get(key)));
        }

        private static List<T> Find<T>(IReadOnlyDictionary<string, T> definitions, IEnumerable<string> ids) where T : class
        {
            return ids.Select(id => id != null && definitions.TryGetValue(id, out T definition) ? definition : null).Where(item => item != null).ToList();
        }
    }
}
