using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Replaces a destroyed hull with a wreck. <see cref="SpaceLootGenerator"/> fills the hold.
    /// The player node runs before the hangar ship is marked destroyed. The orbit camera follows the player wreck, or an escape craft when one is created beside it.
    /// </summary>
    public sealed class SpaceWreckService
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly SpaceStateManager _state;
        private readonly List<GameObject> _spawned;
        private readonly SpaceLootGenerator _lootGenerator;
        private readonly Dictionary<string, List<SpaceCargoStack>> _loot = new Dictionary<string, List<SpaceCargoStack>>();
        private readonly List<EcsEntity> _guns = new List<EcsEntity>();
        private EcsEntity[] _buffer = System.Array.Empty<EcsEntity>();
        private SpaceOrbitCamera _camera;
        private int _nextId = 1;

        public SpaceWreckService(SpaceDefinitionsManager definitions, SpaceStateManager state, List<GameObject> spawned, SpaceLootGenerator lootGenerator)
        {
            _definitions = definitions;
            _state = state;
            _spawned = spawned;
            _lootGenerator = lootGenerator;
        }

        public void BindCamera(SpaceOrbitCamera camera)
        {
            _camera = camera;
        }

        /// <summary>
        /// The orbit follows the escape craft when that body was created, and the wreck otherwise.
        /// </summary>
        public static Transform ChooseCameraTarget(Transform wreck, Transform escapeCraft)
        {
            return escapeCraft != null ? escapeCraft : wreck;
        }

        public bool TryReplace(EcsWorld world, EcsEntity hull)
        {
            if (world == null || !world.IsAlive() || !hull.IsAlive() || hull.Has<SpacePlayerHull>() || !hull.Has<SpaceDestroyed>())
            {
                UnityEngine.Debug.LogError("[Space] Wreck was not created. The destroyed hull is missing.");
                return false;
            }

            var nonPlayerId = hull.Has<SpaceNonPlayerCharacter>() ? hull.Get<SpaceNonPlayerCharacter>().Id : null;
            SpaceNonPlayerCharacterDef nonPlayer = null;
            if (_definitions == null || string.IsNullOrEmpty(nonPlayerId) || !_definitions.TryGetNonPlayerCharacter(nonPlayerId, out nonPlayer) || nonPlayer == null)
            {
                UnityEngine.Debug.LogError("[Space] Wreck was not created. Non-player character '" + nonPlayerId + "' is missing.");
                return false;
            }

            SpaceHullDef hullDef = null;
            if (!_definitions.TryGetHull(nonPlayer.HullId, out hullDef) || hullDef == null)
            {
                UnityEngine.Debug.LogError("[Space] Wreck was not created. Hull '" + nonPlayer.HullId + "' is missing.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(hullDef.Wreck) || !_definitions.TryGetObject(hullDef.Wreck, out var wreckDef) || wreckDef == null || wreckDef.ObjectType != SpaceObjectType.Wreck)
            {
                UnityEngine.Debug.LogError($"[Space] Wreck was not created. Hull '{nonPlayer.HullId}' has no wreck object.");
                return false;
            }

            var position = hull.Has<SpacePosition>() ? hull.Get<SpacePosition>().Value : Vector3.zero;
            var yaw = hull.Has<SpaceYaw>() ? hull.Get<SpaceYaw>().Degrees : 0f;
            if (!TryCreateWreck(world, wreckDef, nonPlayer.HullId, position, yaw, out _, out var markerKey))
                return false;

            var stacks = _lootGenerator != null ? _lootGenerator.GenerateForNonPlayer(nonPlayer) : null;
            _loot[markerKey] = stacks ?? new List<SpaceCargoStack>();

            ReleaseHull(world, hull);
            UnityEngine.Debug.Log($"[Space] Wreck {markerKey} replaced {nonPlayer.Id}. Loot stacks {_loot[markerKey].Count}.");
            return true;
        }

        public bool TryReplacePlayer(EcsWorld world, EcsEntity hull)
        {
            if (world == null || !world.IsAlive() || !hull.IsAlive() || !hull.Has<SpacePlayerHull>() || !hull.Has<SpaceDestroyed>())
            {
                UnityEngine.Debug.LogError("[Space] Player wreck was not created. The destroyed hull is missing.");
                return false;
            }

            var hullId = hull.Has<SpaceLabel>() ? hull.Get<SpaceLabel>().Value : null;
            SpaceHullDef hullDef = null;
            if (_definitions == null || string.IsNullOrEmpty(hullId) || !_definitions.TryGetHull(hullId, out hullDef) || hullDef == null)
            {
                UnityEngine.Debug.LogError("[Space] Player wreck was not created. Hull '" + hullId + "' is missing.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(hullDef.Wreck) || !_definitions.TryGetObject(hullDef.Wreck, out var wreckDef) || wreckDef == null || wreckDef.ObjectType != SpaceObjectType.Wreck)
            {
                UnityEngine.Debug.LogError($"[Space] Player wreck was not created. Hull '{hullId}' has no wreck object.");
                return false;
            }

            var position = hull.Has<SpacePosition>() ? hull.Get<SpacePosition>().Value : Vector3.zero;
            var yaw = hull.Has<SpaceYaw>() ? hull.Get<SpaceYaw>().Degrees : 0f;
            if (!TryCreateWreck(world, wreckDef, hullId, position, yaw, out var wreckView, out var markerKey))
                return false;

            var ship = _state != null && _state.Profile != null ? _state.Profile.ActiveShip() : null;
            var stacks = _lootGenerator != null ? _lootGenerator.GenerateForPlayer(ship) : null;
            _loot[markerKey] = stacks ?? new List<SpaceCargoStack>();

            if (_state == null || !_state.TryDestroyActiveShip())
                UnityEngine.Debug.LogError("[Space] Player wreck was created. The active ship was not marked destroyed.");

            var escapeCraft = TrySpawnEscapeCraft(hullDef);
            var cameraTarget = ChooseCameraTarget(wreckView, escapeCraft);
            if (_camera != null)
                _camera.Retarget(cameraTarget);
            else
                UnityEngine.Debug.LogError("[Space] Player wreck has no camera to follow.");

            ReleaseHull(world, hull);
            var followed = escapeCraft != null ? "escape craft" : "wreck";
            UnityEngine.Debug.Log($"[Space] Player wreck {markerKey} replaced {hullId}. Camera follows {followed}. Loot stacks {_loot[markerKey].Count}.");
            return true;
        }

        /// <summary>
        /// A second body next to the wreck, at the same pose. No hull field names one yet, so this returns nothing.
        /// When it returns a transform, <see cref="ChooseCameraTarget"/> points the camera there.
        /// </summary>
        private static Transform TrySpawnEscapeCraft(SpaceHullDef hullDef)
        {
            if (hullDef == null)
                return null;

            return null;
        }

        private bool TryCreateWreck(EcsWorld world, SpaceObjectDef wreckDef, string label, Vector3 position, float yaw, out Transform view, out string markerKey)
        {
            view = null;
            markerKey = null;
            if (world == null || wreckDef == null)
                return false;

            var radius = wreckDef.Radius > 0f ? wreckDef.Radius : 0f;
            markerKey = "wreck:" + _nextId;
            view = SpaceSectorBodies.CreateObjectView(wreckDef, position, yaw, markerKey);
            if (view == null)
            {
                markerKey = null;
                return false;
            }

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
            entity.Get<SpaceLabel>() = new SpaceLabel { Value = label };
            entity.Get<SpaceMarkerKey>() = new SpaceMarkerKey { Value = markerKey };
            entity.Get<SpaceView>() = new SpaceView { Transform = view };
            _nextId++;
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
