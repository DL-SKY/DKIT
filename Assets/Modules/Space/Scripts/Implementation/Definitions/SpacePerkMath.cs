using System.Collections.Generic;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Scales one base by summed perk deltas. Result = base * (1000 + sum(deltas)) / 1000.
    /// Shield points are summed from fitted modules before this runs. Other stats have a single base.
    /// </summary>
    public static class SpacePerkMath
    {
        public const int UNIT_MILLI = 1000;

        public static int CombineMilli(IReadOnlyList<SpacePerkDef> perks, SpacePerkStat stat)
        {
            var milli = UNIT_MILLI;
            if (perks == null)
                return milli;

            for (var i = 0; i < perks.Count; i++)
            {
                var effects = perks[i] != null ? perks[i].Effects : null;
                if (effects == null)
                    continue;

                for (var effectIndex = 0; effectIndex < effects.Count; effectIndex++)
                {
                    var effect = effects[effectIndex];
                    if (effect != null && effect.Stat == stat)
                        milli += effect.DeltaMilli;
                }
            }

            return milli;
        }

        public static float Apply(float baseValue, int combinedMilli)
        {
            return baseValue * (combinedMilli / (float)UNIT_MILLI);
        }

        public static SpaceStatScale Scale(float baseValue, int combinedMilli)
        {
            return new SpaceStatScale(baseValue, combinedMilli);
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
                        new SpacePerkEffect { Stat = SpacePerkStat.Shield, DeltaMilli = 1000 }
                    }
                }
            };

            var speedMilli = CombineMilli(perks, SpacePerkStat.EngineSpeed);
            var shieldMilli = CombineMilli(perks, SpacePerkStat.Shield);
            var speed = Scale(100f, speedMilli);
            var shield = Scale(30f, shieldMilli);
            return speedMilli == 1400
                && speed.Base == 100f
                && speed.Milli == 1400
                && Near(speed.Value, 140f)
                && shieldMilli == 2000
                && Near(shield.Value, 60f)
                && CombineMilli(null, SpacePerkStat.Inertia) == UNIT_MILLI
                && Near(Apply(80f, UNIT_MILLI), 80f);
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
