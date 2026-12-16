using System;
using Leopotam.Ecs;
using Modules.ECS.Scripts.Space.Components;
using Modules.ECS.Scripts.Space.Systems;
using Modules.Utils.Scripts.Components;
using Zenject.Scripts.Factories;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Owns the flight ECS world for one sector visit.
        /// Systems run in order: clock, face target, rotation, step, separation, speed, weapon aim, weapon turn, weapon fire, damage, shield recharge, pose sync, then the two destroyed-hull watches. Each watch replaces its hull with a wreck. The player watch also retargets the camera.
    /// </summary>
    public sealed class SpaceSessionController : IDisposable
    {
        private readonly Updater _updater;
        private readonly EcsSystemFactory _ecsSystemFactory;
        private readonly SpaceWeaponSupply _weaponSupply;
        private readonly SpaceWreckService _wrecks;
        private readonly SpaceFrameTime _frameTime = new SpaceFrameTime();

        private EcsWorld _world;
        private EcsSystems _systems;
        private EcsEntity[] _entities = Array.Empty<EcsEntity>();
        private bool _subscribed;
        private bool _paused;

        public EcsWorld World => _world;

        public bool Paused => _paused;

        public void SetPaused(bool paused)
        {
            if (_paused == paused)
                return;

            _paused = paused;
            UnityEngine.Debug.Log(_paused ? "[Space] Sector paused." : "[Space] Sector resumed.");
        }

        public SpaceSessionController(Updater updater, EcsSystemFactory ecsSystemFactory, SpaceWeaponSupply weaponSupply, SpaceWreckService wrecks)
        {
            _updater = updater;
            _ecsSystemFactory = ecsSystemFactory;
            _weaponSupply = weaponSupply;
            _wrecks = wrecks;
        }

        public void Start()
        {
            if (_world != null)
            {
                UnityEngine.Debug.LogWarning("[Space] Session world is already running.");
                return;
            }

            if (_updater == null || _ecsSystemFactory == null)
            {
                UnityEngine.Debug.LogError("[Space] Session world was not started. Updater or system factory is missing.");
                return;
            }

            _world = new EcsWorld();
            _systems = new EcsSystems(_world);

            try
            {
                var sessionInitSystem = _ecsSystemFactory.Create<SpaceSessionInitSystem>();
                var clockSystem = _ecsSystemFactory.Create<SpaceClockSystem>(new object[] { _frameTime });

                _systems
                    .Add(sessionInitSystem)
                    .Add(clockSystem)
                    .Add(_ecsSystemFactory.Create<SpaceFaceMoveTargetSystem>())
                    .Add(_ecsSystemFactory.Create<SpaceRotationSystem>())
                    .Add(_ecsSystemFactory.Create<SpaceStepSystem>())
                    .Add(_ecsSystemFactory.Create<SpaceSeparationSystem>())
                    .Add(_ecsSystemFactory.Create<SpaceSpeedSystem>())
                    .Add(_ecsSystemFactory.Create<SpaceWeaponAimSystem>())
                    .Add(_ecsSystemFactory.Create<SpaceWeaponTurnSystem>())
                    .Add(_ecsSystemFactory.Create<SpaceWeaponFireSystem>(new object[] { _weaponSupply }))
                    .Add(_ecsSystemFactory.Create<SpaceDamageSystem>())
                    .Add(_ecsSystemFactory.Create<SpaceShieldRechargeSystem>())
                    .Add(_ecsSystemFactory.Create<SpacePoseSyncSystem>())
                    .Add(_ecsSystemFactory.Create<SpaceDestroyedBodyWatchSystem>(new object[] { _wrecks }))
                    .Add(_ecsSystemFactory.Create<SpaceDestroyedPlayerWatchSystem>(new object[] { _wrecks }))
                    .Init();

                _updater.OnUpdate += OnUpdate;
                _subscribed = true;
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError($"[Space] Session world failed to start. {exception.Message}");
                Dispose();
                return;
            }

            UnityEngine.Debug.Log("[Space] Session world started.");
        }

        public void Dispose()
        {
            FlushWeaponLoads();

            if (_subscribed && _updater != null)
            {
                _updater.OnUpdate -= OnUpdate;
                _subscribed = false;
            }

            if (_systems != null)
            {
                _systems.Destroy();
                _systems = null;
            }

            if (_world != null)
            {
                _world.Destroy();
                _world = null;
                UnityEngine.Debug.Log("[Space] Session world disposed.");
            }
        }

        private void FlushWeaponLoads()
        {
            if (_world == null || _weaponSupply == null)
                return;

            var listed = _world.GetAllEntities(ref _entities);
            for (var i = 0; i < listed && i < _entities.Length; i++)
            {
                var entity = _entities[i];
                if (!entity.IsAlive() || !entity.Has<SpaceWeaponMount>() || !entity.Has<SpaceWeaponCycle>())
                    continue;

                var mount = entity.Get<SpaceWeaponMount>();
                if (!mount.Hull.IsAlive() || !mount.Hull.Has<SpacePlayerHull>())
                    continue;

                var cycle = entity.Get<SpaceWeaponCycle>();
                _weaponSupply.TryStoreWeaponLoad(mount.SlotIndex, cycle.AmmoId, cycle.ShotsLeft);
            }
        }

        private void OnUpdate(float deltaTime)
        {
            _frameTime.DeltaSeconds = _paused ? 0f : deltaTime;
            _systems?.Run();
        }
    }
}
