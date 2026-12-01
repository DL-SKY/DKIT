using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Applies one hit to shield points, or to hull points when the shield is already empty.
    /// Damage past the remaining shield is discarded. The hit entity is removed in this same pass.
    /// </summary>
    public sealed class SpaceDamageSystem : IEcsRunSystem
    {
        private readonly EcsFilter<SpaceShotHit> _hits = null;

        public void Run()
        {
            if (_hits == null)
                return;

            foreach (var index in _hits)
            {
                ref var hit = ref _hits.Get1(index);
                ref var entity = ref _hits.GetEntity(index);
                Apply(hit);
                entity.Destroy();
            }
        }

        private static void Apply(SpaceShotHit hit)
        {
            if (!hit.Target.IsAlive() || !hit.Target.Has<SpaceHullPoints>())
            {
                UnityEngine.Debug.Log($"[Space] Weapon {hit.SlotIndex} hit a target with no hull points.");
                return;
            }

            ref var points = ref hit.Target.Get<SpaceHullPoints>();
            var defense = hit.Target.Has<SpaceDefense>() ? hit.Target.Get<SpaceDefense>() : default;
            var shieldUp = points.Shield > 0f;
            var typed = 0f;
            if (hit.Target.Has<SpaceHullSize>())
                typed = SpaceDamageMath.Typed(hit.Charge, defense, shieldUp, hit.Target.Get<SpaceHullSize>().Value);
            var critical = SpaceDamageMath.RollCritical(hit.CritChanceMilli);
            var dealt = SpaceDamageMath.Final(typed, hit.Aim, hit.DistanceQuality, critical);

            if (shieldUp)
            {
                var before = points.Shield;
                points.Shield -= dealt;
                if (points.Shield < 0f)
                    points.Shield = 0f;

                var burned = dealt - (before - points.Shield);
                if (burned < 0f)
                    burned = 0f;

                UnityEngine.Debug.Log($"[Space] Weapon {hit.SlotIndex} hit the shield for {dealt:0.##}. Shield {points.Shield:0.##}/{points.ShieldMax:0.##}. Burned {burned:0.##}. Critical {critical}.");
                return;
            }

            points.Hull -= dealt;
            if (points.Hull < 0f)
                points.Hull = 0f;

            UnityEngine.Debug.Log($"[Space] Weapon {hit.SlotIndex} hit the hull for {dealt:0.##}. Hull {points.Hull:0.##}/{points.HullMax:0.##}. Critical {critical}.");
        }
    }
}
