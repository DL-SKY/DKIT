using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Raid;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Where the head of the target is on the screen and what is shown above it now.
    /// </summary>
    public readonly struct RoguelikeTargetMark
    {
        /// <summary>Lowest point of everything above the head, in pixels of the screen.</summary>
        public readonly Vector2 ScreenPoint;

        public readonly IReadOnlyList<RoguelikeSign> Signs;

        /// <summary>Takes the place of the signs while an event is shown. Null when there is none.</summary>
        public readonly RoguelikeHeadNote? Note;

        public RoguelikeTargetMark(Vector2 screenPoint, IReadOnlyList<RoguelikeSign> signs, RoguelikeHeadNote? note)
        {
            ScreenPoint = screenPoint;
            Signs = signs;
            Note = note;
        }
    }
}
