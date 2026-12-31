using Modules.Definitions.Scripts.Defs;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Single record with the view angle and limits of looking around. Position and facing come from the hero.
    /// </summary>
    public sealed class RoguelikeCameraSettingsDef : AbstractDefinition
    {
        // The camera stands close to the wall behind it: with wider angles it would see through the wall.
        public const float MAX_LOOK_YAW = 60f;
        public const float MAX_LOOK_PITCH = 60f;

        public float FieldOfView;

        /// <summary>Degrees to each side. Zero turns looking to the sides off.</summary>
        public float LookYawLimit;

        /// <summary>Degrees up and down. Zero turns looking up and down off.</summary>
        public float LookPitchLimit;

        /// <summary>Look angle for a drag across the whole width of the screen.</summary>
        public float LookDegreesPerScreenWidth;

        /// <summary>Milliseconds of returning to the look direction of the hero after the drag. Zero turns the view back at once.</summary>
        public int LookReturnMs;

        public bool IsUsable()
        {
            return FieldOfView > 0f
                && FieldOfView < 180f
                && LookYawLimit >= 0f
                && LookYawLimit <= MAX_LOOK_YAW
                && LookPitchLimit >= 0f
                && LookPitchLimit <= MAX_LOOK_PITCH
                && LookDegreesPerScreenWidth >= 0f
                && LookReturnMs >= 0;
        }
    }
}
