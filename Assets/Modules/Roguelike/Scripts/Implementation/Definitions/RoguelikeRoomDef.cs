using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Room template. It marks possible places only: the raid quest and the depth choose the content.
    /// </summary>
    public sealed class RoguelikeRoomDef : AbstractDefinition
    {
        /// <summary>A corridor room has exactly this many required passages: the generator links rooms through them.</summary>
        public const int CORRIDOR_END_COUNT = 2;

        public RoguelikeRoomType Type;

        /// <summary>One string per row, one symbol per cell. See <see cref="RoguelikeRoomSymbols"/>.</summary>
        public List<string> Rows;

        public int Weight = 1;
        public int MinDepth = 1;

        /// <summary>Null means there is no upper limit.</summary>
        public int? MaxDepth;

        /// <summary>Forbids rotation and mirroring.</summary>
        public bool IsTransformLocked;

        /// <summary>
        /// Without it the room cannot be rotated or placed. The full check is the definitions test in the editor.
        /// </summary>
        public bool HasRectangularRows()
        {
            if (Rows == null || Rows.Count == 0 || string.IsNullOrEmpty(Rows[0]))
                return false;

            foreach (string row in Rows)
            {
                if (row == null || row.Length != Rows[0].Length)
                    return false;
            }

            return true;
        }
    }
}
