namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// What a button of the window of a new level shows.
    /// </summary>
    public readonly struct RoguelikeChoiceInfo
    {
        public readonly string Text;

        /// <summary>Path of the picture in Resources. Null when there is none.</summary>
        public readonly string Sprite;

        public RoguelikeChoiceInfo(string text, string sprite)
        {
            Text = text;
            Sprite = sprite;
        }
    }
}
