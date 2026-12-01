using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Spends the magazine and the reload, then resolves one hitscan shot.
    /// A hit becomes a <see cref="SpaceShotHit"/> for the damage system. This system does not change hit points.
    /// </summary>
    public sealed class SpaceWeaponFireSystem : IEcsRunSystem
    {
        private readonly EcsWorld _world = null;
        private readonly EcsFilter<SpaceClock> _clocks = null;
        private readonly EcsFilter<SpaceWeapon, SpaceWeaponMount, SpaceWeaponAim, SpaceWeaponOrder, SpaceWeaponCycle, SpaceCharge> _weapons = null;

        public void Run()
        {
            if (!SpaceClockRead.TryGetDelta(_clocks, out var deltaSeconds))
                return;

            foreach (var index in _weapons)
            {
                ref var mount = ref _weapons.Get2(index);
                ref var aim = ref _weapons.Get3(index);
                ref var order = ref _weapons.Get4(index);
                ref var cycle = ref _weapons.Get5(index);
                ref var charge = ref _weapons.Get6(index);
                if (cycle.Reloading)
                {
                    TickReload(mount.SlotIndex, ref cycle, deltaSeconds);
                    continue;
                }

                if (cycle.CooldownLeft > 0f)
                {
                    cycle.CooldownLeft -= deltaSeconds;
                    if (cycle.CooldownLeft > 0f)
                        continue;

                    cycle.CooldownLeft = 0f;
                }

                if (!order.HasTarget || !charge.Loaded || cycle.ShotsPerSecond <= 0f || cycle.MagazineCount <= 0)
                    continue;

                if (!mount.Hull.IsAlive() || !mount.Hull.Has<SpacePosition>() || !mount.Hull.Has<SpaceYaw>())
                    continue;

                if (!order.Target.IsAlive() || !order.Target.Has<SpacePosition>())
                {
                    order.HasTarget = false;
                    continue;
                }

                if (cycle.ShotsLeft <= 0)
                {
                    BeginReload(mount.SlotIndex, ref cycle);
                    continue;
                }

                Fire(mount, aim, order, ref cycle, charge);
            }
        }

        private void Fire(SpaceWeaponMount mount, SpaceWeaponAim aim, SpaceWeaponOrder order, ref SpaceWeaponCycle cycle, SpaceCharge charge)
        {
            cycle.ShotsLeft--;
            var emptied = cycle.ShotsLeft <= 0;
            if (!emptied)
                cycle.CooldownLeft = 1f / cycle.ShotsPerSecond;

            var hull = mount.Hull;
            var selfRadius = hull.Has<SpaceRadius>() ? hull.Get<SpaceRadius>().Meters : 0f;
            var targetRadius = order.Target.Has<SpaceRadius>() ? order.Target.Get<SpaceRadius>().Meters : 0f;
            var aimYaw = hull.Get<SpaceYaw>().Degrees + aim.OffsetDegrees;
            var shot = SpaceShotMath.Evaluate(
                hull.Get<SpacePosition>().Value,
                order.Target.Get<SpacePosition>().Value,
                selfRadius,
                targetRadius,
                aimYaw,
                cycle.RangeMeters);

            if (shot.Miss != SpaceShotMiss.None || shot.Chance <= 0f)
                UnityEngine.Debug.Log($"[Space] Weapon {mount.SlotIndex} missed. Gap {shot.SurfaceMeters:0.#} m, error {shot.ErrorDegrees:0.#} deg, {MissLabel(shot.Miss)}.");
            else if (UnityEngine.Random.value > shot.Chance)
                UnityEngine.Debug.Log($"[Space] Weapon {mount.SlotIndex} missed the roll. Gap {shot.SurfaceMeters:0.#} m, chance {shot.Chance:0.###}.");
            else
            {
                var hit = _world.NewEntity();
                hit.Get<SpaceShotHit>() = new SpaceShotHit
                {
                    Target = order.Target,
                    SlotIndex = mount.SlotIndex,
                    Aim = shot.Aim,
                    DistanceQuality = shot.DistanceQuality,
                    CritChanceMilli = cycle.CritChanceMilli,
                    Charge = charge
                };
            }

            if (emptied)
                BeginReload(mount.SlotIndex, ref cycle);
        }

        private static void TickReload(int slotIndex, ref SpaceWeaponCycle cycle, float deltaSeconds)
        {
            cycle.ReloadLeft -= deltaSeconds;
            if (cycle.ReloadLeft > 0f)
                return;

            cycle.Reloading = false;
            cycle.ReloadLeft = 0f;
            cycle.CooldownLeft = 0f;
            cycle.ShotsLeft = cycle.MagazineCount;
            UnityEngine.Debug.Log($"[Space] Weapon {slotIndex} reloaded. {cycle.ShotsLeft} shots.");
        }

        private static void BeginReload(int slotIndex, ref SpaceWeaponCycle cycle)
        {
            if (cycle.ReloadSeconds <= 0f)
            {
                cycle.Reloading = false;
                cycle.ShotsLeft = cycle.MagazineCount;
                return;
            }

            cycle.Reloading = true;
            cycle.ReloadLeft = cycle.ReloadSeconds;
            cycle.CooldownLeft = 0f;
            UnityEngine.Debug.Log($"[Space] Weapon {slotIndex} reloading for {cycle.ReloadSeconds:0.#} s.");
        }

        private static string MissLabel(SpaceShotMiss miss)
        {
            switch (miss)
            {
                case SpaceShotMiss.Behind: return "target is behind the barrel";
                case SpaceShotMiss.OutsideSilhouette: return "outside the target radius";
                case SpaceShotMiss.BeyondRange: return "beyond two ranges";
                default: return "no hit chance";
            }
        }
    }
}
