using System;
using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using Modules.ECS.Scripts.Space.Systems;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;
using Modules.Utils.Scripts.Components;
using UnityEngine;
using Zenject.Scripts.Factories;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Keeps the sector world alive after the startup scene unloads.
    /// </summary>
    public sealed class SpaceSessionHost : MonoBehaviour
    {
        private SpaceSessionController _session;
        private SpaceWreckService _wrecks;
        private SpaceStateManager _profile;
        private SpaceDefinitionsManager _definitions;
        private Transform _playerShip;
        private readonly List<GameObject> _spawnedObjects = new List<GameObject>();
        private EcsEntity[] _entityBuffer;

        public bool Paused => _session != null && _session.Paused;

        public void SetPaused(bool paused)
        {
            if (_session == null)
                return;

            _session.SetPaused(paused);
        }

        public bool TrySetMoveTarget(string markerKey)
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Move target was not set. The sector world is not running.");
                return false;
            }

            if (RejectDestroyedActor(world))
                return false;

            if (string.IsNullOrEmpty(markerKey) || !TryFindMarker(world, markerKey, out var target))
            {
                UnityEngine.Debug.LogError($"[Space] Move target was not set. Marker '{markerKey}' was not found.");
                return false;
            }

            if (!target.Has<SpacePosition>())
            {
                UnityEngine.Debug.LogError($"[Space] Move target was not set. Marker '{markerKey}' has no position.");
                return false;
            }

            var targetPosition = target.Get<SpacePosition>().Value;
            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpacePlayerHull>() || !entity.Has<SpacePosition>())
                    continue;

                if (entity.Equals(target))
                {
                    UnityEngine.Debug.LogError("[Space] Move target was not set. The player hull cannot fly to itself.");
                    return false;
                }

                ref var bodyPosition = ref entity.Get<SpacePosition>();
                ClearHold(entity);
                entity.Get<SpaceMoveTarget>() = new SpaceMoveTarget { Target = target };
                if (!SpaceBearing.TryDegrees(bodyPosition.Value, targetPosition, out var degrees))
                    degrees = entity.Has<SpaceYaw>() ? entity.Get<SpaceYaw>().Degrees : 0f;

                entity.Get<SpaceDesiredYaw>() = new SpaceDesiredYaw { Degrees = degrees };
                UnityEngine.Debug.Log($"[Space] Player move target set to '{markerKey}'.");
                return true;
            }

            UnityEngine.Debug.LogError("[Space] Move target was not set. The player hull entity is missing.");
            return false;
        }

        public bool TryLoot(string markerKey)
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Loot was not opened. The sector world is not running.");
                return false;
            }

            if (RejectDestroyedActor(world))
                return false;

            var settings = _definitions != null ? _definitions.LootSettings : null;
            if (settings == null || !settings.IsUsable())
            {
                UnityEngine.Debug.LogError("[Space] Loot was not opened. Loot range is missing.");
                return false;
            }

            if (string.IsNullOrEmpty(markerKey) || !TryFindMarker(world, markerKey, out var target) || !target.Has<SpacePosition>())
            {
                UnityEngine.Debug.LogError($"[Space] Loot was not opened. Marker '{markerKey}' was not found.");
                return false;
            }

            if (!CanLoot(target))
            {
                UnityEngine.Debug.LogError($"[Space] Loot was not opened. Marker '{markerKey}' is not a wreck or container.");
                return false;
            }

            if (!TryFindPlayer(world, out var player) || !player.Has<SpacePosition>())
            {
                UnityEngine.Debug.LogError("[Space] Loot was not opened. The player hull entity is missing.");
                return false;
            }

            var gap = SurfaceGap(player, target);
            if (gap > settings.LootMeters)
                return TrySetMoveTarget(markerKey);

            if (_wrecks == null)
            {
                UnityEngine.Debug.LogError("[Space] Loot was not opened. The wreck service is missing.");
                return false;
            }

            return _wrecks.TryOpen(markerKey);
        }

        public bool TryStopPlayer()
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Player was not stopped. The sector world is not running.");
                return false;
            }

            if (RejectDestroyedActor(world))
                return false;

            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpacePlayerHull>())
                    continue;

                if (entity.Has<SpaceYaw>())
                    entity.Get<SpaceDesiredYaw>() = new SpaceDesiredYaw { Degrees = entity.Get<SpaceYaw>().Degrees };

                ClearHold(entity);
                var speed = entity.Has<SpaceMotion>() ? entity.Get<SpaceMotion>().MetersPerSecond : 0f;
                if (speed > 0.0001f)
                    entity.Get<SpaceMoveTarget>() = new SpaceMoveTarget();
                else if (entity.Has<SpaceMoveTarget>())
                    entity.Del<SpaceMoveTarget>();

                UnityEngine.Debug.Log("[Space] Player route cleared. Speed will fall off by inertia.");
                return true;
            }

            UnityEngine.Debug.LogError("[Space] Player was not stopped. The player hull entity is missing.");
            return false;
        }

        public bool TryHoldPosition()
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Position was not held. The sector world is not running.");
                return false;
            }

            if (RejectDestroyedActor(world))
                return false;

            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpacePlayerHull>())
                    continue;

                if (entity.Has<SpaceYaw>())
                    entity.Get<SpaceDesiredYaw>() = new SpaceDesiredYaw { Degrees = entity.Get<SpaceYaw>().Degrees };

                if (entity.Has<SpaceMoveTarget>())
                    entity.Del<SpaceMoveTarget>();

                entity.Get<SpaceHoldPosition>() = new SpaceHoldPosition();
                UnityEngine.Debug.Log("[Space] Player is holding position. Speed will fall off by inertia.");
                return true;
            }

            UnityEngine.Debug.LogError("[Space] Position was not held. The player hull entity is missing.");
            return false;
        }

        public bool TrySetOrbit(string markerKey, float gapMeters)
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Orbit was not set. The sector world is not running.");
                return false;
            }

            if (RejectDestroyedActor(world))
                return false;

            if (string.IsNullOrEmpty(markerKey) || !TryFindMarker(world, markerKey, out var target))
            {
                UnityEngine.Debug.LogError($"[Space] Orbit was not set. Marker '{markerKey}' was not found.");
                return false;
            }

            if (!target.Has<SpacePosition>())
            {
                UnityEngine.Debug.LogError($"[Space] Orbit was not set. Marker '{markerKey}' has no position.");
                return false;
            }

            if (target.Has<SpacePlayerHull>())
            {
                UnityEngine.Debug.LogError("[Space] Orbit was not set. The player hull cannot orbit itself.");
                return false;
            }

            var targetPosition = target.Get<SpacePosition>().Value;
            var targetRadius = target.Has<SpaceRadius>() ? target.Get<SpaceRadius>().Meters : 0f;
            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpacePlayerHull>() || !entity.Has<SpacePosition>())
                    continue;

                if (entity.Equals(target))
                {
                    UnityEngine.Debug.LogError("[Space] Orbit was not set. The player hull cannot orbit itself.");
                    return false;
                }

                ref var bodyPosition = ref entity.Get<SpacePosition>();
                var yaw = entity.Has<SpaceYaw>() ? entity.Get<SpaceYaw>().Degrees : 0f;
                var selfRadius = entity.Has<SpaceRadius>() ? entity.Get<SpaceRadius>().Meters : 0f;
                var gap = SpaceOrbitHeading.SurfaceGap(gapMeters);
                var turnDegrees = entity.Has<SpaceTurnRate>() ? entity.Get<SpaceTurnRate>().DegreesPerSecond : 0f;
                var maxSpeed = entity.Has<SpaceMotion>() ? entity.Get<SpaceMotion>().MaxMetersPerSecond : 0f;
                var clockwise = SpaceOrbitHeading.PickClockwise(bodyPosition.Value, targetPosition, yaw);
                ClearHold(entity);
                entity.Get<SpaceMoveTarget>() = new SpaceMoveTarget
                {
                    Target = target,
                    StandoffMeters = gap,
                    Orbit = true,
                    OrbitClockwise = clockwise
                };

                var orbitRadius = SpaceOrbitHeading.ResolveRadius(selfRadius, targetRadius, gap, turnDegrees, maxSpeed);
                if (!SpaceOrbitHeading.TryDegrees(bodyPosition.Value, targetPosition, clockwise, orbitRadius, out var degrees)
                    && !SpaceBearing.TryDegrees(bodyPosition.Value, targetPosition, out degrees))
                    degrees = yaw;

                entity.Get<SpaceDesiredYaw>() = new SpaceDesiredYaw { Degrees = degrees };
                UnityEngine.Debug.Log($"[Space] Player orbit set to '{markerKey}'. Surface gap {gap} m, center distance {orbitRadius} m.");
                return true;
            }

            UnityEngine.Debug.LogError("[Space] Orbit was not set. The player hull entity is missing.");
            return false;
        }

        public bool TrySpawnPracticeTarget()
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Practice target was not created. The sector world is not running.");
                return false;
            }

            if (TryFindMarker(world, SpaceCombatSpawn.PracticeMarkerKey, out _))
            {
                UnityEngine.Debug.LogError("[Space] Practice target was not created. One is already in the sector.");
                return false;
            }

            if (!TryFindPlayer(world, out var player))
            {
                UnityEngine.Debug.LogError("[Space] Practice target was not created. The player hull entity is missing.");
                return false;
            }

            if (_definitions == null || !_definitions.TryGetNonPlayerCharacter(SpaceCombatSpawn.PracticeNonPlayerCharacterId, out var nonPlayer))
            {
                UnityEngine.Debug.LogError("[Space] Practice target was not created. Non-player character 'practice' is missing.");
                return false;
            }

            if (!SpaceCombatSpawn.TrySpawnPractice(world, player, _definitions, nonPlayer, out var view))
                return false;

            if (view != null)
                _spawnedObjects.Add(view.gameObject);

            return true;
        }

        public bool TryAttackPracticeTarget()
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Attack was not set. The sector world is not running.");
                return false;
            }

            if (RejectDestroyedActor(world))
                return false;

            if (!TryFindMarker(world, SpaceCombatSpawn.PracticeMarkerKey, out var target))
            {
                UnityEngine.Debug.LogError("[Space] Attack was not set. The practice target is missing.");
                return false;
            }

            var aimed = 0;
            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpaceWeapon>() || !entity.Has<SpaceWeaponMount>() || !entity.Has<SpaceWeaponOrder>())
                    continue;

                var mount = entity.Get<SpaceWeaponMount>();
                if (!mount.Hull.IsAlive() || !mount.Hull.Has<SpacePlayerHull>())
                    continue;

                entity.Get<SpaceWeaponOrder>() = new SpaceWeaponOrder
                {
                    Target = target,
                    HasTarget = true
                };
                aimed++;
            }

            if (aimed == 0)
            {
                UnityEngine.Debug.LogError("[Space] Attack was not set. The player hull has no fitted weapon.");
                return false;
            }

            UnityEngine.Debug.Log($"[Space] Practice target assigned to {aimed} weapon(s).");
            return TryAttackOrbit(SpaceCombatSpawn.PracticeMarkerKey);
        }

        public bool TryZeroPracticeHull()
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Practice hull was not zeroed. The sector world is not running.");
                return false;
            }

            if (!TryFindMarker(world, SpaceCombatSpawn.PracticeMarkerKey, out var target) || !target.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Practice hull was not zeroed. The practice target is missing.");
                return false;
            }

            if (target.Has<SpacePlayerHull>())
            {
                UnityEngine.Debug.LogError("[Space] Practice hull was not zeroed. The marker is the player hull.");
                return false;
            }

            if (!target.Has<SpaceHullPoints>())
            {
                UnityEngine.Debug.LogError("[Space] Practice hull was not zeroed. The practice target has no hull.");
                return false;
            }

            if (target.Has<SpaceDestroyed>())
            {
                UnityEngine.Debug.LogError("[Space] Practice hull was not zeroed. The practice target is already destroyed.");
                return false;
            }

            ref var points = ref target.Get<SpaceHullPoints>();
            points.Hull = 0f;
            target.Get<SpaceDestroyed>();
            if (target.Has<SpaceYaw>())
                target.Get<SpaceDesiredYaw>() = new SpaceDesiredYaw { Degrees = target.Get<SpaceYaw>().Degrees };

            if (target.Has<SpaceHoldPosition>())
                target.Del<SpaceHoldPosition>();

            if (target.Has<SpaceMoveTarget>())
                target.Del<SpaceMoveTarget>();

            ClearPracticeGuns(world, target);
            UnityEngine.Debug.Log("[Space] Practice hull set to 0.");
            return true;
        }

        public bool TryAttack(string markerKey, int slotIndex)
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
            {
                UnityEngine.Debug.LogError("[Space] Attack was not set. The sector world is not running.");
                return false;
            }

            if (RejectDestroyedActor(world))
                return false;

            if (string.IsNullOrEmpty(markerKey) || !TryFindMarker(world, markerKey, out var target) || target.Has<SpacePlayerHull>())
            {
                UnityEngine.Debug.LogError("[Space] Attack was not set. The target is missing.");
                return false;
            }

            return AimPlayerWeapon(world, target, slotIndex);
        }

        public bool IsWeaponAttacking(int slotIndex, string markerKey)
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive() || slotIndex < 0 || string.IsNullOrEmpty(markerKey))
                return false;

            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpaceWeaponMount>() || !entity.Has<SpaceWeaponOrder>())
                    continue;

                var mount = entity.Get<SpaceWeaponMount>();
                if (mount.SlotIndex != slotIndex || !mount.Hull.IsAlive() || !mount.Hull.Has<SpacePlayerHull>())
                    continue;

                var order = entity.Get<SpaceWeaponOrder>();
                return order.HasTarget
                    && order.Target.IsAlive()
                    && order.Target.Has<SpaceMarkerKey>()
                    && order.Target.Get<SpaceMarkerKey>().Value == markerKey;
            }

            return false;
        }

        public bool TryClearAttack(int slotIndex)
        {
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive() || slotIndex < 0)
                return false;

            if (RejectDestroyedActor(world))
                return false;

            var cleared = SetPlayerWeaponOrders(world, default, false, slotIndex, false);
            if (cleared == 0)
            {
                UnityEngine.Debug.Log($"[Space] Attack was not cleared. Socket {slotIndex} has no gun.");
                return false;
            }

            UnityEngine.Debug.Log($"[Space] Attack cleared on socket {slotIndex}.");
            return true;
        }

        public bool TryCancelAllOrders()
        {
            var world = _session != null ? _session.World : null;
            if (world != null && world.IsAlive() && RejectDestroyedActor(world))
                return false;

            var stopped = TryStopPlayer();
            if (world == null || !world.IsAlive())
                return stopped;

            var cleared = SetPlayerWeaponOrders(world, default, false, -1, true);
            UnityEngine.Debug.Log($"[Space] All orders cleared. Weapons reset: {cleared}.");
            return stopped || cleared > 0;
        }

        public bool TryReloadWeapons(int slotIndex)
        {
            var world = _session != null ? _session.World : null;
            var ship = _profile != null && _profile.Profile != null ? _profile.Profile.ActiveShip() : null;
            if (world == null || !world.IsAlive() || ship == null || _definitions == null)
            {
                UnityEngine.Debug.LogError("[Space] Reload was not started. The sector world is not running.");
                return false;
            }

            if (RejectDestroyedActor(world))
                return false;

            if (slotIndex < 0)
            {
                UnityEngine.Debug.LogError("[Space] Reload was not started. The button is not tied to a gun.");
                return false;
            }

            var weapons = new System.Collections.Generic.List<EcsEntity>();
            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpaceWeaponMount>() || !entity.Has<SpaceWeaponCycle>())
                    continue;

                var mount = entity.Get<SpaceWeaponMount>();
                if (!mount.Hull.IsAlive() || !mount.Hull.Has<SpacePlayerHull>() || mount.SlotIndex != slotIndex)
                    continue;

                weapons.Add(entity);
            }

            weapons.Sort((left, right) => left.Get<SpaceWeaponMount>().SlotIndex.CompareTo(right.Get<SpaceWeaponMount>().SlotIndex));
            var reservedIds = new List<string>();
            var reservedCounts = new List<int>();
            var started = 0;
            for (var i = 0; i < weapons.Count; i++)
            {
                var entity = weapons[i];
                ref var cycle = ref entity.Get<SpaceWeaponCycle>();
                if (!SpaceCargo.TryChooseReloadAmmo(ship, _definitions, cycle.AmmoType, cycle.AmmoSize, cycle.AmmoId, reservedIds, reservedCounts, out var chosen))
                    continue;

                if (chosen == cycle.AmmoId && cycle.ShotsLeft >= cycle.MagazineCount && cycle.MagazineCount > 0)
                    continue;

                var need = chosen == cycle.AmmoId ? cycle.MagazineCount - cycle.ShotsLeft : cycle.MagazineCount;
                var available = SpaceCargo.AmmoCount(ship, _definitions, cycle.AmmoType, cycle.AmmoSize, chosen);
                for (var reserve = 0; reserve < reservedIds.Count; reserve++)
                {
                    if (reservedIds[reserve] == chosen)
                        available -= reservedCounts[reserve];
                }

                var take = need < available ? need : available;
                if (take <= 0)
                    continue;

                reservedIds.Add(chosen);
                reservedCounts.Add(take);
                cycle.PendingAmmoId = chosen;
                cycle.ManualReload = true;
                cycle.OutOfAmmo = false;
                cycle.Reloading = true;
                cycle.ReloadLeft = cycle.ReloadSeconds > 0f ? cycle.ReloadSeconds : 0f;
                cycle.CooldownLeft = 0f;
                started++;
#if UNITY_EDITOR
                UnityEngine.Debug.Log($"[Space] Weapon {entity.Get<SpaceWeaponMount>().SlotIndex} reloading {chosen} for {cycle.ReloadLeft:0.#} s.");
#endif
            }

            if (started == 0)
                UnityEngine.Debug.Log("[Space] Reload changed nothing.");

            return started > 0;
        }

        public bool TryAttackOrbit(string markerKey)
        {
            var ship = _profile != null && _profile.Profile != null ? _profile.Profile.ActiveShip() : null;
            if (!SpaceFittedStats.TryAttackGap(_definitions, ship, out var gap))
            {
                UnityEngine.Debug.Log("[Space] Attack orbit was not set. The ship has no fitted weapon.");
                return false;
            }

            return TrySetOrbit(markerKey, gap);
        }

        private bool AimPlayerWeapon(EcsWorld world, EcsEntity target, int slotIndex)
        {
            if (slotIndex < 0)
            {
                UnityEngine.Debug.LogError("[Space] Attack was not set. The button is not tied to a gun.");
                return false;
            }

            var aimed = SetPlayerWeaponOrders(world, target, true, slotIndex, false);
            if (aimed == 0)
            {
                UnityEngine.Debug.LogError($"[Space] Attack was not set. Socket {slotIndex} has no gun.");
                return false;
            }

            UnityEngine.Debug.Log($"[Space] Socket {slotIndex} is attacking.");
            return true;
        }

        private int SetPlayerWeaponOrders(EcsWorld world, EcsEntity target, bool attack, int slotIndex, bool abortReload)
        {
            var changed = 0;
            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpaceWeaponMount>())
                    continue;

                var mount = entity.Get<SpaceWeaponMount>();
                if (!mount.Hull.IsAlive() || !mount.Hull.Has<SpacePlayerHull>())
                    continue;

                if (slotIndex >= 0 && mount.SlotIndex != slotIndex)
                    continue;

                if (attack)
                {
                    if (!entity.Has<SpaceWeaponOrder>())
                        continue;

                    entity.Get<SpaceWeaponOrder>() = new SpaceWeaponOrder
                    {
                        Target = target,
                        HasTarget = true
                    };
                    changed++;
                }
                else if (entity.Has<SpaceWeaponOrder>())
                {
                    entity.Get<SpaceWeaponOrder>() = new SpaceWeaponOrder();
                    changed++;
                }

                if (!abortReload || !entity.Has<SpaceWeaponCycle>())
                    continue;

                ref var cycle = ref entity.Get<SpaceWeaponCycle>();
                if (!cycle.Reloading && !cycle.ManualReload)
                    continue;

                cycle.Reloading = false;
                cycle.ReloadLeft = 0f;
                cycle.ManualReload = false;
                cycle.PendingAmmoId = null;
                cycle.CooldownLeft = 0f;
                changed++;
            }

            return changed;
        }

        private SpaceHullDef PlayerHull()
        {
            var ship = _profile != null && _profile.Profile != null ? _profile.Profile.ActiveShip() : null;
            if (_definitions == null || ship == null)
                return null;

            return _definitions.TryGetHull(ship.HullId, out var hull) ? hull : null;
        }

        private bool RejectDestroyedActor(EcsWorld world)
        {
            if (!TryFindPlayer(world, out var player) || !player.Has<SpaceDestroyed>())
                return false;

            UnityEngine.Debug.LogError("[Space] Order was not accepted. The hull is destroyed.");
            return true;
        }

        private bool TryFindPlayer(EcsWorld world, out EcsEntity player)
        {
            player = default;
            if (world == null || !world.IsAlive())
                return false;

            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpacePlayerHull>())
                    continue;

                player = entity;
                return true;
            }

            return false;
        }

        private static bool CanLoot(EcsEntity target)
        {
            if (!target.IsAlive() || !target.Has<SpaceBodyType>())
                return false;

            var type = target.Get<SpaceBodyType>().Value;
            return type == SpaceObjectType.Wreck || type == SpaceObjectType.Container;
        }

        private static float SurfaceGap(EcsEntity player, EcsEntity target)
        {
            var center = Vector3.Distance(player.Get<SpacePosition>().Value, target.Get<SpacePosition>().Value);
            var selfRadius = player.Has<SpaceRadius>() ? player.Get<SpaceRadius>().Meters : 0f;
            var targetRadius = target.Has<SpaceRadius>() ? target.Get<SpaceRadius>().Meters : 0f;
            if (selfRadius < 0f)
                selfRadius = 0f;
            if (targetRadius < 0f)
                targetRadius = 0f;

            var gap = center - selfRadius - targetRadius;
            return gap > 0f ? gap : 0f;
        }

        private static void ClearHold(EcsEntity entity)
        {
            if (entity.Has<SpaceHoldPosition>())
                entity.Del<SpaceHoldPosition>();
        }

        private void ClearPracticeGuns(EcsWorld world, EcsEntity hull)
        {
            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var gun = _entityBuffer[i];
                if (!gun.IsAlive() || !gun.Has<SpaceWeaponMount>())
                    continue;

                var mount = gun.Get<SpaceWeaponMount>();
                if (!mount.Hull.IsAlive() || !mount.Hull.Equals(hull))
                    continue;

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

        private bool TryFindMarker(EcsWorld world, string markerKey, out EcsEntity target)
        {
            target = default;
            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpaceMarkerKey>() || entity.Get<SpaceMarkerKey>().Value != markerKey)
                    continue;

                target = entity;
                return true;
            }

            return false;
        }

        public void StartSession(
            Updater updater,
            EcsSystemFactory factory,
            SpaceDefinitionsManager definitions,
            SpaceStateManager state,
            string sectorId)
        {
            _profile = state;
            _definitions = definitions;
            if (_session != null)
                return;

            var loot = new SpaceLootGenerator(definitions, state);
            _wrecks = new SpaceWreckService(definitions, state, _spawnedObjects, loot);
            _session = new SpaceSessionController(updater, factory, new SpaceWeaponSupply(state, definitions), _wrecks);
            _session.Start();
            if (_session.World == null)
                return;

            if (!SpaceSectorLoad.TryGet(definitions, sectorId, out var sector))
            {
                UnityEngine.Debug.LogError($"[Space] Sector '{sectorId}' was not placed. The definition is missing.");
                return;
            }

            _spawnedObjects.AddRange(SpaceSectorBodies.Spawn(_session.World, definitions, sector));
            SpawnPlayerShip(definitions, state, sector);
        }

        private void Update()
        {
            if (_profile == null || !_profile.IsReady || _definitions == null)
                return;

            long nowUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (SpaceStudyClock.IsDue(_profile.Profile, _definitions, nowUnixMs))
                _profile.TryAdvanceQueues(nowUnixMs);
        }

        public void CopyMarkers(List<SpaceMarkerSnapshot> target)
        {
            target.Clear();
            var world = _session != null ? _session.World : null;
            if (world == null || !world.IsAlive())
                return;

            var count = world.GetAllEntities(ref _entityBuffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _entityBuffer[i];
                if (!entity.Has<SpacePosition>() || !entity.Has<SpaceLabel>() || !entity.Has<SpaceMarkerKey>())
                    continue;

                var player = entity.Has<SpacePlayerHull>();
                var ship = entity.Has<SpaceHull>();
                SpaceObjectType objectType;
                SpaceRelation relation;
                if (player || ship)
                {
                    objectType = SpaceObjectType.Ship;
                    relation = player
                        ? SpaceRelation.Player
                        : (entity.Has<SpaceAllegiance>() ? entity.Get<SpaceAllegiance>().Value : SpaceRelation.Neutral);
                }
                else if (entity.Has<SpaceBodyType>())
                {
                    objectType = entity.Get<SpaceBodyType>().Value;
                    relation = SpaceRelation.Neutral;
                }
                else
                {
                    continue;
                }

                if (objectType == SpaceObjectType.Spawn)
                    continue;

                var label = entity.Get<SpaceLabel>().Value;
                var metersPerSecond = 0f;
                var maxMetersPerSecond = 0f;
                if (entity.Has<SpaceMotion>())
                {
                    var motion = entity.Get<SpaceMotion>();
                    metersPerSecond = motion.MetersPerSecond;
                    maxMetersPerSecond = motion.MaxMetersPerSecond;
                }

                var hasShield = entity.Has<SpaceHullPoints>();
                var shield = 0f;
                var shieldMax = 0f;
                if (hasShield)
                {
                    var points = entity.Get<SpaceHullPoints>();
                    shield = points.Shield;
                    shieldMax = points.ShieldMax;
                }

                target.Add(new SpaceMarkerSnapshot
                {
                    TargetId = entity.Get<SpaceMarkerKey>().Value,
                    DefId = label,
                    Ship = ship,
                    Player = player,
                    ObjectType = objectType,
                    Relation = relation,
                    WorldPosition = entity.Get<SpacePosition>().Value,
                    MetersPerSecond = metersPerSecond,
                    MaxMetersPerSecond = maxMetersPerSecond,
                    HasShield = hasShield,
                    Shield = shield,
                    ShieldMax = shieldMax
                });
            }
        }

        private void SpawnPlayerShip(SpaceDefinitionsManager definitions, SpaceStateManager state, SpaceSectorDef sector)
        {
            if (sector == null || !sector.TryPickSpawnPoint(definitions.Objects, out var position, out var yaw))
            {
                UnityEngine.Debug.LogError("[Space] Player ship was not created. Sector has no spawn point.");
                return;
            }

            _playerShip = SpacePlayerShip.Spawn(definitions, state, position, Quaternion.Euler(0f, yaw, 0f));
            if (_playerShip == null)
                return;

            var shipState = state != null && state.Profile != null ? state.Profile.ActiveShip() : null;
            SpaceHullDef hull = null;
            if (definitions != null && shipState != null)
                definitions.TryGetHull(shipState.HullId, out hull);

            var stats = SpaceFittedStats.Build(definitions, state != null ? state.Profile : null, shipState);
            if (stats.EngineSpeed.Base <= 0f)
                UnityEngine.Debug.LogError("[Space] Player hull has no fitted engine. Speed stays at zero.");
            else
                UnityEngine.Debug.Log($"[Space] EngineSpeed base {stats.EngineSpeed.Base} milli {stats.EngineSpeed.Milli} value {stats.EngineSpeed.Value}.");

            SpaceSectorBodies.AttachPlayer(
                _session.World,
                _playerShip,
                hull,
                stats.EngineSpeed.Value,
                stats.Inertia.Value,
                stats.Maneuverability.Value,
                position,
                yaw);

            if (TryFindPlayer(_session.World, out var playerEntity))
                SpaceCombatSpawn.Attach(_session.World, playerEntity, definitions, state, shipState, stats, hull);

            var camera = Camera.main;
            if (camera == null)
            {
                UnityEngine.Debug.LogError("[Space] Player ship has no camera to orbit.");
                return;
            }

            var orbit = camera.GetComponent<SpaceOrbitCamera>();
            if (orbit == null)
                orbit = camera.gameObject.AddComponent<SpaceOrbitCamera>();

            var settings = definitions != null ? definitions.CameraSettings : null;
            var shipDistance = ReadShipCameraDistance(definitions, state);
            orbit.Follow(_playerShip, settings, SpaceCameraOrigin.Space, shipDistance);
            if (_wrecks != null)
                _wrecks.BindCamera(orbit);
        }

        private static float ReadShipCameraDistance(SpaceDefinitionsManager definitions, SpaceStateManager state)
        {
            if (definitions == null || state == null || state.Profile == null)
                return 0f;

            var ship = state.Profile != null ? state.Profile.ActiveShip() : null;
            return ship != null && definitions.TryGetHull(ship.HullId, out var hull) ? hull.CameraDistance : 0f;
        }

        private void OnDestroy()
        {
            _session?.Dispose();
            _session = null;

            if (_playerShip != null)
                Destroy(_playerShip.gameObject);

            _playerShip = null;

            for (var i = 0; i < _spawnedObjects.Count; i++)
            {
                if (_spawnedObjects[i] != null)
                    Destroy(_spawnedObjects[i]);
            }

            _spawnedObjects.Clear();
        }
    }
}
