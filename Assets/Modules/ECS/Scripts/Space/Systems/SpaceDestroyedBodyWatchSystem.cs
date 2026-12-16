using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Notices a destroyed hull that is not the player. The body and its view stay.
    /// Removal and a wreck come later.
    /// </summary>
    public sealed class SpaceDestroyedBodyWatchSystem : IEcsRunSystem
    {
        private readonly EcsFilter<SpaceDestroyed> _bodies = null;
        private readonly List<EcsEntity> _seen = new List<EcsEntity>();

        public void Run()
        {
            if (_bodies == null)
                return;

            ForgetDead();
            foreach (var index in _bodies)
            {
                ref var entity = ref _bodies.GetEntity(index);
                if (!entity.IsAlive() || entity.Has<SpacePlayerHull>() || Contains(entity))
                    continue;

                _seen.Add(entity);
                UnityEngine.Debug.Log($"[Space] Destroyed body watched. {Describe(entity)}.");
            }
        }

        private void ForgetDead()
        {
            for (var i = _seen.Count - 1; i >= 0; i--)
            {
                if (!_seen[i].IsAlive())
                    _seen.RemoveAt(i);
            }
        }

        private bool Contains(EcsEntity entity)
        {
            for (var i = 0; i < _seen.Count; i++)
            {
                if (_seen[i].Equals(entity))
                    return true;
            }

            return false;
        }

        private static string Describe(EcsEntity entity)
        {
            var name = entity.Has<SpaceLabel>() ? entity.Get<SpaceLabel>().Value : "body";
            if (!entity.Has<SpaceMarkerKey>())
                return name;

            var key = entity.Get<SpaceMarkerKey>().Value;
            return string.IsNullOrEmpty(key) ? name : name + " " + key;
        }
    }
}
