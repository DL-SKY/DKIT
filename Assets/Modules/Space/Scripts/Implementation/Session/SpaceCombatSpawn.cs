using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using Modules.ECS.Scripts.Space.Systems;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Copies fitted guns and hit-point pools into the sector world.
    /// Also spawns the cheat target that orbits the player and shoots. Shield delay and rate are copied here and refilled in flight.
    /// </summary>
    public static class SpaceCombatSpawn
    {
        public const string PracticeNonPlayerCharacterId = "practice";
        public const string PracticeMarkerKey = "practice";
        public const string PracticeObjectName = "PracticeTarget";
        public const float PracticeStandoffMeters = 150f;

        public static void Attach(
            EcsWorld world,
            EcsEntity player,
            SpaceDefinitionsManager definitions,
            SpaceStateManager state,
            SpacePlayerShipState ship,
            SpaceFittedStats stats,
            SpaceHullDef hull)
        {
            if (world == null || !player.IsAlive())
                return;

            var defense = default(SpaceDefense);
            if (hull != null)
                AddHullModifiers(ref defense, hull.DamageModifiers);

            AddFittedShields(ref defense, definitions, ship);
            var shield = NonNegative(stats != null ? stats.Shield.Value : 0f);
            var delaySeconds = stats != null ? DelaySeconds(stats.ShieldRechargeDelay.Value) : 0f;
            var rechargeRate = stats != null ? NonNegative(stats.ShieldRechargeRate.Value) : 0f;
            var hullPoints = NonNegative(stats != null ? stats.HullStrength.Value : 0f);
            player.Get<SpaceHullPoints>() = new SpaceHullPoints
            {
                Shield = shield,
                ShieldMax = shield,
                Hull = hullPoints,
                HullMax = hullPoints
            };
            CopyShieldRecharge(player, shield, delaySeconds, rechargeRate);
            player.Get<SpaceDefense>() = defense;
            if (hull != null)
                player.Get<SpaceHullSize>() = new SpaceHullSize { Value = hull.SizeType };

            UnityEngine.Debug.Log($"[Space] Hull pools. Shield {shield}, delay {delaySeconds} s, recharge {rechargeRate}/s, hull {hullPoints}.");
            MountWeapons(world, player, definitions, state, ship, stats);
        }

        public static bool TrySpawnPractice(EcsWorld world, EcsEntity player, SpaceDefinitionsManager definitions, SpaceNonPlayerCharacterDef nonPlayer, out Transform view)
        {
            view = null;
            if (world == null || definitions == null || !player.IsAlive() || !player.Has<SpacePosition>())
            {
                UnityEngine.Debug.LogError("[Space] Practice target was not created. Player hull is missing.");
                return false;
            }

            if (!SpaceNonPlayerCharacterFit.TryResolve(definitions, nonPlayer, out var ship, out var stats) || !definitions.TryGetHull(nonPlayer.HullId, out var hull) || hull == null)
            {
                UnityEngine.Debug.LogError("[Space] Practice target was not created. Non-player character '" + (nonPlayer != null ? nonPlayer.Id : "none") + "' is not usable.");
                return false;
            }

            var playerPosition = player.Get<SpacePosition>().Value;
            var playerYaw = player.Has<SpaceYaw>() ? player.Get<SpaceYaw>().Degrees : 0f;
            var playerRadius = player.Has<SpaceRadius>() ? player.Get<SpaceRadius>().Meters : 0f;
            var selfRadius = hull.Radius > 0f ? hull.Radius : 0f;
            var turn = NonNegative(stats.Maneuverability.Value);
            var maxSpeed = NonNegative(stats.EngineSpeed.Value);
            var centerDistance = PracticeStandoffMeters + selfRadius + playerRadius;
            var spawnAt = playerPosition + Quaternion.Euler(0f, playerYaw, 0f) * Vector3.forward * centerDistance;
            if (!SpaceBearing.TryDegrees(spawnAt, playerPosition, out var yaw))
                yaw = playerYaw + 180f;

            var clockwise = SpaceOrbitHeading.PickClockwise(spawnAt, playerPosition, yaw);
            var orbitRadius = SpaceOrbitHeading.ResolveRadius(
                selfRadius,
                playerRadius,
                PracticeStandoffMeters,
                turn,
                maxSpeed);
            if (!SpaceOrbitHeading.TryDegrees(spawnAt, playerPosition, clockwise, orbitRadius, out var orbitYaw)
                && !SpaceBearing.TryDegrees(spawnAt, playerPosition, out orbitYaw))
                orbitYaw = yaw;

            view = SpaceSectorBodies.CreateShipView(hull, spawnAt, yaw, PracticeObjectName);
            if (view == null)
                return false;

            var defense = default(SpaceDefense);
            AddHullModifiers(ref defense, hull.DamageModifiers);
            AddFittedShields(ref defense, definitions, ship);
            var shield = NonNegative(stats.Shield.Value);
            var delaySeconds = DelaySeconds(stats.ShieldRechargeDelay.Value);
            var rechargeRate = NonNegative(stats.ShieldRechargeRate.Value);
            var hullPoints = NonNegative(stats.HullStrength.Value);
            var entity = world.NewEntity();
            entity.Get<SpaceHull>();
            entity.Get<SpaceNonPlayerCharacter>() = new SpaceNonPlayerCharacter { Id = nonPlayer.Id };
            entity.Get<SpaceAllegiance>() = new SpaceAllegiance { Value = nonPlayer.Relation };
            entity.Get<SpaceLabel>() = new SpaceLabel { Value = hull.Id };
            entity.Get<SpaceMarkerKey>() = new SpaceMarkerKey { Value = PracticeMarkerKey };
            entity.Get<SpacePosition>() = new SpacePosition { Value = spawnAt };
            entity.Get<SpaceYaw>() = new SpaceYaw { Degrees = yaw };
            entity.Get<SpaceRadius>() = new SpaceRadius { Meters = selfRadius };
            entity.Get<SpaceTurnRate>() = new SpaceTurnRate { DegreesPerSecond = turn };
            entity.Get<SpaceMotion>() = new SpaceMotion
            {
                MaxMetersPerSecond = maxSpeed,
                InertiaSeconds = NonNegative(stats.Inertia.Value),
                MetersPerSecond = 0f
            };
            entity.Get<SpaceDesiredYaw>() = new SpaceDesiredYaw { Degrees = orbitYaw };
            entity.Get<SpaceMoveTarget>() = new SpaceMoveTarget
            {
                Target = player,
                StandoffMeters = SpaceOrbitHeading.SurfaceGap(PracticeStandoffMeters),
                Orbit = true,
                OrbitClockwise = clockwise
            };
            entity.Get<SpaceHullPoints>() = new SpaceHullPoints
            {
                Shield = shield,
                ShieldMax = shield,
                Hull = hullPoints,
                HullMax = hullPoints
            };
            CopyShieldRecharge(entity, shield, delaySeconds, rechargeRate);
            entity.Get<SpaceDefense>() = defense;
            entity.Get<SpaceHullSize>() = new SpaceHullSize { Value = hull.SizeType };
            entity.Get<SpaceView>() = new SpaceView { Transform = view };
            MountPracticeWeapons(world, entity, player, definitions, ship, stats);
            UnityEngine.Debug.Log($"[Space] Practice target '{nonPlayer.Id}' orbiting the player. Relation {nonPlayer.Relation}, surface gap {PracticeStandoffMeters} m, center distance {orbitRadius} m, speed {maxSpeed}, shield {shield}, hull {hullPoints}.");
            return true;
        }

        private static void MountPracticeWeapons(EcsWorld world, EcsEntity hull, EcsEntity player, SpaceDefinitionsManager definitions, SpacePlayerShipState ship, SpaceFittedStats stats)
        {
            var weapons = stats != null ? stats.Weapons : null;
            if (weapons == null || weapons.Count == 0)
            {
                UnityEngine.Debug.Log("[Space] Practice target has no gun.");
                return;
            }

            for (var i = 0; i < weapons.Count; i++)
                MountPracticeWeapon(world, hull, player, definitions, ship, weapons[i]);
        }

        private static void MountPracticeWeapon(EcsWorld world, EcsEntity hull, EcsEntity player, SpaceDefinitionsManager definitions, SpacePlayerShipState ship, SpaceFittedWeapon fitted)
        {
            if (fitted == null || definitions == null || !definitions.TryGetModule(fitted.ModuleId, out var module) || module == null)
            {
                UnityEngine.Debug.LogError("[Space] Practice gun was not mounted. The module is missing.");
                return;
            }

            var tracking = 0f;
            if (SpaceProfile.TryDefinedSlot(definitions, ship, fitted.SlotIndex, out var defined)
                && defined != null
                && module.TryGetSizeParameters(defined.SizeType, out var row)
                && row != null)
                tracking = NonNegative(row.TrackingDegreesPerSecond);

            var magazine = module.MagazineCount > 0 ? module.MagazineCount : 0;
            var reloadSeconds = module.ReloadMs > 0 ? module.ReloadMs / 1000f : 0f;
            var ammo = FirstAmmo(definitions, module.AmmoType, module.AmmoSize);
            var gun = world.NewEntity();
            gun.Get<SpaceWeapon>();
            gun.Get<SpaceWeaponMount>() = new SpaceWeaponMount { Hull = hull, SlotIndex = fitted.SlotIndex };
            gun.Get<SpaceWeaponAim>() = new SpaceWeaponAim { TrackingDegreesPerSecond = tracking };
            gun.Get<SpaceWeaponOrder>() = new SpaceWeaponOrder { Target = player, HasTarget = player.IsAlive() };
            gun.Get<SpaceWeaponCycle>() = new SpaceWeaponCycle
            {
                RangeMeters = NonNegative(fitted.Range.Value),
                ShotsPerSecond = NonNegative(fitted.Rate.Value),
                MagazineCount = magazine,
                ShotsLeft = magazine,
                ReloadSeconds = reloadSeconds,
                CritChanceMilli = module.CritChanceMilli,
                AmmoType = module.AmmoType,
                AmmoSize = module.AmmoSize,
                AmmoId = ammo != null ? ammo.Id : null,
                LocalMagazine = true
            };
            gun.Get<SpaceCharge>() = CopyCharge(ammo);
            var chargeId = ammo != null ? ammo.Id : "none";
            UnityEngine.Debug.Log($"[Space] Practice gun {fitted.SlotIndex} mounted. Charge {chargeId}, shots {magazine}.");
        }

        private static SpaceAmmoDef FirstAmmo(SpaceDefinitionsManager definitions, SpaceAmmoType ammoType, SpaceSizeType ammoSize)
        {
            var ammo = definitions != null ? definitions.Ammo : null;
            if (ammo == null)
                return null;

            foreach (var pair in ammo)
            {
                var candidate = pair.Value;
                if (candidate != null && candidate.AmmoType == ammoType && candidate.SizeType == ammoSize)
                    return candidate;
            }

            return null;
        }

        private static void MountWeapons(EcsWorld world, EcsEntity player, SpaceDefinitionsManager definitions, SpaceStateManager state, SpacePlayerShipState ship, SpaceFittedStats stats)
        {
            var weapons = stats != null ? stats.Weapons : null;
            if (weapons == null || weapons.Count == 0)
            {
                UnityEngine.Debug.Log("[Space] No fitted weapon. Guns were not created.");
                return;
            }

            var mounted = 0;
            for (var i = 0; i < weapons.Count; i++)
            {
                var fitted = weapons[i];
                if (fitted == null || string.IsNullOrEmpty(fitted.ModuleId))
                    continue;

                if (definitions == null || !definitions.TryGetModule(fitted.ModuleId, out var module) || module == null)
                    continue;

                var tracking = 0f;
                if (SpaceProfile.TryDefinedSlot(definitions, ship, fitted.SlotIndex, out var defined)
                    && defined != null
                    && module.TryGetSizeParameters(defined.SizeType, out var row)
                    && row != null)
                    tracking = NonNegative(row.TrackingDegreesPerSecond);

                var magazine = module.MagazineCount > 0 ? module.MagazineCount : 0;
                var reloadSeconds = module.ReloadMs > 0 ? module.ReloadMs / 1000f : 0f;
                var shots = 0;
                var ammoId = (string)null;
                SpaceAmmoDef ammo = null;
                var slot = SlotAt(ship, fitted.SlotIndex);
                if (SpaceSlotLoad.TryReadWeapon(definitions, slot, magazine, out ammoId, out shots))
                {
                    if (definitions.TryGetAmmo(ammoId, out var loaded))
                        ammo = loaded;
                }
                else if (SpaceSlotLoad.IsEmpty(slot) && state != null && ship != null && magazine > 0
                    && state.TryTakeAmmo(ship.Id, null, module.AmmoType, module.AmmoSize, magazine, out ammoId, out var taken))
                {
                    if (state.TrySetSlotItem(ship.Id, fitted.SlotIndex, ammoId, taken))
                    {
                        shots = taken;
                        if (definitions.TryGetAmmo(ammoId, out var loaded))
                            ammo = loaded;
                    }
                    else
                    {
                        state.TryAddCargo(ship.Id, SpaceCargoItemType.Ammo, ammoId, taken);
                        shots = 0;
                        ammoId = null;
                    }
                }

                var charge = CopyCharge(ammo);
                var entity = world.NewEntity();
                entity.Get<SpaceWeapon>();
                entity.Get<SpaceWeaponMount>() = new SpaceWeaponMount { Hull = player, SlotIndex = fitted.SlotIndex };
                entity.Get<SpaceWeaponAim>() = new SpaceWeaponAim { TrackingDegreesPerSecond = tracking };
                entity.Get<SpaceWeaponOrder>();
                entity.Get<SpaceWeaponCycle>() = new SpaceWeaponCycle
                {
                    RangeMeters = NonNegative(fitted.Range.Value),
                    ShotsPerSecond = NonNegative(fitted.Rate.Value),
                    MagazineCount = magazine,
                    ShotsLeft = shots,
                    ReloadSeconds = reloadSeconds,
                    CritChanceMilli = module.CritChanceMilli,
                    AmmoType = module.AmmoType,
                    AmmoSize = module.AmmoSize,
                    AmmoId = ammoId
                };
                entity.Get<SpaceCharge>() = charge;
                mounted++;
                var chargeId = shots > 0 && ammo != null ? ammo.Id : "none";
                UnityEngine.Debug.Log($"[Space] Weapon {fitted.SlotIndex} mounted. Range {NonNegative(fitted.Range.Value)}, rate {NonNegative(fitted.Rate.Value)}, tracking {tracking}, charge {chargeId}, shots {shots}.");
            }

            if (mounted == 0)
                UnityEngine.Debug.Log("[Space] No fitted weapon. Guns were not created.");
        }

        private static SpacePlayerShipSlot SlotAt(SpacePlayerShipState ship, int slotIndex)
        {
            var slots = ship != null ? ship.Slots : null;
            if (slots == null || slotIndex < 0 || slotIndex >= slots.Count)
                return null;

            return slots[slotIndex];
        }

        private static void AddFittedShields(ref SpaceDefense defense, SpaceDefinitionsManager definitions, SpacePlayerShipState ship)
        {
            var slots = ship != null ? ship.Slots : null;
            if (slots == null)
                return;

            for (var i = 0; i < slots.Count; i++)
            {
                var module = Fitted(definitions, ship, i, SpaceSlotType.Shield);
                if (module != null)
                    AddShieldModule(ref defense, module);
            }
        }

        private static SpaceModuleDef Fitted(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, int slotIndex, SpaceSlotType slotType)
        {
            var slots = ship != null ? ship.Slots : null;
            if (definitions == null || slots == null || slotIndex < 0 || slotIndex >= slots.Count)
                return null;

            var slot = slots[slotIndex];
            if (slot == null || string.IsNullOrEmpty(slot.ModuleId))
                return null;

            if (!SpaceProfile.TryDefinedSlot(definitions, ship, slotIndex, out var defined) || defined == null)
                return null;

            if (!SpaceSlotTypes.Allows(defined.SlotTypes, slotType))
                return null;

            if (!definitions.TryGetModule(slot.ModuleId, out var module) || module == null || module.SlotType != slotType)
                return null;

            if (!module.AllowsSlotSize(defined.SizeType))
                return null;

            return module;
        }

        public static SpaceCharge CopyCharge(SpaceAmmoDef ammo)
        {
            var charge = new SpaceCharge { Loaded = ammo != null };
            if (ammo == null)
                return charge;

            var amounts = ammo.DamageTypes;
            if (amounts != null)
            {
                for (var i = 0; i < amounts.Count; i++)
                {
                    var amount = amounts[i];
                    if (amount == null)
                        continue;

                    switch (amount.Type)
                    {
                        case SpaceDamageType.Electric:
                            charge.Electric += amount.Amount;
                            break;
                        case SpaceDamageType.Thermal:
                            charge.Thermal += amount.Amount;
                            break;
                        case SpaceDamageType.Physical:
                            charge.Physical += amount.Amount;
                            break;
                    }
                }
            }

            var sizes = ammo.TargetSizeMilli;
            if (sizes != null)
            {
                for (var i = 0; i < sizes.Count; i++)
                {
                    var row = sizes[i];
                    if (row == null)
                        continue;

                    switch (row.SizeType)
                    {
                        case SpaceSizeType.XXS: charge.MilliXXS = row.Milli; break;
                        case SpaceSizeType.XS: charge.MilliXS = row.Milli; break;
                        case SpaceSizeType.S: charge.MilliS = row.Milli; break;
                        case SpaceSizeType.M: charge.MilliM = row.Milli; break;
                        case SpaceSizeType.L: charge.MilliL = row.Milli; break;
                        case SpaceSizeType.XL: charge.MilliXL = row.Milli; break;
                        case SpaceSizeType.XXL: charge.MilliXXL = row.Milli; break;
                    }
                }
            }

            return charge;
        }

        private static void AddHullModifiers(ref SpaceDefense defense, List<SpaceDamageModifier> modifiers)
        {
            if (modifiers == null)
                return;

            for (var i = 0; i < modifiers.Count; i++)
            {
                var modifier = modifiers[i];
                if (modifier == null)
                    continue;

                AddMilli(ref defense, modifier.Type, modifier.DeltaMilli, false);
            }
        }

        private static void AddShieldModule(ref SpaceDefense defense, SpaceModuleDef module)
        {
            var modifiers = module != null ? module.DamageModifiers : null;
            if (modifiers == null)
                return;

            for (var i = 0; i < modifiers.Count; i++)
            {
                var modifier = modifiers[i];
                if (modifier == null)
                    continue;

                if (modifier.Layer == SpaceDefenseLayer.Hull)
                    AddMilli(ref defense, modifier.Type, modifier.DeltaMilli, false);
                else
                    AddMilli(ref defense, modifier.Type, modifier.DeltaMilli, true);
            }
        }

        private static void AddMilli(ref SpaceDefense defense, SpaceDamageType type, int delta, bool shield)
        {
            if (shield)
            {
                switch (type)
                {
                    case SpaceDamageType.Electric: defense.ShieldElectricMilli += delta; break;
                    case SpaceDamageType.Thermal: defense.ShieldThermalMilli += delta; break;
                    case SpaceDamageType.Physical: defense.ShieldPhysicalMilli += delta; break;
                }

                return;
            }

            switch (type)
            {
                case SpaceDamageType.Electric: defense.HullElectricMilli += delta; break;
                case SpaceDamageType.Thermal: defense.HullThermalMilli += delta; break;
                case SpaceDamageType.Physical: defense.HullPhysicalMilli += delta; break;
            }
        }

        private static void CopyShieldRecharge(EcsEntity entity, float shield, float delaySeconds, float pointsPerSecond)
        {
            if (!entity.IsAlive() || shield <= 0f)
                return;

            entity.Get<SpaceShieldRecharge>() = new SpaceShieldRecharge
            {
                DelaySeconds = delaySeconds,
                PointsPerSecond = pointsPerSecond
            };
        }

        private static float DelaySeconds(float milliseconds)
        {
            var safe = NonNegative(milliseconds);
            return safe / 1000f;
        }

        private static float NonNegative(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                return 0f;

            return value;
        }
    }
}
