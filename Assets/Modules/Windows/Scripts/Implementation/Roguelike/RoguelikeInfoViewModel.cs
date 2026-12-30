using Modules.Windows.Scripts.Managers;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Information about a button after a long press.
    /// </summary>
    public sealed class RoguelikeInfoViewModel : RoguelikeRaidWindowModel
    {
        public string Title { get; private set; }
        public string Text { get; private set; }

        /// <summary>Path of the picture in Resources. Null when there is none.</summary>
        public string Sprite { get; private set; }

        public RoguelikeInfoViewModel(WindowsManager windowsManager) : base(windowsManager)
        {
        }

        /// <summary>Called before the window is opened.</summary>
        public void Init(string title, string text, string sprite)
        {
            Title = title;
            Text = text;
            Sprite = sprite;
        }
    }
}
