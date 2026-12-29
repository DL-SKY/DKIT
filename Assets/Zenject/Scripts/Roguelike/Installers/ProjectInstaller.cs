using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Utils.Scripts.Components;
using Modules.Windows.Scripts.Managers;
using UnityEngine;
using Zenject;
using Zenject.Scripts.Factories;

namespace Zenject.Scripts.Roguelike.Installers
{
    /// <summary>
    /// Project bindings for Roguelike. Adventure, Match3 and Space services are not constructed.
    /// Loading the catalog and the profile stays in the startup tasks.
    /// </summary>
    public class ProjectInstaller : MonoInstaller<ProjectInstaller>
    {
        [SerializeField] private WindowsManager _windowsManagerPrefab;

        public override void InstallBindings()
        {
            if (_windowsManagerPrefab == null)
                throw new System.InvalidOperationException("[Roguelike] WindowsManager prefab is not assigned.");

            // Bound first so the log file also has messages from the services created below. The file is written on Dispose.
            Container.BindInterfacesAndSelfTo<Modules.Debug.Scripts.Logger.Logger>().AsSingle().NonLazy();

            Container.Bind<Updater>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.Bind<CoroutineHolder>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.Bind<ViewModelFactory>().AsSingle();
            Container.Bind<WindowsManager>().FromComponentInNewPrefab(_windowsManagerPrefab).AsSingle().NonLazy();

            Container.Bind<RoguelikeDefinitionsManager>().AsSingle().NonLazy();
            Container.Bind<RoguelikeStateManager>().AsSingle().NonLazy();
        }
    }
}
