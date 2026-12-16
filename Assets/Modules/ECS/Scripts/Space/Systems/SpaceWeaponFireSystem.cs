using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using Modules.Space.Scripts.Implementation.Session;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Spends the magazine and the reload, then resolves one hitscan shot.
    /// A hit becomes a <see cref="SpaceShotHit"/> for the damage system. This system does not change hit points.
    /// </summary>
    public sealed class SpaceWeaponFireSystem : IEcsRunSystem
    {
        private readonly SpaceWeaponSupply _supply;
        private readonly EcsWorld _world = null;
        private readonly EcsFilter<SpaceClock> _clocks = null;
        private readonly EcsFilter<SpaceWeapon, SpaceWeaponMount, SpaceWeaponAim, SpaceWeaponOrder, SpaceWeaponCycle, SpaceCharge> _weapons = null;
        private readonly List<int> _finished = new List<int>();

        public SpaceWeaponFireSystem(SpaceWeaponSupply supply)
        {
            _supply = supply;
        }

        public void Run()
        {
            if (!SpaceClockRead.TryGetDelta(_clocks, out var deltaSeconds))
                return;

            _finished.Clear();
            foreach (var index in _weapons)
            {
                ref var mount = ref _weapons.Get2(index);
                ref var aim = ref _weapons.Get3(index);
                ref var order = ref _weapons.Get4(index);
                ref var cycle = ref _weapons.Get5(index);
                ref var charge = ref _weapons.Get6(index);
                if (mount.Hull.IsAlive() && mount.Hull.Has<SpaceDestroyed>())
                {
                    order.HasTarget = false;
                    if (cycle.Reloading || cycle.ManualReload)
                    {
                        cycle.Reloading = false;
                        cycle.ReloadLeft = 0f;
                        cycle.ManualReload = false;
                        cycle.PendingAmmoId = null;
                        cycle.CooldownLeft = 0f;
                    }

                    continue;
                }

                if (cycle.Reloading)
                {
                    if (TickReload(ref cycle, deltaSeconds))
                        _finished.Add(index);
                    continue;
                }

                if (cycle.CooldownLeft > 0f)
                {
                    cycle.CooldownLeft -= deltaSeconds;
                    if (cycle.CooldownLeft > 0f)
                        continue;

                    cycle.CooldownLeft = 0f;
                }

                if (!order.HasTarget || cycle.ShotsPerSecond <= 0f || cycle.MagazineCount <= 0)
                    continue;

                if (!mount.Hull.IsAlive() || !mount.Hull.Has<SpacePosition>() || !mount.Hull.Has<SpaceYaw>())
                    continue;

                if (!order.Target.IsAlive() || !order.Target.Has<SpacePosition>())
                {
                    order.HasTarget = false;
                    continue;
                }

                if (cycle.ShotsLeft <= 0 || !charge.Loaded)
                {
                    TryBeginReload(mount.SlotIndex, ref cycle, ref charge);
                    continue;
                }

                Fire(mount, aim, order, ref cycle, ref charge);
            }

            FinishReady();
        }

        private void FinishReady()
        {
            _finished.Sort((left, right) => _weapons.Get2(left).SlotIndex.CompareTo(_weapons.Get2(right).SlotIndex));
            for (var i = 0; i < _finished.Count; i++)
            {
                var index = _finished[i];
                ref var cycle = ref _weapons.Get5(index);
                ref var charge = ref _weapons.Get6(index);
                FinishReload(_weapons.Get2(index).SlotIndex, ref cycle, ref charge);
            }
        }

        private void Fire(SpaceWeaponMount mount, SpaceWeaponAim aim, SpaceWeaponOrder order, ref SpaceWeaponCycle cycle, ref SpaceCharge charge)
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

            if (shot.Miss == SpaceShotMiss.None && shot.Chance > 0f)
            {
                var roll = UnityEngine.Random.value;
                if (roll <= shot.Chance)
                {
                    var hit = _world.NewEntity();
                    hit.Get<SpaceShotHit>() = new SpaceShotHit
                    {
                        Source = mount.Hull,
                        Target = order.Target,
                        SlotIndex = mount.SlotIndex,
                        Aim = shot.Aim,
                        RangeFactor = shot.RangeFactor,
                        DistanceQuality = shot.DistanceQuality,
                        SurfaceMeters = shot.SurfaceMeters,
                        ErrorDegrees = shot.ErrorDegrees,
                        RangeMeters = cycle.RangeMeters,
                        CritChanceMilli = cycle.CritChanceMilli,
                        Charge = charge
                    };
                }
#if UNITY_EDITOR
                else
                    SpaceShotLog.Miss(mount.Hull, mount.SlotIndex, order.Target, shot, cycle.RangeMeters, true, roll);
#endif
            }
#if UNITY_EDITOR
            else
                SpaceShotLog.Miss(mount.Hull, mount.SlotIndex, order.Target, shot, cycle.RangeMeters, false, 0f);
#endif

            if (emptied)
                TryBeginReload(mount.SlotIndex, ref cycle, ref charge);
        }

        private static bool TickReload(ref SpaceWeaponCycle cycle, float deltaSeconds)
        {
            cycle.ReloadLeft -= deltaSeconds;
            return cycle.ReloadLeft <= 0f;
        }

        private void FinishReload(int slotIndex, ref SpaceWeaponCycle cycle, ref SpaceCharge charge)
        {
            cycle.Reloading = false;
            cycle.ReloadLeft = 0f;
            cycle.CooldownLeft = 0f;
            if (cycle.LocalMagazine)
            {
                cycle.ManualReload = false;
                cycle.PendingAmmoId = null;
                cycle.ShotsLeft = cycle.MagazineCount > 0 ? cycle.MagazineCount : 0;
                cycle.OutOfAmmo = cycle.ShotsLeft <= 0;
                return;
            }

            if (cycle.ManualReload)
            {
                FinishManualReload(slotIndex, ref cycle, ref charge);
                return;
            }

            if (_supply == null || !_supply.TryTakeAmmo(cycle.AmmoId, cycle.AmmoType, cycle.AmmoSize, cycle.MagazineCount, out var ammoId, out var count))
            {
                cycle.ShotsLeft = 0;
                cycle.OutOfAmmo = true;
                charge.Loaded = false;
#if UNITY_EDITOR
                UnityEngine.Debug.Log($"[Space] Weapon {slotIndex} reload failed. Cargo has no matching charge.");
#endif
                return;
            }

            cycle.AmmoId = ammoId;
            cycle.ShotsLeft = count;
            cycle.OutOfAmmo = false;
            _supply.TryStoreWeaponLoad(slotIndex, ammoId, count);
            if (_supply.TryGetAmmo(ammoId, out var ammo))
                charge = SpaceCombatSpawn.CopyCharge(ammo);
#if UNITY_EDITOR
            UnityEngine.Debug.Log($"[Space] Weapon {slotIndex} reloaded {count} of {ammoId}.");
#endif
        }

        private void FinishManualReload(int slotIndex, ref SpaceWeaponCycle cycle, ref SpaceCharge charge)
        {
            var chosen = cycle.PendingAmmoId;
            cycle.ManualReload = false;
            cycle.PendingAmmoId = null;
            var switching = !string.IsNullOrEmpty(chosen) && chosen != cycle.AmmoId;
            if (switching && cycle.ShotsLeft > 0 && !string.IsNullOrEmpty(cycle.AmmoId))
            {
                if (_supply == null || !_supply.TryReturnAmmo(cycle.AmmoId, cycle.ShotsLeft))
                {
#if UNITY_EDITOR
                    UnityEngine.Debug.Log($"[Space] Weapon {slotIndex} reload kept {cycle.AmmoId}. Cargo has no room for the old charge.");
#endif
                    return;
                }

                _supply.TryStoreWeaponLoad(slotIndex, null, 0);
                cycle.ShotsLeft = 0;
                cycle.AmmoId = null;
                charge.Loaded = false;
            }

            var need = cycle.MagazineCount - cycle.ShotsLeft;
            if (need <= 0 || _supply == null || string.IsNullOrEmpty(chosen)
                || !_supply.TryTakeExactAmmo(chosen, cycle.AmmoType, cycle.AmmoSize, need, out var taken))
            {
                if (cycle.ShotsLeft <= 0)
                {
                    cycle.OutOfAmmo = true;
                    charge.Loaded = false;
#if UNITY_EDITOR
                    UnityEngine.Debug.Log($"[Space] Weapon {slotIndex} reload failed. Cargo has no matching charge.");
#endif
                }
                else if (_supply != null)
                    _supply.TryStoreWeaponLoad(slotIndex, cycle.AmmoId, cycle.ShotsLeft);

                return;
            }

            cycle.AmmoId = chosen;
            cycle.ShotsLeft += taken;
            cycle.OutOfAmmo = false;
            if (_supply.TryGetAmmo(chosen, out var ammo))
                charge = SpaceCombatSpawn.CopyCharge(ammo);
            _supply.TryStoreWeaponLoad(slotIndex, chosen, cycle.ShotsLeft);
#if UNITY_EDITOR
            UnityEngine.Debug.Log($"[Space] Weapon {slotIndex} reloaded {cycle.ShotsLeft} of {chosen}.");
#endif
        }

        private void TryBeginReload(int slotIndex, ref SpaceWeaponCycle cycle, ref SpaceCharge charge)
        {
            if (cycle.LocalMagazine)
            {
                if (cycle.MagazineCount <= 0)
                    return;

                if (cycle.ReloadSeconds <= 0f)
                {
                    FinishReload(slotIndex, ref cycle, ref charge);
                    return;
                }

                BeginReload(slotIndex, ref cycle);
                return;
            }

            if (cycle.MagazineCount <= 0 || _supply == null || !_supply.HasAmmo(cycle.AmmoId, cycle.AmmoType, cycle.AmmoSize))
            {
                if (!cycle.OutOfAmmo)
                {
                    cycle.OutOfAmmo = true;
                    charge.Loaded = false;
#if UNITY_EDITOR
                    UnityEngine.Debug.Log($"[Space] Weapon {slotIndex} reload failed. Cargo has no matching charge.");
#endif
                }

                return;
            }

            cycle.OutOfAmmo = false;
            if (cycle.ReloadSeconds <= 0f)
            {
                FinishReload(slotIndex, ref cycle, ref charge);
                return;
            }

            BeginReload(slotIndex, ref cycle);
        }

        private static void BeginReload(int slotIndex, ref SpaceWeaponCycle cycle)
        {
            cycle.Reloading = true;
            cycle.ReloadLeft = cycle.ReloadSeconds;
            cycle.CooldownLeft = 0f;
            cycle.ManualReload = false;
            cycle.PendingAmmoId = null;
#if UNITY_EDITOR
            UnityEngine.Debug.Log($"[Space] Weapon {slotIndex} reloading for {cycle.ReloadSeconds:0.#} s.");
#endif
        }
    }
}
