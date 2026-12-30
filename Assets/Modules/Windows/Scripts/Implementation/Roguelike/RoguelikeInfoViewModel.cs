using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Windows.Scripts.Managers;
using Zenject.Scripts.Factories;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Information about a button, an enemy or a status.
    /// </summary>
    public sealed class RoguelikeInfoViewModel : RoguelikeRaidWindowModel
    {
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;

        // False under the window of an icon and after the player has closed this one.
        private bool _canOpenSign = true;

        public string Title { get; private set; }
        public string Text { get; private set; }

        /// <summary>Path of the picture in Resources. Null when there is none.</summary>
        public string Sprite { get; private set; }

        /// <summary>Icons with their own windows. Empty when there are none.</summary>
        public IReadOnlyList<RoguelikeSign> Signs { get; private set; } = new List<RoguelikeSign>();

        public RoguelikeInfoViewModel(WindowsManager windowsManager, ViewModelFactory viewModelFactory) : base(windowsManager)
        {
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
            Closed += () => _canOpenSign = false;
        }

        /// <summary>Called before the window is opened.</summary>
        public void Init(string title, string text, string sprite, IReadOnlyList<RoguelikeSign> signs = null)
        {
            Title = title;
            Text = text;
            Sprite = sprite;
            Signs = signs ?? Signs;
        }

        /// <summary>Opens the window of the icon over this one.</summary>
        public void ShowSign(string id)
        {
            // Two fingers may tap two icons at once, or an icon and the close button.
            if (!_canOpenSign)
                return;

            foreach (RoguelikeSign sign in Signs)
            {
                if (sign.Id != id)
                    continue;

                _canOpenSign = false;
                RoguelikeInfoViewModel model = _viewModelFactory.Create<RoguelikeInfoViewModel>();
                model.Init(sign.Name, sign.Text, sign.Sprite);
                model.Closed += () => _canOpenSign = true;
                _windowsManager.OpenView<RoguelikeInfoView, RoguelikeInfoViewModel>(RoguelikeInfoView.Path, model);
                return;
            }
        }
    }
}
