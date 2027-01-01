using Modules.Localization.Scripts.Implementation;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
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
            Container.Bind<LocalizationManager>().AsSingle();
            Container.Bind<RoguelikeLocalization>().AsSingle();
            Container.Bind<RoguelikeLevelChecker>().AsSingle();
            Container.Bind<RoguelikeLevelGenerator>().AsSingle();
            Container.Bind<RoguelikeCharacterCalculator>().AsSingle();
            Container.Bind<RoguelikeCharacterFactory>().AsSingle();
            Container.Bind<RoguelikeEquipmentRules>().AsSingle();
            Container.Bind<RoguelikeEquipmentLogic>().AsSingle();
            Container.Bind<RoguelikeBackpackLogic>().AsSingle();
            Container.Bind<RoguelikeStashLogic>().AsSingle();
            Container.Bind<RoguelikeLookLogic>().AsSingle();
            Container.Bind<RoguelikeHiring>().AsSingle();
            Container.Bind<RoguelikeItemDescriber>().AsSingle();
            Container.Bind<RoguelikeOriginDescriber>().AsSingle();
            Container.Bind<RoguelikeFloorLogic>().AsSingle();
            Container.Bind<RoguelikeLootFactory>().AsSingle();
            Container.Bind<RoguelikeQuestLogic>().AsSingle();
            Container.Bind<RoguelikeHeroItemLogic>().AsSingle();
            Container.Bind<RoguelikeRewardLogic>().AsSingle();
            Container.Bind<RoguelikeHomeProgress>().AsSingle();
            Container.Bind<RoguelikeHomeItems>().AsSingle();
            Container.Bind<RoguelikeEnemyFactory>().AsSingle();
            Container.Bind<RoguelikeLevelMapCache>().AsSingle();
            Container.Bind<RoguelikeRaidLevelFactory>().AsSingle();
            Container.Bind<RoguelikeStatusLogic>().AsSingle();
            Container.Bind<RoguelikeEnemyFightLogic>().AsSingle();
            Container.Bind<RoguelikeEnemyLogic>().AsSingle();
            Container.Bind<RoguelikeEnemyDescriber>().AsSingle();
            Container.Bind<RoguelikeSignDescriber>().AsSingle();
            Container.Bind<RoguelikeHeroAttackLogic>().AsSingle();
            Container.Bind<RoguelikeTurnLogic>().AsSingle();
            Container.Bind<RoguelikeRaidTravel>().AsSingle();
            Container.Bind<RoguelikeRaidStarter>().AsSingle();
            Container.Bind<RoguelikeRaidPreparation>().AsSingle();
            Container.Bind<RoguelikeHeroLogic>().AsSingle();
            Container.Bind<RoguelikeLevelPresenter>().AsSingle();
            Container.Bind<RoguelikeGameplayLauncher>().AsSingle();
            Container.Bind<RoguelikeMainMenuLauncher>().AsSingle();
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
