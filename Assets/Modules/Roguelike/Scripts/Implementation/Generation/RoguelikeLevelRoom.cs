using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Generation
{
    /// <summary>
    /// Room placed on a level.
    /// </summary>
    public sealed class RoguelikeLevelRoom
    {
        public string RoomId { get; }
        public RoguelikeRoomType Type { get; }

        /// <summary>Index in <see cref="RoguelikeRoomTransforms.GetVariants"/>.</summary>
        public int VariantIndex { get; }

        /// <summary>Position and size of the room matrix on the level.</summary>
        public RectInt Bounds { get; }

        public RoguelikeLevelRoom(string roomId, RoguelikeRoomType type, int variantIndex, RectInt bounds)
        {
            RoomId = roomId;
            Type = type;
            VariantIndex = variantIndex;
            Bounds = bounds;
        }
    }
}
