using System.Collections;
using Modules.Initializer.Scripts.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Replaces the current scene. Completes when the new scene is active.
    /// </summary>
    public sealed class RoguelikeLoadSceneTask : TaskBase
    {
        private readonly string _sceneName;
        private readonly MonoBehaviour _coroutineHolder;

        /// <param name="coroutineHolder">Must outlive the current scene.</param>
        public RoguelikeLoadSceneTask(int weight, string sceneName, MonoBehaviour coroutineHolder) : base(weight)
        {
            _sceneName = sceneName;
            _coroutineHolder = coroutineHolder;
        }

        public override void Run()
        {
            _coroutineHolder.StartCoroutine(LoadScene());
        }

        private IEnumerator LoadScene()
        {
            var asyncOperation = SceneManager.LoadSceneAsync(_sceneName, LoadSceneMode.Single);
            if (asyncOperation == null)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Scene '{_sceneName}' is not in the build settings.");
                Fail(RoguelikeInitErrorCodes.SCENE);
                yield break;
            }

            while (!asyncOperation.isDone)
                yield return null;

            Complete();
        }
    }
}
