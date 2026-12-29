using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Room template turned one of the possible ways.
    /// </summary>
    public sealed class RoguelikeRoomVariant
    {
        public RoguelikeRoomDef Definition { get; }

        /// <summary>Index in <see cref="RoguelikeRoomTransforms.GetVariants"/>.</summary>
        public int Index { get; }

        public IReadOnlyList<string> Rows { get; }

        public RoguelikeRoomVariant(RoguelikeRoomDef definition, int index, IReadOnlyList<string> rows)
        {
            Definition = definition;
            Index = index;
            Rows = rows;
        }
    }
}
