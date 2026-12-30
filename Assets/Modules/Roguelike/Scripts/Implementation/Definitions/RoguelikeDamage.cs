using System;
using System.Collections.Generic;
using System.Globalization;
using Modules.Dices.Scripts;
using Modules.Roguelike.Scripts.Implementation.Generation;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Parsed damage: a sum of any number of dice and numbers, like 2+d3 or 2d4+d6+1, without spaces.
    /// </summary>
    public sealed class RoguelikeDamage
    {
        // Keeps a typo from overflowing the sums.
        private const int MAX_NUMBER = 1000;

        public IReadOnlyList<RoguelikeDamageDice> Dice { get; }

        /// <summary>Sum of the parts without dice.</summary>
        public int Constant { get; }

        public int Min { get; }
        public int Max { get; }

        private RoguelikeDamage(List<RoguelikeDamageDice> dice, int constant)
        {
            Dice = dice;
            Constant = constant;
            Min = constant;
            Max = constant;
            foreach (RoguelikeDamageDice part in dice)
            {
                Min += part.Count;
                Max += part.Count * (int)part.Type;
            }
        }

        /// <summary>When the text is wrong, the damage is null and the error tells which part is wrong.</summary>
        public static bool TryParse(string text, out RoguelikeDamage damage, out string error)
        {
            damage = null;
            if (string.IsNullOrEmpty(text))
            {
                error = "it is empty";
                return false;
            }

            List<RoguelikeDamageDice> dice = new List<RoguelikeDamageDice>();
            int constant = 0;
            foreach (string part in text.Split('+'))
            {
                int diceIndex = part.IndexOf('d');
                if (diceIndex < 0)
                {
                    if (!TryParseNumber(part, out int number))
                    {
                        error = $"'{part}' is not a number from 1 to {MAX_NUMBER} or dice like 2d4";
                        return false;
                    }

                    constant += number;
                    continue;
                }

                int count = 1;
                if (diceIndex > 0 && !TryParseNumber(part.Substring(0, diceIndex), out count))
                {
                    error = $"'{part}' has a wrong number of dice";
                    return false;
                }

                if (!TryParseNumber(part.Substring(diceIndex + 1), out int sides) || !Enum.IsDefined(typeof(DiceType), sides))
                {
                    error = $"'{part}' has a wrong die, the known ones are {string.Join(", ", Enum.GetNames(typeof(DiceType))).ToLowerInvariant()}";
                    return false;
                }

                dice.Add(new RoguelikeDamageDice(count, (DiceType)sides));
            }

            damage = new RoguelikeDamage(dice, constant);
            error = null;
            return true;
        }

        public int Roll(RoguelikeRandom random)
        {
            int sum = Constant;
            foreach (RoguelikeDamageDice part in Dice)
            {
                for (int i = 0; i < part.Count; i++)
                    sum += random.Range(1, (int)part.Type);
            }

            return sum;
        }

        private static bool TryParseNumber(string text, out int number)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number)
                && number >= 1
                && number <= MAX_NUMBER;
        }
    }
}
