using Newtonsoft.Json;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Darkness and light spots of a style. Distances are in cells, colors are like #FF9E47.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RoguelikeStyleLightDef
    {
        /// <summary>Closer than this everything is fully lit.</summary>
        public float BrightDistance;

        /// <summary>Farther than this only the darkness is seen.</summary>
        public float DarkDistance;

        public string DarknessColor;

        /// <summary>Number of visible steps from light to darkness.</summary>
        public int Steps;

        /// <summary>From 0 (clean steps) to 1 (steps mixed with a dot pattern).</summary>
        public float Dithering;

        /// <summary>Size of a pattern dot in screen pixels.</summary>
        public int DitherPixelSize;

        public string EntranceColor;
        public string DescentColor;
        public float SpotRadius;
        public float SpotPower;
    }
}
