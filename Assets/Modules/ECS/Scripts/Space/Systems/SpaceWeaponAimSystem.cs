using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using UnityEngine;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Writes the gun's desired offset from the hull nose. Does not turn the gun and does not fire.
    /// A live target aims at the target center. No target aims back at the nose.
    /// </summary>
    public sealed class SpaceWeaponAimSystem : IEcsRunSystem
    {
        private readonly EcsFilter<SpaceWeapon, SpaceWeaponMount, SpaceWeaponAim, SpaceWeaponOrder> _weapons = null;

        public void Run()
        {
            if (_weapons == null)
                return;

            foreach (var index in _weapons)
            {
                ref var mount = ref _weapons.Get2(index);
                ref var aim = ref _weapons.Get3(index);
                ref var order = ref _weapons.Get4(index);
                if (!mount.Hull.IsAlive() || !mount.Hull.Has<SpacePosition>() || !mount.Hull.Has<SpaceYaw>())
                {
                    aim.DesiredOffsetDegrees = 0f;
                    continue;
                }

                if (mount.Hull.Has<SpaceDestroyed>())
                {
                    order.HasTarget = false;
                    aim.DesiredOffsetDegrees = 0f;
                    continue;
                }

                if (!order.HasTarget || !order.Target.IsAlive() || !order.Target.Has<SpacePosition>())
                {
                    order.HasTarget = false;
                    aim.DesiredOffsetDegrees = 0f;
                    continue;
                }

                var hullPosition = mount.Hull.Get<SpacePosition>().Value;
                var targetPosition = order.Target.Get<SpacePosition>().Value;
                if (!SpaceBearing.TryDegrees(hullPosition, targetPosition, out var bearing))
                {
                    aim.DesiredOffsetDegrees = 0f;
                    continue;
                }

                var nose = mount.Hull.Get<SpaceYaw>().Degrees;
                aim.DesiredOffsetDegrees = Mathf.DeltaAngle(nose, bearing);
            }
        }
    }
}
