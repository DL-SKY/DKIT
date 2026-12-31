using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Raid;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// What a window tells about a race or a class.
    /// </summary>
    public sealed class RoguelikeOriginInfo
    {
        public readonly string Name;
        public readonly string Text;

        /// <summary>Skills and perks with their own explanations.</summary>
        public readonly IReadOnlyList<RoguelikeSign> Signs;

        public RoguelikeOriginInfo(string name, string text, IReadOnlyList<RoguelikeSign> signs)
        {
            Name = name;
            Text = text;
            Signs = signs;
        }
    }
}
