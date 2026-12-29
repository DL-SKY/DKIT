using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Copies the camera definition to the main camera of the scene.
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

            var settings = _definitionsManager.CameraSettings;
            camera.fieldOfView = settings.FieldOfView;
            camera.nearClipPlane = settings.NearClipPlane;
            camera.farClipPlane = settings.FarClipPlane;
            Complete();
        }
    }
}
