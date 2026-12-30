using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Short message over a head while an event is shown: a number, an icon or both.
    /// </summary>
    public readonly struct RoguelikeHeadNote
    {
        public readonly string Text;
        public readonly Color Color;

        /// <summary>Null when there is no icon.</summary>
        public readonly Sprite Icon;

        public RoguelikeHeadNote(string text, Color color, Sprite icon)
        {
            Text = text;
            Color = color;
            Icon = icon;
        }
    }
}
