using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Applies one hit to shield points, or to hull points when the shield is already empty.
    /// Damage past the remaining shield is discarded. The hit entity is removed in this same pass.
    /// Hull at zero marks the body destroyed and clears its own orders. The body stays in the world.
    /// </summary>
    public sealed class SpaceDamageSystem : IEcsRunSystem
    {
        private readonly EcsFilter<SpaceShotHit> _hits = null;
        private readonly EcsFilter<SpaceWeaponMount> _mounts = null;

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
#if UNITY_EDITOR
                SpaceShotLog.NoHull(hit.Source, hit.SlotIndex, hit.Target);
#endif
                return;
            }

            ref var points = ref hit.Target.Get<SpaceHullPoints>();
            var defense = hit.Target.Has<SpaceDefense>() ? hit.Target.Get<SpaceDefense>() : default;
            var shieldUp = points.Shield > 0f;
            var parts = hit.Target.Has<SpaceHullSize>()
                ? SpaceDamageMath.Breakdown(hit.Charge, defense, shieldUp, hit.Target.Get<SpaceHullSize>().Value)
                : default;
            var critical = SpaceDamageMath.RollCritical(hit.CritChanceMilli);
            var dealt = SpaceDamageMath.Final(parts.Total, hit.Aim, hit.DistanceQuality, critical);

            if (shieldUp)
            {
                var before = points.Shield;
                points.Shield -= dealt;
                if (points.Shield < 0f)
                    points.Shield = 0f;

                var burned = dealt - (before - points.Shield);
                if (burned < 0f)
                    burned = 0f;

                if (points.Shield < before)
                    RestartShieldDelay(hit.Target);

#if UNITY_EDITOR
                SpaceShotLog.Hit(hit.Source, hit.SlotIndex, hit.Target, hit, parts, critical, dealt, "shield", points.Shield, points.ShieldMax, burned);
#endif
                return;
            }

            points.Hull -= dealt;
            if (points.Hull < 0f)
                points.Hull = 0f;

            if (points.Hull <= 0f)
                MarkDestroyed(hit.Target);

#if UNITY_EDITOR
            SpaceShotLog.Hit(hit.Source, hit.SlotIndex, hit.Target, hit, parts, critical, dealt, "hull", points.Hull, points.HullMax, 0f);
#endif
        }

        private void MarkDestroyed(EcsEntity hull)
        {
            if (!hull.IsAlive() || hull.Has<SpaceDestroyed>())
                return;

            hull.Get<SpaceDestroyed>();
            if (hull.Has<SpaceYaw>())
                hull.Get<SpaceDesiredYaw>() = new SpaceDesiredYaw { Degrees = hull.Get<SpaceYaw>().Degrees };

            if (hull.Has<SpaceHoldPosition>())
                hull.Del<SpaceHoldPosition>();

            if (hull.Has<SpaceMoveTarget>())
                hull.Del<SpaceMoveTarget>();

            if (_mounts != null)
            {
                foreach (var index in _mounts)
                {
                    var mount = _mounts.Get1(index);
                    if (!mount.Hull.IsAlive() || !mount.Hull.Equals(hull))
                        continue;

                    ref var gun = ref _mounts.GetEntity(index);
                    if (gun.Has<SpaceWeaponOrder>())
                        gun.Get<SpaceWeaponOrder>() = new SpaceWeaponOrder();

                    if (!gun.Has<SpaceWeaponCycle>())
                        continue;

                    ref var cycle = ref gun.Get<SpaceWeaponCycle>();
                    if (!cycle.Reloading && !cycle.ManualReload)
                        continue;

                    cycle.Reloading = false;
                    cycle.ReloadLeft = 0f;
                    cycle.ManualReload = false;
                    cycle.PendingAmmoId = null;
                    cycle.CooldownLeft = 0f;
                }
            }

            var name = hull.Has<SpaceLabel>() ? hull.Get<SpaceLabel>().Value : "body";
            UnityEngine.Debug.Log($"[Space] Hull destroyed. {name} stays in the sector. Its orders are cleared.");
        }

        private static void RestartShieldDelay(EcsEntity target)
        {
            if (!target.IsAlive() || !target.Has<SpaceShieldRecharge>())
                return;

            ref var recharge = ref target.Get<SpaceShieldRecharge>();
            recharge.Waiting = true;
            recharge.DelayLeft = recharge.DelaySeconds > 0f ? recharge.DelaySeconds : 0f;
        }
    }
}
