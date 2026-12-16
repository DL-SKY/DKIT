using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Notices the destroyed player hull. The ship, the camera target, and the view stay.
    /// A pod and a wreck come later.
    /// </summary>
    public sealed class SpaceDestroyedPlayerWatchSystem : IEcsRunSystem
    {
        private readonly EcsFilter<SpaceDestroyed, SpacePlayerHull> _players = null;
        private readonly List<EcsEntity> _seen = new List<EcsEntity>();

        public void Run()
        {
            if (_players == null)
                return;

            ForgetDead();
            foreach (var index in _players)
            {
                ref var entity = ref _players.GetEntity(index);
                if (!entity.IsAlive() || Contains(entity))
                    continue;

                _seen.Add(entity);
                UnityEngine.Debug.Log($"[Space] Destroyed player watched. {Describe(entity)}.");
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
