using System;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Windows.Scripts.Components;
using Modules.Windows.Scripts.Managers;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// A question that cannot be undone. The confirm button waits for <see cref="ConfirmTimer"/>.
    /// </summary>
    public sealed class RoguelikeConfirmViewModel : RoguelikeRaidWindowModel
    {
        /// <summary>Called only when the player has confirmed after the countdown.</summary>
        public event Action Confirmed;

        public string Title { get; private set; }
        public string Text { get; private set; }
        public string ConfirmTitle { get; private set; }
        public string CancelTitle { get; private set; }

        public ButtonTimer ConfirmTimer { get; }

        public RoguelikeConfirmViewModel(WindowsManager windowsManager, RoguelikeDefinitionsManager definitions)
            : base(windowsManager)
        {
            ConfirmTimer = new ButtonTimer(definitions.Rules.ButtonTimerMs);
        }

        /// <summary>Called before the window is opened. The countdown starts here.</summary>
        public void Init(string title, string text, string confirmTitle, string cancelTitle)
        {
            Title = title;
            Text = text;
            ConfirmTitle = confirmTitle;
            CancelTitle = cancelTitle;
            ConfirmTimer.Start();
        }

        public void Confirm()
        {
            if (ConfirmTimer.IsRunning)
                return;

            Confirmed?.Invoke();
            Close();
        }
    }
}
