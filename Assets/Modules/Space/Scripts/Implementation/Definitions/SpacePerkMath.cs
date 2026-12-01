using System.Collections.Generic;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Scales one base by summed perk effects.
    /// Result = (base + sum(absolute units)) * (1000 + sum(percent deltas)) / 1000.
    /// Shield points are summed from fitted modules before this runs. Other stats have a single base.
    /// </summary>
    public static class SpacePerkMath
    {
        public const int UNIT_MILLI = 1000;

        public static int CombineMilli(IReadOnlyList<SpacePerkDef> perks, SpacePerkStat stat)
        {
            return UNIT_MILLI + Sum(perks, stat, false);
        }

        public static int CombineAbsolute(IReadOnlyList<SpacePerkDef> perks, SpacePerkStat stat)
        {
            return Sum(perks, stat, true);
        }

        public static float Apply(float baseValue, int absolute, int combinedMilli)
        {
            return (baseValue + absolute) * (combinedMilli / (float)UNIT_MILLI);
        }

        public static SpaceStatScale Scale(float baseValue, int absolute, int combinedMilli)
        {
            return new SpaceStatScale(baseValue, absolute, combinedMilli);
        }

        /// <summary>
        /// Same formula as <see cref="Apply"/>, then rounded down to a whole cell count. A negative result is zero cells.
        /// </summary>
        public static int FloorCells(float baseValue, int absolute, int combinedMilli)
        {
            var baseCells = 0;
            if (!float.IsNaN(baseValue) && !float.IsInfinity(baseValue) && baseValue > 0f && baseValue < int.MaxValue)
                baseCells = (int)baseValue;

            var product = ((long)baseCells + absolute) * combinedMilli;
            long cells;
            if (product >= 0)
                cells = product / UNIT_MILLI;
            else
            {
                cells = product / UNIT_MILLI;
                if (product % UNIT_MILLI != 0)
                    cells -= 1;
            }

            if (cells < 0)
                return 0;

            return cells > int.MaxValue ? int.MaxValue : (int)cells;
        }

        private static int Sum(IReadOnlyList<SpacePerkDef> perks, SpacePerkStat stat, bool absolute)
        {
            var sum = 0;
            if (perks == null)
                return sum;

            for (var i = 0; i < perks.Count; i++)
            {
                var effects = perks[i] != null ? perks[i].Effects : null;
                if (effects == null)
                    continue;

                for (var effectIndex = 0; effectIndex < effects.Count; effectIndex++)
                {
                    var effect = effects[effectIndex];
                    if (effect != null && effect.Stat == stat && effect.IsAbsolute == absolute)
                        sum += effect.DeltaMilli;
                }
            }

            return sum;
        }

        public static bool CheckSamples()
        {
            var perks = new List<SpacePerkDef>
            {
                new SpacePerkDef
                {
                    Effects = new List<SpacePerkEffect>
                    {
                        new SpacePerkEffect { Stat = SpacePerkStat.EngineSpeed, DeltaMilli = 500 }
                    }
                },
                new SpacePerkDef
                {
                    Effects = new List<SpacePerkEffect>
                    {
                        new SpacePerkEffect { Stat = SpacePerkStat.EngineSpeed, DeltaMilli = -100 },
                        new SpacePerkEffect { Stat = SpacePerkStat.EngineSpeed, DeltaMilli = 10, IsAbsolute = true },
                        new SpacePerkEffect { Stat = SpacePerkStat.Shield, DeltaMilli = 1000 }
                    }
                }
            };

            var speedMilli = CombineMilli(perks, SpacePerkStat.EngineSpeed);
            var speedAbsolute = CombineAbsolute(perks, SpacePerkStat.EngineSpeed);
            var shieldMilli = CombineMilli(perks, SpacePerkStat.Shield);
            var speed = Scale(100f, speedAbsolute, speedMilli);
            var shield = Scale(30f, CombineAbsolute(perks, SpacePerkStat.Shield), shieldMilli);
            return speedMilli == 1400
                && speedAbsolute == 10
                && speed.Base == 100f
                && speed.Absolute == 10
                && speed.Milli == 1400
                && Near(speed.Value, 154f)
                && shieldMilli == 2000
                && shield.Absolute == 0
                && Near(shield.Value, 60f)
                && CombineMilli(null, SpacePerkStat.Inertia) == UNIT_MILLI
                && CombineAbsolute(null, SpacePerkStat.Inertia) == 0
                && Near(Apply(80f, 0, UNIT_MILLI), 80f)
                && FloorCells(8f, 0, 1100) == 8
                && FloorCells(8f, 2, UNIT_MILLI) == 10
                && FloorCells(8f, 1, 1100) == 9
                && FloorCells(0f, 3, 1500) == 4
                && FloorCells(8f, -20, UNIT_MILLI) == 0;
        }

        private static bool Near(float value, float expected)
        {
            var gap = value - expected;
            if (gap < 0f)
                gap = -gap;

            return gap < 0.001f;
        }
    }
}
