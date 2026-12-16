using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Counts down the shield pause, then refills shield points up to the copied capacity.
    /// A zero clock step, including sector pause, leaves the pause and the pool where they are.
    /// </summary>
    public sealed class SpaceShieldRechargeSystem : IEcsRunSystem
    {
        private readonly EcsFilter<SpaceHullPoints, SpaceShieldRecharge> _hulls = null;
        private readonly EcsFilter<SpaceClock> _clocks = null;

        public void Run()
        {
            if (!SpaceClockRead.TryGetDelta(_clocks, out var deltaSeconds) || _hulls == null)
                return;

            foreach (var index in _hulls)
            {
                if (_hulls.GetEntity(index).Has<SpaceDestroyed>())
                    continue;

                ref var points = ref _hulls.Get1(index);
                ref var recharge = ref _hulls.Get2(index);
                Refill(ref points, ref recharge, deltaSeconds);
            }
        }

        private static void Refill(ref SpaceHullPoints points, ref SpaceShieldRecharge recharge, float deltaSeconds)
        {
            if (points.ShieldMax <= 0f)
                return;

            var fillSeconds = deltaSeconds;
            if (recharge.Waiting)
            {
                if (recharge.DelayLeft > fillSeconds)
                {
                    recharge.DelayLeft -= fillSeconds;
                    return;
                }

                fillSeconds -= recharge.DelayLeft;
                recharge.DelayLeft = 0f;
                recharge.Waiting = false;
            }

            if (fillSeconds <= 0f || recharge.PointsPerSecond <= 0f || points.Shield >= points.ShieldMax)
                return;

            points.Shield += recharge.PointsPerSecond * fillSeconds;
            if (points.Shield > points.ShieldMax)
                points.Shield = points.ShieldMax;
        }
    }
}
