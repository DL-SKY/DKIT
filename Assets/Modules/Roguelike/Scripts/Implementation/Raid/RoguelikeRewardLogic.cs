using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Experience of a character, new levels and their rewards. It changes the profile, so only state-actions may call it.
    /// </summary>
    public sealed class RoguelikeRewardLogic
    {
        private static readonly string[] STAT_OPTIONS =
        {
            nameof(RoguelikeStat.Strength), nameof(RoguelikeStat.Dexterity), nameof(RoguelikeStat.Magic), nameof(RoguelikeStat.Luck),
        };

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeCharacterCalculator _calculator;

        public RoguelikeRewardLogic(RoguelikeDefinitionsManager definitions, RoguelikeCharacterCalculator calculator)
        {
            _definitions = definitions;
            _calculator = calculator;
        }

        /// <summary>Experience of the next level. Null at the last one.</summary>
        public int? GetNextExperience(RoguelikeCharacterState character)
        {
            return FindNextLevel(character)?.Experience;
        }

        /// <summary>
        /// The only way to get experience, whatever gives it. <see cref="TryLevelUp"/> must be called after it in the same state-action.
        /// At the last level it is still counted: a later version may have more levels.
        /// </summary>
        public static void AddExperience(RoguelikeCharacterState character, int amount)
        {
            character.Experience += amount;
        }

        /// <summary>Gives all the levels the character has experience for.</summary>
        /// <param name="raid">Null when the character is at home.</param>
        /// <returns>True when there is a new level.</returns>
        public bool TryLevelUp(RoguelikeRaidState raid, RoguelikeCharacterState character, RoguelikeRandom random)
        {
            bool isLevelUp = false;
            RoguelikeClassLevelDef next = FindNextLevel(character);
            for (; next != null && character.Experience >= next.Experience; next = FindNextLevel(character))
            {
                isLevelUp = true;
                RoguelikeClassLevelDef level = next;
                ChangeWithHealth(raid, character, () =>
                {
                    character.Level++;
                    GiveReward(character, level);
                });
            }

            FillOptions(character, random);
            return isLevelUp;
        }

        /// <param name="option">See <see cref="RoguelikeRewardState.Options"/>.</param>
        public static bool CanChoose(RoguelikeCharacterState character, string option)
        {
            return character != null && character.Rewards.Count > 0 && character.Rewards[0].Options.Contains(option);
        }

        /// <summary>Makes the oldest choice. The next one gets its options after it, so a taken perk is not offered again.</summary>
        /// <param name="raid">Null when the character is at home.</param>
        public void Choose(RoguelikeRaidState raid, RoguelikeCharacterState character, string option, RoguelikeRandom random)
        {
            RoguelikeRewardState reward = character.Rewards[0];
            character.Rewards.RemoveAt(0);
            ChangeWithHealth(raid, character, () =>
            {
                if (reward.Kind == RoguelikeRewardKind.PerkChoice)
                {
                    character.Perks.Add(option);
                    return;
                }

                RoguelikeStat stat = (RoguelikeStat)Enum.Parse(typeof(RoguelikeStat), option);
                character.StatBonuses.TryGetValue(stat, out int value);
                character.StatBonuses[stat] = value + 1;
            });

            FillOptions(character, random);
        }

        private RoguelikeClassLevelDef FindNextLevel(RoguelikeCharacterState character)
        {
            // The list starts with the second level.
            int index = character.Level - 1;
            return character.ClassId != null
                && _definitions.Classes.TryGetValue(character.ClassId, out RoguelikeClassDef definition)
                && index >= 0
                && index < definition.Levels.Count
                ? definition.Levels[index]
                : null;
        }

        private static void GiveReward(RoguelikeCharacterState character, RoguelikeClassLevelDef level)
        {
            character.Skills.AddRange(level.GetSkills());
            switch (level.Reward)
            {
                case RoguelikeRewardKind.Perk:
                    // The player may have already chosen it: a second one would be lost or doubled, so there is a new choice.
                    if (character.Perks.Contains(level.RewardId))
                    {
                        character.Rewards.Add(new RoguelikeRewardState { Level = character.Level, Kind = RoguelikeRewardKind.PerkChoice });
                        break;
                    }

                    character.Perks.Add(level.RewardId);
                    // A choice made ready before may offer it. An empty one gets new options.
                    character.Rewards.ForEach(reward => reward.Options.Remove(level.RewardId));
                    break;
                case RoguelikeRewardKind.PerkChoice:
                case RoguelikeRewardKind.StatChoice:
                    character.Rewards.Add(new RoguelikeRewardState { Level = character.Level, Kind = level.Reward });
                    break;
            }
        }

        // Without perks left the player still gets something.
        private void FillOptions(RoguelikeCharacterState character, RoguelikeRandom random)
        {
            RoguelikeRewardState reward = character.Rewards.FirstOrDefault();
            if (reward == null || reward.Options.Count > 0)
                return;

            if (reward.Kind == RoguelikeRewardKind.PerkChoice)
                reward.Options = RollPerks(character, random);

            if (reward.Options.Count > 0)
                return;

            reward.Kind = RoguelikeRewardKind.StatChoice;
            reward.Options = STAT_OPTIONS.ToList();
        }

        private List<string> RollPerks(RoguelikeCharacterState character, RoguelikeRandom random)
        {
            // Sorted: the order of files must not change the result.
            List<RoguelikePerkDef> choices = _definitions.Perks.Values
                .Where(perk => perk.Weight > 0 && perk.MinLevel <= character.Level && !character.Perks.Contains(perk.Id))
                .Where(perk => perk.Classes.Count == 0 || perk.Classes.Contains(character.ClassId))
                .OrderBy(perk => perk.Id, StringComparer.Ordinal)
                .ToList();
            List<string> result = new List<string>();
            while (choices.Count > 0 && result.Count < _definitions.Rules.PerkChoiceCount)
            {
                int roll = random.Next(choices.Sum(perk => perk.Weight));
                int index = 0;
                while (roll >= choices[index].Weight)
                    roll -= choices[index++].Weight;

                result.Add(choices[index].Id);
                choices.RemoveAt(index);
            }

            return result;
        }

        // The hero gets the added health at once and loses what is above the new maximum. At home everybody is healthy.
        private void ChangeWithHealth(RoguelikeRaidState raid, RoguelikeCharacterState character, Action change)
        {
            if (raid == null)
            {
                change();
                return;
            }

            int before = _calculator.Calculate(character)?.MaxHealth ?? 0;
            change();
            int after = _calculator.Calculate(character)?.MaxHealth ?? 0;
            if (after > before)
                raid.Hero.Health += after - before;
            else if (after < before)
                raid.Hero.Health = Math.Max(Math.Min(raid.Hero.Health, after), 1);
        }
    }
}
