using System;
using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Own random source (SplitMix64): the same seed gives the same numbers on every platform and runtime.
    /// </summary>
    public sealed class RoguelikeRandom
    {
        private ulong _state;

        /// <summary>Saved with a raid, so a restart does not change the next roll.</summary>
        public long State => unchecked((long)_state);

        public RoguelikeRandom(int seed)
        {
            _state = unchecked((ulong)seed);
        }

        private RoguelikeRandom(long state)
        {
            _state = unchecked((ulong)state);
        }

        public static RoguelikeRandom FromState(long state)
        {
            return new RoguelikeRandom(state);
        }

        /// <summary>From zero to <paramref name="maxExclusive"/>, not including it.</summary>
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));

            return (int)(NextRaw() % (ulong)maxExclusive);
        }

        /// <summary>Both ends are included.</summary>
        public int Range(int min, int max)
        {
            return min + Next(max - min + 1);
        }

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int other = Next(i + 1);
                (items[i], items[other]) = (items[other], items[i]);
            }
        }

        private ulong NextRaw()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong value = _state;
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                return value ^ (value >> 31);
            }
        }
    }
}
