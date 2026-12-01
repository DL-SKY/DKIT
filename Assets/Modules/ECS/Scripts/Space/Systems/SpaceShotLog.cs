#if UNITY_EDITOR
using System.Text;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Editor console lines for one shot. Player builds omit this file's body.
    /// </summary>
    public static class SpaceShotLog
    {
        public static void Miss(EcsEntity source, int slot, EcsEntity target, SpaceShotMath.Result shot, float rangeMeters, bool rolled, float roll)
        {
            var text = new StringBuilder(256);
            text.Append("[Space] MISS ");
            Who(text, source);
            text.Append(" slot ").Append(slot).Append(" -> ");
            Who(text, target);
            text.Append(". ").Append(Reason(shot.Miss));
            if (rolled)
                text.Append(". roll ").Append(roll.ToString("0.###")).Append(" > chance ").Append(shot.Chance.ToString("0.###"));

            text.Append("\n  gap ").Append(shot.SurfaceMeters.ToString("0.#")).Append(" m / range ").Append(rangeMeters.ToString("0.#")).Append(" m");
            text.Append(", error ").Append(shot.ErrorDegrees.ToString("0.#")).Append(" deg");
            text.Append(", aim ").Append(shot.Aim.ToString("0.###"));
            text.Append(" x range factor ").Append(shot.RangeFactor.ToString("0.###"));
            text.Append(" = chance ").Append(shot.Chance.ToString("0.###"));
            text.Append(", distance quality ").Append(shot.DistanceQuality.ToString("0.###"));
            UnityEngine.Debug.Log(text.ToString());
        }

        public static void Hit(
            EcsEntity source,
            int slot,
            EcsEntity target,
            SpaceShotHit hit,
            SpaceDamageMath.Parts parts,
            bool critical,
            float dealt,
            string layer,
            float left,
            float max,
            float burned)
        {
            var text = new StringBuilder(512);
            text.Append("[Space] HIT ");
            Who(text, source);
            text.Append(" slot ").Append(slot).Append(" -> ");
            Who(text, target);
            text.Append(' ').Append(layer).Append(' ').Append(dealt.ToString("0.##"));
            text.Append(". left ").Append(left.ToString("0.##")).Append('/').Append(max.ToString("0.##"));
            if (burned > 0f)
                text.Append(". burned ").Append(burned.ToString("0.##"));

            text.Append("\n  gap ").Append(hit.SurfaceMeters.ToString("0.#")).Append(" m / range ").Append(hit.RangeMeters.ToString("0.#")).Append(" m");
            text.Append(", error ").Append(hit.ErrorDegrees.ToString("0.#")).Append(" deg");
            text.Append(", aim ").Append(hit.Aim.ToString("0.###"));
            text.Append(" x range factor ").Append(hit.RangeFactor.ToString("0.###"));
            text.Append(" = chance ").Append((hit.Aim * hit.RangeFactor).ToString("0.###"));
            text.Append(", distance quality ").Append(hit.DistanceQuality.ToString("0.###"));
            if (critical)
                text.Append(", critical x2 (").Append(hit.CritChanceMilli).Append("/1000)");
            else
            {
                var graze = 0.25f + 0.75f * Clamp01(hit.Aim * hit.DistanceQuality);
                text.Append(", damage factor ").Append(graze.ToString("0.###")).Append(" (crit ").Append(hit.CritChanceMilli).Append("/1000)");
            }

            Chunk(text, "Electric", parts.ElectricRaw, parts.ElectricDeltaMilli, parts.Electric);
            Chunk(text, "Thermal", parts.ThermalRaw, parts.ThermalDeltaMilli, parts.Thermal);
            Chunk(text, "Physical", parts.PhysicalRaw, parts.PhysicalDeltaMilli, parts.Physical);
            text.Append("\n  sum ").Append((parts.Electric + parts.Thermal + parts.Physical).ToString("0.##"));
            text.Append(" x size ").Append(parts.SizeMilli).Append("/1000 = ").Append(parts.Total.ToString("0.##"));
            UnityEngine.Debug.Log(text.ToString());
        }

        public static void NoHull(EcsEntity source, int slot, EcsEntity target)
        {
            var text = new StringBuilder(128);
            text.Append("[Space] HIT ");
            Who(text, source);
            text.Append(" slot ").Append(slot).Append(" -> ");
            Who(text, target);
            text.Append(". target has no hull points.");
            UnityEngine.Debug.Log(text.ToString());
        }

        private static void Chunk(StringBuilder text, string name, float raw, int deltaMilli, float passed)
        {
            var factor = (1000 + deltaMilli) / 1000f;
            text.Append("\n  ").Append(name).Append(' ').Append(raw.ToString("0.##"));
            text.Append(" x ").Append(factor.ToString("0.###"));
            text.Append(" (delta ").Append(deltaMilli > 0 ? "+" : string.Empty).Append(deltaMilli).Append(')');
            text.Append(" = ").Append(passed.ToString("0.##"));
        }

        private static void Who(StringBuilder text, EcsEntity entity)
        {
            if (!entity.IsAlive())
            {
                text.Append("missing");
                return;
            }

            var name = entity.Has<SpaceLabel>() ? entity.Get<SpaceLabel>().Value : null;
            text.Append(string.IsNullOrEmpty(name) ? "body" : name);
            if (entity.Has<SpacePlayerHull>())
                text.Append(" player");
            else if (entity.Has<SpaceMarkerKey>())
            {
                var key = entity.Get<SpaceMarkerKey>().Value;
                if (!string.IsNullOrEmpty(key))
                    text.Append(' ').Append(key);
            }
        }

        private static float Clamp01(float value)
        {
            if (value < 0f)
                return 0f;
            if (value > 1f)
                return 1f;
            return value;
        }

        private static string Reason(SpaceShotMiss miss)
        {
            switch (miss)
            {
                case SpaceShotMiss.Behind: return "target is behind the barrel";
                case SpaceShotMiss.OutsideSilhouette: return "outside the target radius";
                case SpaceShotMiss.BeyondRange: return "beyond two ranges";
                default: return "chance is zero";
            }
        }
    }
}
#endif
