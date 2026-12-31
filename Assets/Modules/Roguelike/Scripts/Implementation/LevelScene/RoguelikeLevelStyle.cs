using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Style with loaded assets. A symbol without its own look takes it from the plain floor or the wall.
    /// </summary>
    public sealed class RoguelikeLevelStyle
    {
        private readonly IReadOnlyDictionary<char, RoguelikeStyleCell> _cells;

        /// <param name="cells">Must have a wall texture and both floor textures.</param>
        public RoguelikeLevelStyle(IReadOnlyDictionary<char, RoguelikeStyleCell> cells, RoguelikeStyleLight light)
        {
            _cells = cells;
            Light = light;
        }

        public RoguelikeStyleLight Light { get; }

        public Texture2D WallTexture => _cells[RoguelikeRoomSymbols.WALL].Texture;

        /// <summary>Null when passages of this style have no built-in door.</summary>
        public Texture2D DoorTexture => Find(RoguelikeRoomSymbols.REQUIRED_PASSAGE)?.Texture;

        public Texture2D GetFloorTexture(char symbol)
        {
            // For these cells the texture is not about the floor.
            bool hasOtherMeaning = symbol == RoguelikeRoomSymbols.REQUIRED_PASSAGE
                || symbol == RoguelikeRoomSymbols.ENTRANCE
                || symbol == RoguelikeRoomSymbols.DESCENT;
            Texture2D own = hasOtherMeaning ? null : Find(symbol)?.Texture;
            return own != null ? own : _cells[RoguelikeRoomSymbols.FLOOR].Texture;
        }

        public Texture2D GetCeilingTexture(char symbol)
        {
            Texture2D own = Find(symbol)?.CeilingTexture;
            return own != null ? own : _cells[RoguelikeRoomSymbols.FLOOR].CeilingTexture;
        }

        /// <summary>Inner sides of the way out or the way down.</summary>
        public Texture2D GetShaftTexture(char symbol)
        {
            Texture2D own = Find(symbol)?.Texture;
            return own != null ? own : WallTexture;
        }

        /// <summary>Null when the way out or the way down has no ladder.</summary>
        public Texture2D GetLadderTexture(char symbol)
        {
            return Find(symbol)?.LadderTexture;
        }

        /// <summary>Null when the symbol has no object.</summary>
        public GameObject GetObject(char symbol)
        {
            return Find(symbol)?.Object;
        }

        /// <summary>Tiles in a texture strip.</summary>
        public static int GetTileCount(Texture2D texture)
        {
            return Mathf.Max(1, texture.width / texture.height);
        }

        private RoguelikeStyleCell Find(char symbol)
        {
            return _cells.TryGetValue(symbol, out RoguelikeStyleCell cell) ? cell : null;
        }
    }
}
