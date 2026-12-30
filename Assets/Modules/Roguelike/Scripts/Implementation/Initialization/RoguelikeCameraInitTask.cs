using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Copies the view angle to the main camera of the scene.
    /// </summary>
    public sealed class RoguelikeCameraInitTask : TaskBase
    {
        private readonly RoguelikeDefinitionsManager _definitionsManager;

        public RoguelikeCameraInitTask(int weight, RoguelikeDefinitionsManager definitionsManager) : base(weight)
        {
            _definitionsManager = definitionsManager;
        }

        public override void Run()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                UnityEngine.Debug.LogError("[Roguelike] Main camera was not found.");
                Fail(RoguelikeInitErrorCodes.CAMERA);
                return;
            }

            camera.fieldOfView = _definitionsManager.CameraSettings.FieldOfView;
            Complete();
        }
    }
}
