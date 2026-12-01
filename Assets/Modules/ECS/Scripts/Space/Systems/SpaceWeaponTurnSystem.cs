using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using UnityEngine;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Slews a gun toward its desired offset at the gun's tracking rate. Does not move the hull.
    /// </summary>
    public sealed class SpaceWeaponTurnSystem : IEcsRunSystem
    {
        private readonly EcsFilter<SpaceClock> _clocks = null;
        private readonly EcsFilter<SpaceWeaponAim> _weapons = null;

        public void Run()
        {
            if (!SpaceClockRead.TryGetDelta(_clocks, out var deltaSeconds))
                return;

            foreach (var index in _weapons)
            {
                ref var aim = ref _weapons.Get1(index);
                if (aim.TrackingDegreesPerSecond <= 0f)
                    continue;

                aim.OffsetDegrees = Mathf.MoveTowardsAngle(
                    aim.OffsetDegrees,
                    aim.DesiredOffsetDegrees,
                    aim.TrackingDegreesPerSecond * deltaSeconds);
            }
        }
    }
}
