using System;
using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Values of every <see cref="RoguelikeStat"/>. They may be negative.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeStatsDef
    {
        public int Strength;
        public int Dexterity;
        public int Magic;
        public int Luck;

        public void Add(RoguelikeStatsDef other)
        {
            Strength += other.Strength;
            Dexterity += other.Dexterity;
            Magic += other.Magic;
            Luck += other.Luck;
        }

        /// <summary>An unknown stat of a broken save adds nothing.</summary>
        public void Add(RoguelikeStat stat, int value)
        {
            switch (stat)
            {
                case RoguelikeStat.Strength:
                    Strength += value;
                    break;
                case RoguelikeStat.Dexterity:
                    Dexterity += value;
                    break;
                case RoguelikeStat.Magic:
                    Magic += value;
                    break;
                case RoguelikeStat.Luck:
                    Luck += value;
                    break;
            }
        }

        public int Get(RoguelikeStat stat)
        {
            switch (stat)
            {
                case RoguelikeStat.Strength:
                    return Strength;
                case RoguelikeStat.Dexterity:
                    return Dexterity;
                case RoguelikeStat.Magic:
                    return Magic;
                case RoguelikeStat.Luck:
                    return Luck;
                default:
                    throw new ArgumentOutOfRangeException(nameof(stat), stat, "Unknown stat.");
            }
        }
    }
}
