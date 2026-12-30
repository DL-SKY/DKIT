using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Settings;
using UnityEngine;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class GameplayViewModel : ViewModelBase
    {
        private readonly RoguelikeLevelPresenter _presenter;
        private readonly RoguelikeStateManager _stateManager;

        public int TurnCount => _stateManager.State?.Raid?.TurnCount ?? 0;

        public GameplayViewModel(RoguelikeLevelPresenter presenter, RoguelikeStateManager stateManager)
        {
            _presenter = presenter;
            _stateManager = stateManager;
            _presenter.Changed += SendOnChange;
        }

        public void Send(RoguelikeHeroCommand command)
        {
            _presenter.SendCommand(command);
        }

        public void HoldStep(RoguelikeHeroCommand step)
        {
            _presenter.HoldStep(step);
        }

        public void ReleaseStep()
        {
            _presenter.ReleaseStep();
        }

        public void DragLook(Vector2 screenPixels)
        {
            _presenter.DragLook(screenPixels);
        }

        public void ReleaseLook()
        {
            _presenter.ReleaseLook();
        }

        protected override Options CreateOptions()
        {
            return new Options(canCloseOnEsc: false, hideInHistory: false, sortingLayer: SortingOrderLayer.COMMON);
        }

        public override void Dispose()
        {
            _presenter.Changed -= SendOnChange;
        }
    }
}
