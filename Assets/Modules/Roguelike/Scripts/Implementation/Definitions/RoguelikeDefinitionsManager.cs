namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Roguelike definition catalog. Records live in Roguelike Resources.
    /// </summary>
    public sealed class RoguelikeDefinitionsManager
    {
        public bool IsReady { get; private set; }
        public RoguelikeCameraSettingsDef CameraSettings { get; private set; }

        public void Init()
        {
            CameraSettings = RoguelikeDefinitionLoader.LoadSingle<RoguelikeCameraSettingsDef>(RoguelikeDefinitionLoader.CAMERA_SETTINGS_PATH);
            IsReady = CameraSettings != null && CameraSettings.IsUsable();
        }
    }
}
