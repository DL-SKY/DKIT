namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// What one card with a character shows.
    /// </summary>
    public readonly struct RoguelikeCharacterInfo
    {
        /// <summary>Null for an empty place.</summary>
        public readonly string Id;
        public readonly string Text;

        /// <summary>Path of the portrait in Resources. Null for an empty place, and the picture itself may be lost.</summary>
        public readonly string Sprite;

        public RoguelikeCharacterInfo(string id, string text, string sprite)
        {
            Id = id;
            Text = text;
            Sprite = sprite;
        }
    }
}
