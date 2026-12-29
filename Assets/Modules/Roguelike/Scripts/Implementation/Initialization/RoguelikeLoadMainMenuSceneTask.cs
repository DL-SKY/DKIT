using System.Collections;
using Modules.Initializer.Scripts.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Replaces the startup scene with the main menu scene. Completes when the new scene is active.
    /// </summary>
    public sealed class RoguelikeLoadMainMenuSceneTask : TaskBase
    {
        public const string SCENE_NAME = "MainMenuScene";

        private readonly MonoBehaviour _coroutineHolder;

        /// <param name="coroutineHolder">Must outlive the startup scene.</param>
        public RoguelikeLoadMainMenuSceneTask(int weight, MonoBehaviour coroutineHolder) : base(weight)
        {
            _coroutineHolder = coroutineHolder;
        }

        public override void Run()
        {
            _coroutineHolder.StartCoroutine(LoadScene());
        }

        private IEnumerator LoadScene()
        {
            var asyncOperation = SceneManager.LoadSceneAsync(SCENE_NAME, LoadSceneMode.Single);
            if (asyncOperation == null)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Scene '{SCENE_NAME}' is not in the build settings.");
                Fail(RoguelikeInitErrorCodes.MAIN_MENU_SCENE);
                yield break;
            }

            while (!asyncOperation.isDone)
                yield return null;

            Complete();
        }
    }
}
