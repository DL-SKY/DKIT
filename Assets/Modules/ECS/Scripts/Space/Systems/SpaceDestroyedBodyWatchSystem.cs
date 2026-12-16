using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using Modules.Space.Scripts.Implementation.Session;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Replaces a destroyed hull that is not the player with a wreck in the same frame.
    /// The player hull is left for <see cref="SpaceDestroyedPlayerWatchSystem"/>.
    /// </summary>
    public sealed class SpaceDestroyedBodyWatchSystem : IEcsRunSystem
    {
        private readonly EcsFilter<SpaceDestroyed> _bodies = null;
        private readonly EcsWorld _world = null;
        private readonly SpaceWreckService _wrecks;
        private readonly List<EcsEntity> _pending = new List<EcsEntity>();
        private readonly List<EcsEntity> _failed = new List<EcsEntity>();

        public SpaceDestroyedBodyWatchSystem(SpaceWreckService wrecks)
        {
            _wrecks = wrecks;
        }

        public void Run()
        {
            if (_bodies == null || _world == null)
                return;

            ForgetDead();
            _pending.Clear();
            foreach (var index in _bodies)
            {
                ref var entity = ref _bodies.GetEntity(index);
                if (!entity.IsAlive() || entity.Has<SpacePlayerHull>() || Contains(entity))
                    continue;

                _pending.Add(entity);
            }

            for (var i = 0; i < _pending.Count; i++)
            {
                var entity = _pending[i];
                if (!entity.IsAlive())
                    continue;

                if (_wrecks != null && _wrecks.TryReplace(_world, entity))
                    continue;

                _failed.Add(entity);
                UnityEngine.Debug.LogError("[Space] Destroyed body was not replaced with a wreck.");
            }
        }

        private void ForgetDead()
        {
            for (var i = _failed.Count - 1; i >= 0; i--)
            {
                if (!_failed[i].IsAlive())
                    _failed.RemoveAt(i);
            }
        }

        private bool Contains(EcsEntity entity)
        {
            for (var i = 0; i < _failed.Count; i++)
            {
                if (_failed[i].Equals(entity))
                    return true;
            }

            return false;
        }
    }
}
