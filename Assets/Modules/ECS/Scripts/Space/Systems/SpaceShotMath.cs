using Modules.ECS.Scripts.Space.Components;
using Modules.Space.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Why a shot never reached the hit roll.
    /// </summary>
    public enum SpaceShotMiss
    {
        None,
        Behind,
        OutsideSilhouette,
        BeyondRange
    }

    /// <summary>
    /// Hit geometry for a hitscan gun. Distance is the gap between the two spheres.
    /// The look line starts at the shooter center. Outside the target radius is a miss.
    /// </summary>
    public static class SpaceShotMath
    {
        private const float MIN_DISTANCE_SQR = 0.0001f;

        public struct Result
        {
            public SpaceShotMiss Miss;
            public float Aim;
            public float RangeFactor;
            public float DistanceQuality;
            public float Chance;
            public float SurfaceMeters;
            public float ErrorDegrees;
        }

        public static Result Evaluate(Vector3 from, Vector3 to, float selfRadius, float targetRadius, float aimYawDegrees, float rangeMeters)
        {
            var result = new Result();
            var flatFrom = from;
            var flatTo = to;
            flatFrom.y = 0f;
            flatTo.y = 0f;
            var offset = flatTo - flatFrom;
            var self = selfRadius > 0f ? selfRadius : 0f;
            var target = targetRadius > 0f ? targetRadius : 0f;
            var range = rangeMeters > 0f && !float.IsNaN(rangeMeters) && !float.IsInfinity(rangeMeters) ? rangeMeters : 0f;

            if (offset.sqrMagnitude <= MIN_DISTANCE_SQR)
            {
                result.Aim = 1f;
                result.RangeFactor = 1f;
                result.DistanceQuality = 1f;
                result.Chance = 1f;
                return result;
            }

            var center = offset.magnitude;
            var surface = center - self - target;
            if (surface < 0f)
                surface = 0f;

            result.SurfaceMeters = surface;
            var bearing = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
            var error = Mathf.Abs(Mathf.DeltaAngle(aimYawDegrees, bearing));
            result.ErrorDegrees = error;
            if (error >= 90f)
            {
                result.Miss = SpaceShotMiss.Behind;
                return result;
            }

            var missMeters = center * Mathf.Sin(error * Mathf.Deg2Rad);
            if (target <= 0f)
            {
                if (missMeters > 0.01f)
                {
                    result.Miss = SpaceShotMiss.OutsideSilhouette;
                    return result;
                }

                result.Aim = 1f;
            }
            else
            {
                var ratio = missMeters / target;
                if (ratio > 1f)
                {
                    result.Miss = SpaceShotMiss.OutsideSilhouette;
                    return result;
                }

                result.Aim = 1f - ratio * ratio;
            }

            if (range <= 0f)
            {
                if (surface > 0f)
                {
                    result.Miss = SpaceShotMiss.BeyondRange;
                    result.Aim = 0f;
                    return result;
                }

                result.RangeFactor = 1f;
                result.DistanceQuality = 1f;
            }
            else if (surface > range * 2f)
            {
                result.Miss = SpaceShotMiss.BeyondRange;
                result.Aim = 0f;
                return result;
            }
            else if (surface <= range)
            {
                result.RangeFactor = 1f;
                var span = surface / (range * 2f);
                result.DistanceQuality = 1f - span * span;
            }
            else
            {
                var t = (surface - range) / range;
                result.RangeFactor = 1f - t * t;
                var span = surface / (range * 2f);
                result.DistanceQuality = 1f - span * span;
            }

            if (result.DistanceQuality < 0f)
                result.DistanceQuality = 0f;

            result.Chance = result.Aim * result.RangeFactor;
            if (result.Chance < 0f)
                result.Chance = 0f;

            return result;
        }
    }

    /// <summary>
    /// Typed damage after the layer resist and the target-size multiplier, then the hit factor.
    /// A critical hit replaces the 25–100% band with ×2. Overflow past a layer is not decided here.
    /// </summary>
    public static class SpaceDamageMath
    {
        public struct Parts
        {
            public float ElectricRaw;
            public float ThermalRaw;
            public float PhysicalRaw;
            public int ElectricDeltaMilli;
            public int ThermalDeltaMilli;
            public int PhysicalDeltaMilli;
            public float Electric;
            public float Thermal;
            public float Physical;
            public int SizeMilli;
            public float Total;
        }

        public static float Typed(SpaceCharge charge, SpaceDefense defense, bool shieldUp, SpaceSizeType size)
        {
            return Breakdown(charge, defense, shieldUp, size).Total;
        }

        public static Parts Breakdown(SpaceCharge charge, SpaceDefense defense, bool shieldUp, SpaceSizeType size)
        {
            var parts = new Parts
            {
                ElectricRaw = charge.Electric,
                ThermalRaw = charge.Thermal,
                PhysicalRaw = charge.Physical,
                ElectricDeltaMilli = Delta(defense, shieldUp, SpaceDamageType.Electric),
                ThermalDeltaMilli = Delta(defense, shieldUp, SpaceDamageType.Thermal),
                PhysicalDeltaMilli = Delta(defense, shieldUp, SpaceDamageType.Physical),
                SizeMilli = Milli(charge, size)
            };
            parts.Electric = Pass(parts.ElectricRaw, parts.ElectricDeltaMilli);
            parts.Thermal = Pass(parts.ThermalRaw, parts.ThermalDeltaMilli);
            parts.Physical = Pass(parts.PhysicalRaw, parts.PhysicalDeltaMilli);
            var total = (parts.Electric + parts.Thermal + parts.Physical) * parts.SizeMilli / 1000f;
            parts.Total = total > 0f ? total : 0f;
            return parts;
        }

        public static float Final(float typed, float aim, float distanceQuality, bool critical)
        {
            if (typed <= 0f)
                return 0f;

            if (critical)
                return typed * 2f;

            var closeness = aim * distanceQuality;
            if (closeness < 0f)
                closeness = 0f;
            if (closeness > 1f)
                closeness = 1f;

            return typed * (0.25f + 0.75f * closeness);
        }

        public static bool RollCritical(int critChanceMilli)
        {
            if (critChanceMilli >= 1000)
                return true;

            if (critChanceMilli <= 0)
                return false;

            return UnityEngine.Random.value < critChanceMilli / 1000f;
        }

        private static int Delta(SpaceDefense defense, bool shieldUp, SpaceDamageType type)
        {
            if (shieldUp)
            {
                switch (type)
                {
                    case SpaceDamageType.Electric: return defense.ShieldElectricMilli;
                    case SpaceDamageType.Thermal: return defense.ShieldThermalMilli;
                    case SpaceDamageType.Physical: return defense.ShieldPhysicalMilli;
                    default: return 0;
                }
            }

            switch (type)
            {
                case SpaceDamageType.Electric: return defense.HullElectricMilli;
                case SpaceDamageType.Thermal: return defense.HullThermalMilli;
                case SpaceDamageType.Physical: return defense.HullPhysicalMilli;
                default: return 0;
            }
        }

        private static float Pass(float amount, int deltaMilli)
        {
            var chunk = amount * (1000 + deltaMilli) / 1000f;
            return chunk > 0f ? chunk : 0f;
        }

        private static int Milli(SpaceCharge charge, SpaceSizeType size)
        {
            switch (size)
            {
                case SpaceSizeType.XXS: return charge.MilliXXS;
                case SpaceSizeType.XS: return charge.MilliXS;
                case SpaceSizeType.S: return charge.MilliS;
                case SpaceSizeType.M: return charge.MilliM;
                case SpaceSizeType.L: return charge.MilliL;
                case SpaceSizeType.XL: return charge.MilliXL;
                case SpaceSizeType.XXL: return charge.MilliXXL;
                default: return 0;
            }
        }
    }
}
