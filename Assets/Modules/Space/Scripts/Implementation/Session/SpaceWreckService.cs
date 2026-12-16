using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Replaces a destroyed non-player hull with a wreck and keeps that wreck's loot.
    /// Loot is data on the wreck, not a body in the sector. The list starts empty.
    /// </summary>
    public sealed class SpaceWreckService
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly List<GameObject> _spawned;
        private readonly Dictionary<string, List<SpaceCargoStack>> _loot = new Dictionary<string, List<SpaceCargoStack>>();
        private readonly List<EcsEntity> _guns = new List<EcsEntity>();
        private EcsEntity[] _buffer = System.Array.Empty<EcsEntity>();
        private int _nextId = 1;

        public SpaceWreckService(SpaceDefinitionsManager definitions, List<GameObject> spawned)
        {
            _definitions = definitions;
            _spawned = spawned;
        }

        public bool TryReplace(EcsWorld world, EcsEntity hull)
        {
            if (world == null || !world.IsAlive() || !hull.IsAlive() || hull.Has<SpacePlayerHull>() || !hull.Has<SpaceDestroyed>())
            {
                UnityEngine.Debug.LogError("[Space] Wreck was not created. The destroyed hull is missing.");
                return false;
            }

            var source = hull.Has<SpaceLabel>() ? hull.Get<SpaceLabel>().Value : null;
            SpaceHullDef hullDef = null;
            if (_definitions == null || string.IsNullOrEmpty(source) || !_definitions.TryGetHull(source, out hullDef) || hullDef == null)
            {
                UnityEngine.Debug.LogError("[Space] Wreck was not created. The destroyed hull def is missing.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(hullDef.Wreck) || !_definitions.TryGetObject(hullDef.Wreck, out var wreckDef) || wreckDef == null || wreckDef.ObjectType != SpaceObjectType.Wreck)
            {
                UnityEngine.Debug.LogError($"[Space] Wreck was not created. Hull '{source}' has no wreck object.");
                return false;
            }

            var radius = wreckDef.Radius > 0f ? wreckDef.Radius : 0f;
            var position = hull.Has<SpacePosition>() ? hull.Get<SpacePosition>().Value : Vector3.zero;
            var yaw = hull.Has<SpaceYaw>() ? hull.Get<SpaceYaw>().Degrees : 0f;
            var markerKey = "wreck:" + _nextId;
            var view = SpaceSectorBodies.CreateObjectView(wreckDef, position, yaw, markerKey);
            if (view == null)
                return false;

            var root = GameObject.Find(SpaceSectorBodies.ROOT_NAME);
            if (root != null)
                view.SetParent(root.transform, true);

            if (_spawned != null)
                _spawned.Add(view.gameObject);

            var entity = world.NewEntity();
            entity.Get<SpacePosition>() = new SpacePosition { Value = position };
            entity.Get<SpaceYaw>() = new SpaceYaw { Degrees = yaw };
            entity.Get<SpaceRadius>() = new SpaceRadius { Meters = radius > 0f ? radius : 0f };
            entity.Get<SpaceBodyType>() = new SpaceBodyType { Value = SpaceObjectType.Wreck };
            entity.Get<SpaceLabel>() = new SpaceLabel { Value = source };
            entity.Get<SpaceMarkerKey>() = new SpaceMarkerKey { Value = markerKey };
            entity.Get<SpaceView>() = new SpaceView { Transform = view };
            _loot[markerKey] = new List<SpaceCargoStack>();
            _nextId++;

            ReleaseHull(world, hull);
            UnityEngine.Debug.Log($"[Space] Wreck {markerKey} replaced {source}. Loot stacks 0.");
            return true;
        }

        public bool TryOpen(string markerKey)
        {
            if (string.IsNullOrEmpty(markerKey) || !_loot.TryGetValue(markerKey, out var stacks))
            {
                UnityEngine.Debug.LogError($"[Space] Loot was not opened. Marker '{markerKey}' has no hold.");
                return false;
            }

            UnityEngine.Debug.Log($"[Space] Loot opened. {markerKey}, stacks {stacks.Count}.");
            return true;
        }

        private void ReleaseHull(EcsWorld world, EcsEntity hull)
        {
            _guns.Clear();
            var count = world.GetAllEntities(ref _buffer);
            for (var i = 0; i < count; i++)
            {
                var entity = _buffer[i];
                if (!entity.IsAlive() || !entity.Has<SpaceWeaponMount>())
                    continue;

                var mount = entity.Get<SpaceWeaponMount>();
                if (mount.Hull.Equals(hull))
                    _guns.Add(entity);
            }

            for (var i = 0; i < _guns.Count; i++)
            {
                if (_guns[i].IsAlive())
                    _guns[i].Destroy();
            }

            if (hull.Has<SpaceView>())
            {
                var view = hull.Get<SpaceView>().Transform;
                if (view != null)
                    ReleaseSpawned(view.gameObject);
            }

            if (hull.IsAlive())
                hull.Destroy();
        }

        private void ReleaseSpawned(GameObject view)
        {
            if (_spawned != null)
            {
                for (var i = _spawned.Count - 1; i >= 0; i--)
                {
                    if (_spawned[i] == view)
                        _spawned.RemoveAt(i);
                }
            }

            UnityEngine.Object.Destroy(view);
        }
    }
}
