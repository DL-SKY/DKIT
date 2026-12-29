using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Light settings with parsed colors.
    /// </summary>
    public sealed class RoguelikeStyleLight
    {
        public RoguelikeStyleLightDef Settings { get; }
        public Color Darkness { get; }
        public Color Entrance { get; }
        public Color Descent { get; }

        public RoguelikeStyleLight(RoguelikeStyleLightDef settings, Color darkness, Color entrance, Color descent)
        {
            Settings = settings;
            Darkness = darkness;
            Entrance = entrance;
            Descent = descent;
        }
    }
}
