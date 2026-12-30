using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Core gameplay controls. The buttons are temporary, the final control scheme is not chosen.
    /// </summary>
    public sealed class GameplayView : ViewBase<GameplayViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/GameplayView";

        [SerializeField] private HoldButton _stepForwardButton;
        [SerializeField] private HoldButton _stepRightButton;
        [SerializeField] private HoldButton _stepBackButton;
        [SerializeField] private HoldButton _stepLeftButton;
        [SerializeField] private Button _turnRightButton;
        [SerializeField] private Button _turnLeftButton;
        [SerializeField] private DragArea _lookArea;
        [SerializeField] private TMP_Text _turnText;

        protected override void InitImplementation()
        {
            UpdateTurn();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChange += UpdateTurn;
            _lookArea.Dragged += DragLook;
            _lookArea.Released += ReleaseLook;
            _stepForwardButton.Pressed += StepForward;
            _stepForwardButton.Released += ReleaseStep;
            _stepRightButton.Pressed += StepRight;
            _stepRightButton.Released += ReleaseStep;
            _stepBackButton.Pressed += StepBack;
            _stepBackButton.Released += ReleaseStep;
            _stepLeftButton.Pressed += StepLeft;
            _stepLeftButton.Released += ReleaseStep;
            _turnRightButton.onClick.AddListener(TurnRight);
            _turnLeftButton.onClick.AddListener(TurnLeft);
        }

        protected override void Unsubscribe()
        {
            _viewModel.OnChange -= UpdateTurn;
            _lookArea.Dragged -= DragLook;
            _lookArea.Released -= ReleaseLook;
            _stepForwardButton.Pressed -= StepForward;
            _stepForwardButton.Released -= ReleaseStep;
            _stepRightButton.Pressed -= StepRight;
            _stepRightButton.Released -= ReleaseStep;
            _stepBackButton.Pressed -= StepBack;
            _stepBackButton.Released -= ReleaseStep;
            _stepLeftButton.Pressed -= StepLeft;
            _stepLeftButton.Released -= ReleaseStep;
            _turnRightButton.onClick.RemoveListener(TurnRight);
            _turnLeftButton.onClick.RemoveListener(TurnLeft);
        }

        private void UpdateTurn()
        {
            _turnText.text = "Ход: " + _viewModel.TurnCount;
        }

        private void StepForward()
        {
            _viewModel.HoldStep(RoguelikeHeroCommand.StepForward);
        }

        private void StepRight()
        {
            _viewModel.HoldStep(RoguelikeHeroCommand.StepRight);
        }

        private void StepBack()
        {
            _viewModel.HoldStep(RoguelikeHeroCommand.StepBack);
        }

        private void StepLeft()
        {
            _viewModel.HoldStep(RoguelikeHeroCommand.StepLeft);
        }

        private void DragLook(Vector2 screenPixels)
        {
            _viewModel.DragLook(screenPixels);
        }

        private void ReleaseLook()
        {
            _viewModel.ReleaseLook();
        }

        private void ReleaseStep()
        {
            _viewModel.ReleaseStep();
        }

        private void TurnRight()
        {
            _viewModel.Send(RoguelikeHeroCommand.TurnRight);
        }

        private void TurnLeft()
        {
            _viewModel.Send(RoguelikeHeroCommand.TurnLeft);
        }
    }
}
