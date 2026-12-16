using System.Collections.Generic;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using Modules.Space.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Creates sector bodies and the player hull entity from definitions.
    /// The scene file does not contain these objects.
    /// </summary>
    public static class SpaceSectorBodies
    {
        public const string ROOT_NAME = "SectorBodies";

        public static string PlacementKey(int placementIndex)
        {
            return "placement:" + placementIndex;
        }

        public static List<GameObject> Spawn(EcsWorld world, SpaceDefinitionsManager definitions, SpaceSectorDef sector)
        {
            var created = new List<GameObject>();
            if (world == null || definitions == null || sector == null || sector.Placements == null)
            {
                UnityEngine.Debug.LogError("[Space] Sector bodies were not created. World or sector is missing.");
                return created;
            }

            var root = new GameObject(ROOT_NAME);
            created.Add(root);
            var views = 0;

            for (var i = 0; i < sector.Placements.Count; i++)
            {
                var placement = sector.Placements[i];
                if (placement == null || !definitions.TryGetObject(placement.ObjectId, out var body))
                {
                    UnityEngine.Debug.LogError($"[Space] Placement {i} was skipped. Object '{placement?.ObjectId}' is missing.");
                    continue;
                }

                var position = new Vector3(placement.X, placement.Y, placement.Z);
                var entity = world.NewEntity();
                entity.Get<SpacePosition>() = new SpacePosition { Value = position };
                entity.Get<SpaceYaw>() = new SpaceYaw { Degrees = placement.Yaw };
                entity.Get<SpaceRadius>() = new SpaceRadius { Meters = body.Radius };
                entity.Get<SpaceBodyType>() = new SpaceBodyType { Value = body.ObjectType };
                entity.Get<SpaceLabel>() = new SpaceLabel { Value = body.Id };
                entity.Get<SpaceMarkerKey>() = new SpaceMarkerKey { Value = PlacementKey(i) };

                var view = CreateObjectView(body, position, placement.Yaw, null);
                if (view == null)
                    continue;

                view.SetParent(root.transform, true);
                entity.Get<SpaceView>() = new SpaceView { Transform = view };
                views++;
            }

            UnityEngine.Debug.Log($"[Space] Sector bodies created. Placements {sector.Placements.Count}, views {views}.");
            return created;
        }

        public static void AttachPlayer(EcsWorld world, Transform ship, SpaceHullDef hull, float maxMetersPerSecond, float inertiaSeconds, float turnDegreesPerSecond, Vector3 position, float yaw)
        {
            if (world == null || ship == null || hull == null)
            {
                UnityEngine.Debug.LogError("[Space] Player hull entity was not created.");
                return;
            }

            var entity = world.NewEntity();
            entity.Get<SpacePlayerHull>();
            entity.Get<SpaceHull>();
            entity.Get<SpaceLabel>() = new SpaceLabel { Value = hull.Id };
            entity.Get<SpaceMarkerKey>() = new SpaceMarkerKey { Value = "player" };
            entity.Get<SpacePosition>() = new SpacePosition { Value = position };
            entity.Get<SpaceYaw>() = new SpaceYaw { Degrees = yaw };
            entity.Get<SpaceRadius>() = new SpaceRadius { Meters = hull.Radius };
            entity.Get<SpaceTurnRate>() = new SpaceTurnRate { DegreesPerSecond = turnDegreesPerSecond };
            entity.Get<SpaceMotion>() = new SpaceMotion
            {
                MaxMetersPerSecond = maxMetersPerSecond,
                InertiaSeconds = inertiaSeconds
            };
            entity.Get<SpaceView>() = new SpaceView { Transform = ship };
            AddHullGizmo(ship.gameObject, hull.Radius);
            UnityEngine.Debug.Log($"[Space] Player hull entity created. Radius {hull.Radius}. Speed {maxMetersPerSecond}.");
        }

        public static Transform CreateObjectView(SpaceObjectDef body, Vector3 position, float yaw, string objectName)
        {
            if (body == null || string.IsNullOrWhiteSpace(body.VisualResourcesPath))
                return null;

            var prefab = Resources.Load<GameObject>(body.VisualResourcesPath);
            if (prefab == null)
            {
                UnityEngine.Debug.LogError($"[Space] Object '{body.Id}' visual '{body.VisualResourcesPath}' was not found.");
                return null;
            }

            var instance = Object.Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f));
            instance.name = string.IsNullOrEmpty(objectName) ? body.Id : objectName;
            instance.transform.localScale = Vector3.one * body.UniformScale;
            AddBodyGizmo(instance, body);
            return instance.transform;
        }

        private static void AddBodyGizmo(GameObject instance, SpaceObjectDef body)
        {
#if UNITY_EDITOR
            if (body == null)
                return;

            AddRadiusGizmo(instance, body.Radius, SpaceRadiusGizmo.ColorFor(body.ObjectType));
#endif
        }

        public static Transform CreateWreckView(SpaceHullDef hull, Vector3 position, float yaw, string objectName, float uniformScale, float radius)
        {
            if (hull == null || string.IsNullOrWhiteSpace(hull.Wreck))
            {
                UnityEngine.Debug.LogError("[Space] Wreck view was not created. The hull has no wreck prefab.");
                return null;
            }

            var prefab = Resources.Load<GameObject>(hull.Wreck);
            if (prefab == null)
            {
                UnityEngine.Debug.LogError($"[Space] Wreck visual '{hull.Wreck}' was not found.");
                return null;
            }

            var instance = Object.Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f));
            instance.name = string.IsNullOrEmpty(objectName) ? hull.Id : objectName;
            var scale = uniformScale > 0f ? uniformScale : 1f;
            instance.transform.localScale = Vector3.one * scale;
            AddHullGizmo(instance, radius);
            return instance.transform;
        }

        public static Transform CreateShipView(SpaceHullDef hull, Vector3 position, float yaw, string objectName)
        {
            if (hull == null || string.IsNullOrWhiteSpace(hull.VisualResourcesPath))
            {
                UnityEngine.Debug.LogError("[Space] Ship view was not created. The hull has no visual.");
                return null;
            }

            var prefab = Resources.Load<GameObject>(hull.VisualResourcesPath);
            if (prefab == null)
            {
                UnityEngine.Debug.LogError($"[Space] Ship visual '{hull.VisualResourcesPath}' was not found.");
                return null;
            }

            var ship = Object.Instantiate(prefab, position, Quaternion.Euler(0f, yaw, 0f));
            ship.name = string.IsNullOrEmpty(objectName) ? hull.Id : objectName;
            AddHullGizmo(ship, hull.Radius);
            return ship.transform;
        }

        private static void AddHullGizmo(GameObject instance, float radius)
        {
#if UNITY_EDITOR
            AddRadiusGizmo(instance, radius, SpaceRadiusGizmo.HULL_COLOR);
#endif
        }

#if UNITY_EDITOR
        private static void AddRadiusGizmo(GameObject instance, float radius, Color color)
        {
            if (instance == null || radius <= 0f)
                return;

            var gizmo = instance.AddComponent<SpaceRadiusGizmo>();
            gizmo.Radius = radius;
            gizmo.Color = color;
        }
#endif
    }
}
