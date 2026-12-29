using Modules.Definitions.Scripts.Defs;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Single record with the lens of the main camera. The pose is not here until the camera type is chosen.
    /// </summary>
    public sealed class RoguelikeCameraSettingsDef : AbstractDefinition
    {
        public float FieldOfView;
        public float NearClipPlane;
        public float FarClipPlane;

        public bool IsUsable()
        {
            return FieldOfView > 0f
                && FieldOfView < 180f
                && NearClipPlane > 0f
                && NearClipPlane < FarClipPlane;
        }
    }
}
