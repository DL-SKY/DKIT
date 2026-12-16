using Leopotam.Ecs;
using Modules.Space.Scripts.Implementation.Definitions;

namespace Modules.ECS.Scripts.Space.Components
{
    /// <summary>
    /// Marker for one fitted gun. The gun has no position of its own.
    /// </summary>
    public struct SpaceWeapon
    {
    }

    /// <summary>
    /// Hull that carries this gun, and the socket index it was copied from.
    /// </summary>
    public struct SpaceWeaponMount
    {
        public EcsEntity Hull;
        public int SlotIndex;
    }

    /// <summary>
    /// Yaw offset from the hull nose, in degrees. Zero looks along the nose.
    /// </summary>
    public struct SpaceWeaponAim
    {
        public float OffsetDegrees;
        public float DesiredOffsetDegrees;
        public float TrackingDegreesPerSecond;
    }

    /// <summary>
    /// Target this gun is tracking. Absent means the gun returns to the nose.
    /// </summary>
    public struct SpaceWeaponOrder
    {
        public EcsEntity Target;
        public bool HasTarget;
    }

    /// <summary>
    /// Shot clock copied from the weapon at spawn. Reload finishes even if the target is cleared.
    /// </summary>
    public struct SpaceWeaponCycle
    {
        public float RangeMeters;
        public float ShotsPerSecond;
        public int MagazineCount;
        public int ShotsLeft;
        public float ReloadSeconds;
        public float CooldownLeft;
        public float ReloadLeft;
        public bool Reloading;
        public int CritChanceMilli;
        public SpaceAmmoType AmmoType;
        public SpaceSizeType AmmoSize;
        public string AmmoId;
        public string PendingAmmoId;
        public bool ManualReload;
        public bool OutOfAmmo;

        /// <summary>
        /// Reload refills this magazine without the player cargo. The charge already on the gun stays.
        /// </summary>
        public bool LocalMagazine;
    }

    /// <summary>
    /// Charge copied onto the gun. A missing size row stays 0, so that size takes no damage.
    /// </summary>
    public struct SpaceCharge
    {
        public bool Loaded;
        public float Electric;
        public float Thermal;
        public float Physical;
        public int MilliXXS;
        public int MilliXS;
        public int MilliS;
        public int MilliM;
        public int MilliL;
        public int MilliXL;
        public int MilliXXL;
    }

    /// <summary>
    /// Pause and refill copied at sector entry. A shield hit restarts the pause. Sector pause freezes both.
    /// </summary>
    public struct SpaceShieldRecharge
    {
        public float DelaySeconds;
        public float PointsPerSecond;
        public float DelayLeft;
        public bool Waiting;
    }

    /// <summary>
    /// Shield and hull points on a body. Flight does not write these back to the profile.
    /// </summary>
    public struct SpaceHullPoints
    {
        public float Shield;
        public float ShieldMax;
        public float Hull;
        public float HullMax;
    }

    /// <summary>
    /// Hull points reached zero. The entity and its view stay.
    /// Route, hold, and this body's gun orders are cleared, and new orders are ignored.
    /// An empty shield is not this state.
    /// </summary>
    public struct SpaceDestroyed
    {
    }

    /// <summary>
    /// Summed resist thousandths. Several shields add the same damage type once, into this total.
    /// </summary>
    public struct SpaceDefense
    {
        public int ShieldElectricMilli;
        public int ShieldThermalMilli;
        public int ShieldPhysicalMilli;
        public int HullElectricMilli;
        public int HullThermalMilli;
        public int HullPhysicalMilli;
    }

    /// <summary>
    /// Hull size used by the charge multiplier. Not the weapon socket size.
    /// </summary>
    public struct SpaceHullSize
    {
        public Modules.Space.Scripts.Implementation.Definitions.SpaceSizeType Value;
    }

    /// <summary>
    /// One hit waiting for the damage system. Removed in the same frame.
    /// </summary>
    public struct SpaceShotHit
    {
        public EcsEntity Source;
        public EcsEntity Target;
        public int SlotIndex;
        public float Aim;
        public float RangeFactor;
        public float DistanceQuality;
        public float SurfaceMeters;
        public float ErrorDegrees;
        public float RangeMeters;
        public int CritChanceMilli;
        public SpaceCharge Charge;
    }
}
