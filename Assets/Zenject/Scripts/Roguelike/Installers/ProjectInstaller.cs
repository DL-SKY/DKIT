using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Raid;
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

            //Debug
            //Stays first: the log file must also have messages from the services created below
            Container.BindInterfacesAndSelfTo<Modules.Debug.Scripts.Logger.Logger>().AsSingle().NonLazy();  //IDisposable
            //...

            //Utils
            Container.Bind<Updater>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.Bind<CoroutineHolder>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            //...

            //Core classes
            Container.Bind<RoguelikeDefinitionsManager>().AsSingle().NonLazy();
            Container.Bind<RoguelikeStateManager>().AsSingle().NonLazy();
            Container.Bind<RoguelikeLevelChecker>().AsSingle();
            Container.Bind<RoguelikeLevelGenerator>().AsSingle();
            Container.Bind<RoguelikeRaidStarter>().AsSingle();
            Container.Bind<RoguelikeHeroLogic>().AsSingle();
            Container.Bind<RoguelikeLevelPresenter>().AsSingle();
            Container.Bind<RoguelikeGameplayLauncher>().AsSingle();
            //...

            //Core prefabs
            Container.Bind<WindowsManager>().FromComponentInNewPrefab(_windowsManagerPrefab).AsSingle().NonLazy();
            //...

            //Factories
            Container.Bind<ViewModelFactory>().AsSingle();
            //...
        }
    }
}
