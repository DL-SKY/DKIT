using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using Modules.Space.Scripts.Implementation.Session;

namespace Modules.ECS.Scripts.Space.Systems
{
    /// <summary>
    /// Replaces the destroyed player hull with a wreck in the same frame and retargets the orbit camera.
    /// An escape craft, when one is created beside the wreck, takes the camera instead.
    /// </summary>
    public sealed class SpaceDestroyedPlayerWatchSystem : IEcsRunSystem
    {
        private readonly EcsFilter<SpaceDestroyed, SpacePlayerHull> _players = null;
        private readonly EcsWorld _world = null;
        private readonly SpaceWreckService _wrecks;
        private readonly List<EcsEntity> _pending = new List<EcsEntity>();
        private readonly List<EcsEntity> _failed = new List<EcsEntity>();

        public SpaceDestroyedPlayerWatchSystem(SpaceWreckService wrecks)
        {
            _wrecks = wrecks;
        }

        public void Run()
        {
            if (_players == null || _world == null)
                return;

            ForgetDead();
            _pending.Clear();
            foreach (var index in _players)
            {
                ref var entity = ref _players.GetEntity(index);
                if (!entity.IsAlive() || Contains(entity))
                    continue;

                _pending.Add(entity);
            }

            for (var i = 0; i < _pending.Count; i++)
            {
                var entity = _pending[i];
                if (!entity.IsAlive())
                    continue;

                if (_wrecks != null && _wrecks.TryReplacePlayer(_world, entity))
                    continue;

                _failed.Add(entity);
                UnityEngine.Debug.LogError("[Space] Destroyed player hull was not replaced with a wreck.");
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
